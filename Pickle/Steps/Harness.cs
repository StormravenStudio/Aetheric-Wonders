using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorks.Pickle.Runtime;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders.Steps
{
    /// <summary>
    /// Shared plumbing for the steps. Test tooling only, never shipped in the mod's DLLs.
    ///
    /// Threading: once a game is running, Pickle calls steps on a thread-pool thread, and RimWorld
    /// refuses map access there. Every step does ALL of its game access inside <see cref="OnMain{T}"/>,
    /// which posts the work to Pickle's main-thread queue (PickleDriver.Post) and hands back the
    /// result. Nothing touches the game after an await, wherever that resumes.
    /// </summary>
    internal static class Harness
    {
        private const int TicksPerChunk = 60;

        /// <summary>Frames a queued loading screen gets to be drawn before it is run without it.</summary>
        private const int FramesBeforeNudge = 30;

        /// <summary>Runs <paramref name="work"/> on the game's main thread and returns its result. An
        /// exception it throws (including a failed ctx.Assert/Require) faults the returned task.</summary>
        internal static Task<T> OnMain<T>(Func<T> work)
        {
            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            PickleDriver.Post(() =>
            {
                try
                {
                    tcs.SetResult(work());
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            return tcs.Task;
        }

        internal static Task OnMain(Action work) => OnMain(() => { work(); return true; });

        /// <summary>The current map, or a failed setup if no game is running. Main thread only.</summary>
        internal static Map RequireMap(PickleContext ctx)
        {
            Map map = Current.ProgramState == ProgramState.Playing ? Find.CurrentMap : null;
            ctx.Require(map != null, "no current map; load the master test save first (Background)");
            return map;
        }

        /// <summary>Closes, without choosing anything in them, the windows the base mod opens by
        /// itself (such as its "Visual Effects Upgrade" notice), which pause the game and cover
        /// failure screenshots. Windows from any other assembly are left alone. Main thread
        /// only.</summary>
        internal static void CloseBaseModWindows()
        {
            WindowStack stack = Find.WindowStack;
            // Backwards, because closing a window takes it out of the list.
            for (int i = stack.Count - 1; i >= 0; i--)
            {
                // The full name starts with the assembly's simple name.
                if (i < stack.Count && stack[i].GetType().Assembly.FullName.StartsWith("TorannMagic", StringComparison.Ordinal))
                {
                    stack.TryRemove(stack[i], false);
                }
            }
        }

        /// <summary>Closes any float menu and clears the selection, so that nothing selected is
        /// drawn while a save replaces the map. Main thread only.</summary>
        internal static void LetGoOfTheMap()
        {
            if (Current.ProgramState != ProgramState.Playing)
            {
                return;
            }
            WindowStack stack = Find.WindowStack;
            for (int i = stack.Count - 1; i >= 0; i--)
            {
                if (i < stack.Count && stack[i] is FloatMenu)
                {
                    stack.TryRemove(stack[i], false);
                }
            }
            Find.Selector.ClearSelection();
        }

        /// <summary>Polls on the main thread until true. False when the real time runs out.</summary>
        internal static async Task<bool> PollUntil(PickleContext ctx, Func<bool> condition, double timeoutSeconds, int framesBetween = 5)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (!await OnMain(condition))
            {
                if (clock.Elapsed.TotalSeconds > timeoutSeconds)
                {
                    return false;
                }
                await ctx.WaitFrames(framesBetween);
            }
            return true;
        }

        /// <summary>Waits until no loading screen is running or waiting. In fast mode the screen may
        /// never be drawn, and a queued action waits for that; it is then marked as shown.</summary>
        internal static async Task FinishLongEvents(PickleContext ctx)
        {
            Stopwatch clock = Stopwatch.StartNew();
            int rounds = 0;
            while (await OnMain(() => LongEventHandler.AnyEventNowOrWaiting))
            {
                ctx.Require(clock.Elapsed.TotalSeconds < 240, "a loading screen did not finish in time");
                if (++rounds > FramesBeforeNudge)
                {
                    await OnMain(() =>
                    {
                        Traverse current = Traverse.Create(typeof(LongEventHandler)).Field("currentEvent");
                        if (current.GetValue() != null)
                        {
                            current.Field("alreadyDisplayed").SetValue(true);
                        }
                    });
                }
                await ctx.WaitFrames(1);
            }
        }

        /// <summary>Runs real ticks, also while paused, until <paramref name="done"/> (asked before
        /// the first tick and after each one) or until <paramref name="maxTicks"/> have run. True
        /// if done.</summary>
        internal static async Task<bool> TickUntil(PickleContext ctx, int maxTicks, Func<bool> done)
        {
            int ran = 0;
            // Mental states already on when the run began are the scenario's own doing.
            var ownStates = new HashSet<MentalState>();
            while (true)
            {
                await FinishLongEvents(ctx);
                bool? result = await OnMain<bool?>(() =>
                {
                    RequireMap(ctx);
                    CloseBaseModWindows();
                    List<MapComponent> flows = Find.Maps.SelectMany(m => m.components)
                        .Where(c => c.GetType().Name == "MapComponent_AetherFlow").ToList();
                    for (int i = 0; i < TicksPerChunk; i++)
                    {
                        if (done())
                        {
                            return true;
                        }
                        if (ran >= maxTicks)
                        {
                            return false;
                        }
                        if (LongEventHandler.AnyEventNowOrWaiting)
                        {
                            break;
                        }
                        if (ran == 0)
                        {
                            ownStates.UnionWith(HomeColonists(TestState.Of(ctx))
                                .Where(p => p.InMentalState).Select(p => p.MentalState));
                        }
                        if (ran % TicksPerChunk == 0)
                        {
                            Upkeep(ctx, maxTicks, ownStates);
                        }
                        FinishFlowSteps(flows);
                        Find.TickManager.DoSingleTick();
                        GhostSteps.KeepHeld();
                        GhostRecorder.AfterTick();
                        UpgradeSteps.AfterTick();
                        ran++;
                    }
                    return null;
                });
                if (result.HasValue)
                {
                    await FinishLongEvents(ctx);
                    return result.Value;
                }
                await ctx.WaitFrames(1);
            }
        }

        /// <summary>The base mod works out its aether steps off the main thread, and the test's
        /// fast ticks would skip many of them. Waits for the step under way, so that none is
        /// skipped.</summary>
        private static void FinishFlowSteps(List<MapComponent> flows)
        {
            foreach (MapComponent flow in flows)
            {
                Task step = Traverse.Create(flow).Field("activeStepTask").GetValue<Task>();
                if (step != null && !step.IsCompleted)
                {
                    // Not Wait(), which would throw the base mod's own exception here.
                    ((IAsyncResult)step).AsyncWaitHandle.WaitOne(1000);
                }
            }
        }

        /// <summary>Test pumps have no power net and must not break down. In runs of half a day or
        /// more, the mages, the psycasters and every free colonist at home are kept fed and content
        /// on the bare test field, and a colonist who breaks down anyway is brought round, so that
        /// no tantrum wrecks what is being measured.</summary>
        private static void Upkeep(PickleContext ctx, int maxTicks, HashSet<MentalState> ownStates)
        {
            TestState state = TestState.Of(ctx);
            if (state.PumpsPlaced)
            {
                AetherSteps.KeepPumpsRunning(state.Home(ctx));
            }
            if (state.ReservoirKeptFull)
            {
                AetherSteps.TopUpReservoir(state.Home(ctx));
            }
            if (maxTicks < GenDate.TicksPerDay / 2)
            {
                return;
            }
            foreach (int id in state.Chargers)
            {
                foreach (Pawn pawn in TestState.FindAll(id))
                {
                    FeedAndCheer(pawn);
                }
            }
            foreach (Pawn pawn in HomeColonists(state))
            {
                FeedAndCheer(pawn);
                // A full mood doesn't rule out a social fight or a break another mod starts.
                if (pawn.InMentalState && !ownStates.Contains(pawn.MentalState))
                {
                    pawn.MentalState.RecoverFromState();
                }
            }
        }

        /// <summary>The free colonists on the home map; where the scenario named none, on every
        /// home map. A new list, safe to go through while their states change.</summary>
        private static List<Pawn> HomeColonists(TestState state)
        {
            return Find.Maps
                .Where(m => state.HomeMapId >= 0 ? m.uniqueID == state.HomeMapId : m.IsPlayerHome)
                .SelectMany(m => m.mapPawns.FreeColonistsSpawned)
                .ToList();
        }

        private static void FeedAndCheer(Pawn pawn)
        {
            if (pawn.needs?.food != null)
            {
                pawn.needs.food.CurLevel = pawn.needs.food.MaxLevel;
            }
            if (pawn.needs?.mood != null)
            {
                pawn.needs.mood.CurLevel = pawn.needs.mood.MaxLevel;
            }
        }
    }

    /// <summary>What one scenario remembers. Pickle makes a new context per scenario. Pawns are
    /// kept by ID, because every object is new after a load.</summary>
    internal sealed class TestState
    {
        private static readonly ConditionalWeakTable<PickleContext, TestState> States =
            new ConditionalWeakTable<PickleContext, TestState>();

        public static TestState Of(PickleContext ctx) => States.GetValue(ctx, _ => new TestState());

        public int HomeMapId = -1;

        /// <summary>Pumps were placed, so they need looking after while the game runs.</summary>
        public bool PumpsPlaced;

        /// <summary>The reservoir on the conduits is topped up while the game runs.</summary>
        public bool ReservoirKeptFull;

        /// <summary>The mages and psycasters of the scenario.</summary>
        public readonly HashSet<int> Chargers = new HashSet<int>();

        public readonly Dictionary<string, int> Pawns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Injuries each pawn had when it was made.</summary>
        public readonly Dictionary<int, int> Injuries = new Dictionary<int, int>();

        /// <summary>What each outfitted pawn set out with.</summary>
        public readonly Dictionary<int, Dictionary<ThingDef, int>> Outfits = new Dictionary<int, Dictionary<ThingDef, int>>();

        public readonly HashSet<ThingDef> PlacedDefs = new HashSet<ThingDef>();

        /// <summary>Items that lay on the far side when it was made. They are not the colony's.</summary>
        public readonly HashSet<int> FarItems = new HashSet<int>();

        public List<int> CensusPawns;
        public Dictionary<ThingDef, int> CensusItems;

        public readonly List<RimWorld.Planet.PlanetTile> SampledTiles = new List<RimWorld.Planet.PlanetTile>();

        /// <summary>Sampled surprise picks by their label; null is the black hole.</summary>
        public readonly Dictionary<string, List<string>> SurpriseSamples = new Dictionary<string, List<string>>();

        public Map Home(PickleContext ctx)
        {
            Map map = Find.Maps.FirstOrDefault(m => m.uniqueID == HomeMapId);
            ctx.Require(map != null, "the home map is not there; run 'the test colony is ready' first");
            return map;
        }

        public PortalTrip Trip(PickleContext ctx)
        {
            PortalTrip trip = GameComponent_Portal.Instance?.Trip;
            ctx.Require(trip != null, "no portal is open");
            return trip;
        }

        public Map Far(PickleContext ctx)
        {
            Map map = GameComponent_Portal.Instance?.Trip?.destination.Map
                ?? Find.Maps.FirstOrDefault(m => m.Parent is PortalDestination);
            ctx.Require(map != null, "there is no far side");
            return map;
        }

        /// <summary>The colony's altar, the one nearest the scenarios' usual spot.</summary>
        public Building_PortalAltar Altar(PickleContext ctx)
        {
            Building_PortalAltar altar = Home(ctx).listerThings.AllThings.OfType<Building_PortalAltar>()
                .OrderBy(a => a.Position.DistanceToSquared(new IntVec3(100, 0, 100)))
                .FirstOrDefault();
            ctx.Require(altar != null, "there is no portal altar on the home side");
            return altar;
        }

        public Building_PortalBack PortalBack(PickleContext ctx)
        {
            Building_PortalBack portalBack = Trip(ctx).portalBack;
            ctx.Require(portalBack != null && portalBack.Spawned, "there is no portal back");
            return portalBack;
        }

        public Pawn Pawn(PickleContext ctx, string name)
        {
            ctx.Require(Pawns.TryGetValue(name, out int id), $"no pawn called \"{name}\" was made in this scenario");
            Pawn pawn = FindAll(id).FirstOrDefault();
            ctx.Require(pawn != null, $"pawn \"{name}\" can't be found anywhere");
            return pawn;
        }

        /// <summary>Every pawn object with that ID: on maps (carried ones too), in caravans and
        /// among the world's pawns.</summary>
        public static List<Pawn> FindAll(int id)
        {
            return Find.Maps.SelectMany(m => m.mapPawns.AllPawns)
                .Concat(Find.WorldObjects.Caravans.SelectMany(c => c.PawnsListForReading))
                .Concat(Find.WorldPawns.AllPawnsAliveOrDead)
                .Where(p => p.thingIDNumber == id)
                .Distinct()
                .ToList();
        }

        /// <summary>The names in a list like "Ana, Ben".</summary>
        public static string[] Names(string list)
        {
            return list.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
        }

        public List<Pawn> PawnList(PickleContext ctx, string list)
        {
            return Names(list).Select(n => Pawn(ctx, n)).ToList();
        }
    }
}
