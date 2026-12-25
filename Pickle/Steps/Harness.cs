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
            while (true)
            {
                await FinishLongEvents(ctx);
                bool? result = await OnMain<bool?>(() =>
                {
                    RequireMap(ctx);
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
                        Find.TickManager.DoSingleTick();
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
    }

    /// <summary>What one scenario remembers. Pickle makes a new context per scenario. Pawns are
    /// kept by ID, because every object is new after a load.</summary>
    internal sealed class TestState
    {
        private static readonly ConditionalWeakTable<PickleContext, TestState> States =
            new ConditionalWeakTable<PickleContext, TestState>();

        public static TestState Of(PickleContext ctx) => States.GetValue(ctx, _ => new TestState());

        public int HomeMapId = -1;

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
