using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Starting encounters, sampling their odds, the encounter clock and what came
    /// through.</summary>
    [PickleSteps]
    public class EncounterSteps
    {
        private const int Seed = 1;
        private const int Choices = 200;
        private const float BesideCells = 8f;

        /// <summary>One thing that came through.</summary>
        private sealed class Newcomer
        {
            public int id;
            public Pawn pawn;

            /// <summary>How far the nearest colonist was when it arrived.</summary>
            public float distance;
        }

        private sealed class State
        {
            public readonly List<Newcomer> Newcomers = new List<Newcomer>();
            public LookTargets Arrived;
            public int ArrivedTick;
            public readonly Dictionary<string, int> Samples = new Dictionary<string, int>(StringComparer.Ordinal);

            /// <summary>What the last run of the encounter clock brought.</summary>
            public readonly List<EncounterStart> ClockStarts = new List<EncounterStart>();
            public int ClockNewPawns;

            public readonly Dictionary<EncounterDef, bool> Switches = new Dictionary<EncounterDef, bool>();
            public bool HurtColonist;
        }

        private static readonly ConditionalWeakTable<PickleContext, State> States =
            new ConditionalWeakTable<PickleContext, State>();

        private static State Of(PickleContext ctx) => States.GetValue(ctx, _ => new State());

        [AfterScenario]
        public void RestoreSwitches(PickleContext ctx)
        {
            foreach (KeyValuePair<EncounterDef, bool> was in Of(ctx).Switches)
            {
                AethericWondersMod.Settings.SetEncounterOn(was.Key, was.Value);
            }
        }

        internal static EncounterDef Def(PickleContext ctx, string label)
        {
            EncounterDef def = DefDatabase<EncounterDef>.AllDefsListForReading
                .FirstOrDefault(d => string.Equals(d.label, label, StringComparison.OrdinalIgnoreCase));
            ctx.Require(def != null, $"there is no \"{label}\" encounter");
            return def;
        }

        // --- starting and switching --------------------------------------------------------------

        [When("the {string} encounter happens at the {word} end")]
        public Task Happens(PickleContext ctx, string label, string end)
        {
            return OnMain(() =>
            {
                ctx.Require(end == "home" || end == "far", "unknown end: " + end);
                EncounterStart start = EncounterScheduler.Force(Def(ctx, label),
                    end == "home" ? EncounterEnd.Home : EncounterEnd.Away);
                ctx.Assert(start != null, "the encounter did not happen");
                State state = Of(ctx);
                state.Arrived = start.arrived;
                state.ArrivedTick = start.tick;
                state.Newcomers.Clear();
                foreach (Pawn pawn in start.arrived.targets.Select(t => t.Thing).OfType<Pawn>())
                {
                    state.Newcomers.Add(new Newcomer
                    {
                        id = pawn.thingIDNumber,
                        pawn = pawn,
                        distance = NearestColonist(pawn)
                    });
                }
                ctx.Assert(state.Newcomers.Count > 0, "nothing came through");
            });
        }

        /// <summary>Asks for an encounter that may well not happen; what came of it is checked like
        /// a run of the clock.</summary>
        [When("the {string} encounter is tried at the {word} end")]
        public Task Tried(PickleContext ctx, string label, string end)
        {
            return OnMain(() =>
            {
                ctx.Require(end == "home" || end == "far", "unknown end: " + end);
                State state = Of(ctx);
                state.ClockStarts.Clear();
                HashSet<int> before = SpawnedPawns();
                EncounterStart start = EncounterScheduler.Force(Def(ctx, label),
                    end == "home" ? EncounterEnd.Home : EncounterEnd.Away);
                if (start != null)
                {
                    state.ClockStarts.Add(start);
                }
                state.ClockNewPawns = SpawnedPawns().Count(id => !before.Contains(id));
            });
        }

        [Given("the {string} encounter is switched {word} in the options")]
        public Task Switch(PickleContext ctx, string label, string word)
        {
            return OnMain(() =>
            {
                EncounterDef def = Def(ctx, label);
                Dictionary<EncounterDef, bool> switches = Of(ctx).Switches;
                if (!switches.ContainsKey(def))
                {
                    switches[def] = AethericWondersMod.Settings.IsEncounterOn(def);
                }
                AethericWondersMod.Settings.SetEncounterOn(def, word == "on");
            });
        }

        // --- what came through -------------------------------------------------------------------

        /// <summary>The newcomers as they are now; a load makes new objects.</summary>
        internal static List<Pawn> Newcomers(PickleContext ctx)
        {
            State state = Of(ctx);
            ctx.Require(state.Newcomers.Count > 0, "no encounter has brought anything in this scenario");
            Dictionary<int, Pawn> spawned = Find.Maps.SelectMany(m => m.mapPawns.AllPawnsSpawned)
                .ToDictionary(p => p.thingIDNumber);
            foreach (Newcomer newcomer in state.Newcomers)
            {
                if (spawned.TryGetValue(newcomer.id, out Pawn now))
                {
                    newcomer.pawn = now;
                }
            }
            return state.Newcomers.Select(n => n.pawn).ToList();
        }

        private static float NearestColonist(Pawn pawn)
        {
            return pawn.Map.mapPawns.FreeColonistsSpawned
                .Select(c => c.Position.DistanceTo(pawn.Position))
                .DefaultIfEmpty(float.MaxValue)
                .Min();
        }

        [Then("{int} newcomers have come through")]
        public Task HowMany(PickleContext ctx, int expected)
        {
            return OnMain(() =>
            {
                int count = Newcomers(ctx).Count;
                ctx.Assert(count == expected, $"{count} came through");
            });
        }

        /// <summary>Puts the number straight into the game's wealth count, which then stands until
        /// the game counts again, thousands of ticks later.</summary>
        [Given("the colony's wealth is taken to be {int}")]
        public Task Wealth(PickleContext ctx, int wealth)
        {
            return OnMain(() =>
            {
                WealthWatcher watcher = TestState.Of(ctx).Home(ctx).wealthWatcher;
                Set(watcher, "lastCountTick", Find.TickManager.TicksGame);
                Set(watcher, "wealthItems", wealth);
                Set(watcher, "wealthBuildings", 0);
                Set(watcher, "wealthPawns", 0);
                float now = watcher.WealthTotal;
                ctx.Require(now == wealth, $"the colony's wealth could not be set: it is {now}");
            });
        }

        private static void Set(WealthWatcher watcher, string name, int value)
        {
            FieldInfo field = AccessTools.Field(typeof(WealthWatcher), name);
            field.SetValue(watcher, Convert.ChangeType(value, field.FieldType));
        }

        [Then("the newcomers are hostile elementals")]
        public Task HostileElementals(PickleContext ctx)
        {
            return OnMain(() =>
            {
                var properties = (HostilePawnsProperties)Def(ctx, "elementals").workerProperties;
                foreach (Pawn pawn in Newcomers(ctx))
                {
                    ctx.Assert(pawn.Spawned && properties.options.Any(o => o.kind == pawn.kindDef.defName),
                        pawn.LabelShort + " is not an elemental");
                    ctx.Assert(pawn.Faction?.def.defName == properties.faction && pawn.HostileTo(Faction.OfPlayer),
                        pawn.LabelShort + " is not hostile");
                }
            });
        }

        [Then("the newcomers are a single lesser elemental")]
        public Task SingleLesser(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<Pawn> pawns = Newcomers(ctx);
                ctx.Assert(pawns.Count == 1 && IsLesser(pawns[0].kindDef), $"{pawns.Count} came: "
                    + string.Join(", ", pawns.Select(p => p.kindDef.defName))
                    + "; the colony's threat points are "
                    + StorytellerUtility.DefaultThreatPointsNow(TestState.Of(ctx).Home(ctx)));
            });
        }

        private static bool IsLesser(PawnKindDef kind) => kind.defName.StartsWith("TM_Lesser", StringComparison.Ordinal);

        [Then("the newcomers are beside the altar")]
        public Task BesideAltar(PickleContext ctx)
        {
            return OnMain(() => RequireBeside(ctx, TestState.Of(ctx).Altar(ctx)));
        }

        [Then("the newcomers are beside the portal back")]
        public Task BesidePortalBack(PickleContext ctx)
        {
            return OnMain(() => RequireBeside(ctx, TestState.Of(ctx).PortalBack(ctx)));
        }

        private static void RequireBeside(PickleContext ctx, Thing building)
        {
            CellRect rect = building.OccupiedRect();
            foreach (Pawn pawn in Newcomers(ctx))
            {
                ctx.Assert(pawn.MapHeld == building.Map
                    && rect.ClosestCellTo(pawn.PositionHeld).DistanceTo(pawn.PositionHeld) <= BesideCells,
                    $"{pawn.LabelShort} is not beside it, but at {pawn.PositionHeld}");
            }
        }

        [Then("an alert has arrived that points at the newcomers")]
        public Task Alerted(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<Pawn> pawns = Newcomers(ctx);
                ctx.Assert(Find.LetterStack.LettersListForReading.Any(l => l.lookTargets?.targets != null
                    && pawns.All(p => l.lookTargets.targets.Any(t => t.Thing == p))),
                    "no letter points at the newcomers");
            });
        }

        [Then("the newcomers attack the colony")]
        public Task Attack(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<Pawn> pawns = Newcomers(ctx);
                State state = Of(ctx);
                List<Pawn> about = pawns.Where(p => p.Spawned && !p.Dead && !p.Downed).ToList();
                ctx.Assert(about.All(p => p.GetLord()?.LordJob is LordJob_AssaultColony),
                    "a newcomer has no assault order");
                bool attacking = pawns.Any(p =>
                {
                    if (p.mindState.lastAttackTargetTick >= state.ArrivedTick
                        && p.mindState.lastAttackedTarget.Thing?.Faction == Faction.OfPlayer)
                    {
                        return true;
                    }
                    return about.Contains(p) && (p.mindState.enemyTarget?.Faction == Faction.OfPlayer
                        || p.CurJob?.targetA.Thing?.Faction == Faction.OfPlayer
                        || NearestColonist(p) < state.Newcomers.First(n => n.id == p.thingIDNumber).distance - 1f);
                });
                ctx.Assert(attacking, "no newcomer is closing on or hurting the colony: "
                    + string.Join(", ", about.Select(p => $"{p.LabelShort} does {p.CurJobDef?.defName} at {p.Position}")));
            });
        }

        [Then("the newcomers that were not killed are still there")]
        public Task StillThere(PickleContext ctx)
        {
            return OnMain(() =>
            {
                foreach (Pawn pawn in Newcomers(ctx))
                {
                    // Vanishing by itself destroys a creature without killing it.
                    // By the maps' own lists: after a load an old object still reads as spawned.
                    ctx.Assert(pawn.Dead || Find.Maps.Any(m => m.mapPawns.AllPawnsSpawned.Contains(pawn)),
                        pawn.LabelShort + " is gone");
                }
            });
        }

        // --- odds --------------------------------------------------------------------------------

        [When("I sample {int} hourly rolls of {string} at {float} days open and upgrade step {int} as {string}",
            TimeoutSeconds = 600)]
        public Task Sample(PickleContext ctx, int rolls, string label, float days, int step, string name)
        {
            return OnMain(() =>
            {
                EncounterDef def = Def(ctx, label);
                PortalTrip trip = TestState.Of(ctx).Trip(ctx);
                int starts = 0;
                Rand.PushState(Seed);
                try
                {
                    for (int i = 0; i < rolls; i++)
                    {
                        if (EncounterScheduler.Roll(def, trip, days, step, out _))
                        {
                            starts++;
                        }
                    }
                }
                finally
                {
                    Rand.PopState();
                }
                Of(ctx).Samples[name] = starts;
            });
        }

        private static int SampleNamed(PickleContext ctx, string name)
        {
            ctx.Require(Of(ctx).Samples.TryGetValue(name, out int starts), $"no sample called \"{name}\"");
            return starts;
        }

        [Then("the sample {string} is above {int}")]
        public Task SampleAbove(PickleContext ctx, string name, int count)
        {
            return OnMain(() => ctx.Assert(SampleNamed(ctx, name) > count,
                $"the sample is {SampleNamed(ctx, name)}"));
        }

        [Then("the sample {string} is {int}")]
        public Task SampleIs(PickleContext ctx, string name, int count)
        {
            return OnMain(() => ctx.Assert(SampleNamed(ctx, name) == count,
                $"the sample is {SampleNamed(ctx, name)}"));
        }

        [Then("the sample {string} is larger than the sample {string}")]
        public Task SampleLarger(PickleContext ctx, string larger, string smaller)
        {
            return OnMain(() => ctx.Assert(SampleNamed(ctx, larger) > SampleNamed(ctx, smaller),
                $"{SampleNamed(ctx, larger)} is not above {SampleNamed(ctx, smaller)}"));
        }

        [Then("the sample {string} is at most {int} percent of the sample {string}")]
        public Task SampleShare(PickleContext ctx, string part, int percent, string whole)
        {
            return OnMain(() => ctx.Assert(SampleNamed(ctx, part) * 100L <= SampleNamed(ctx, whole) * (long)percent,
                $"{SampleNamed(ctx, part)} is more than {percent} percent of {SampleNamed(ctx, whole)}"));
        }

        [Then("the odds of {string} at {float} days open are higher than at {float} days open")]
        public Task Odds(PickleContext ctx, string label, float later, float earlier)
        {
            return OnMain(() =>
            {
                EncounterDef def = Def(ctx, label);
                float high = EncounterScheduler.ChancePerRoll(def, later, 0);
                float low = EncounterScheduler.ChancePerRoll(def, earlier, 0);
                ctx.Assert(high > low, $"the chances are {high} and {low}");
            });
        }

        // --- strength ----------------------------------------------------------------------------

        private static List<List<PawnKindDef>> ChoicesFor(PickleContext ctx, int points)
        {
            var worker = (EncounterWorker_HostilePawns)Def(ctx, "elementals").Worker;
            Rand.PushState(Seed);
            try
            {
                return Enumerable.Range(0, Choices).Select(_ => worker.Choose(points)).ToList();
            }
            finally
            {
                Rand.PopState();
            }
        }

        [Then("the elementals chosen for {int} threat points are a single lesser one")]
        public Task ChosenSingle(PickleContext ctx, int points)
        {
            return OnMain(() => ctx.Assert(ChoicesFor(ctx, points).All(c => c.Count == 1 && IsLesser(c[0])),
                "a choice is not a single lesser elemental"));
        }

        [Then("the elementals chosen for {int} threat points are stronger than those for {int} threat points")]
        public Task ChosenStronger(PickleContext ctx, int many, int few)
        {
            return OnMain(() =>
            {
                float weakest = ChoicesFor(ctx, many).Min(c => c.Sum(k => k.combatPower));
                float strongest = ChoicesFor(ctx, few).Max(c => c.Sum(k => k.combatPower));
                ctx.Assert(weakest > strongest, $"the weakest for {many} is {weakest}, the strongest for {few} is {strongest}");
            });
        }

        // --- the clock ---------------------------------------------------------------------------

        private static HashSet<int> SpawnedPawns()
        {
            return new HashSet<int>(Find.Maps.SelectMany(m => m.mapPawns.AllPawnsSpawned).Select(p => p.thingIDNumber));
        }

        [When("the encounter clock runs for {int} hours", TimeoutSeconds = 600)]
        public Task Clock(PickleContext ctx, int hours)
        {
            return OnMain(() =>
            {
                State state = Of(ctx);
                state.ClockStarts.Clear();
                HashSet<int> before = SpawnedPawns();
                // Null once the portal has closed, and then the clock brings nothing.
                PortalTrip trip = GameComponent_Portal.Instance.Trip;
                int now = Find.TickManager.TicksGame;
                if (trip != null)
                {
                    now = Math.Max(now, trip.lastEncounterTick);
                }
                for (int i = 0; i < hours; i++)
                {
                    now += GenDate.TicksPerHour;
                    EncounterStart start = EncounterScheduler.HourlyCheck(trip, now);
                    if (start != null)
                    {
                        state.ClockStarts.Add(start);
                    }
                }
                state.ClockNewPawns = SpawnedPawns().Count(id => !before.Contains(id));
            });
        }

        [Then("something has come through")]
        public Task Something(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Of(ctx).ClockStarts.Count > 0 && Of(ctx).ClockNewPawns > 0,
                "nothing came through"));
        }

        [Then("nothing has come through")]
        public Task Nothing(PickleContext ctx)
        {
            return OnMain(() => RequireNothing(ctx));
        }

        [Then("nothing more has come through")]
        public Task NothingMore(PickleContext ctx)
        {
            return OnMain(() => RequireNothing(ctx));
        }

        private static void RequireNothing(PickleContext ctx)
        {
            State state = Of(ctx);
            ctx.Assert(state.ClockStarts.Count == 0 && state.ClockNewPawns == 0,
                $"{state.ClockStarts.Count} encounters and {state.ClockNewPawns} creatures came through");
        }

        [Then("every two encounters were at least an hour apart")]
        public Task HourApart(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<int> ticks = Of(ctx).ClockStarts.Select(s => s.tick).OrderBy(t => t).ToList();
                ctx.Require(ticks.Count > 1, "fewer than two encounters happened");
                ctx.Assert(ticks.Zip(ticks.Skip(1), (a, b) => b - a).All(gap => gap >= GenDate.TicksPerHour),
                    "two encounters were less than an hour apart");
            });
        }

        // --- fighting ----------------------------------------------------------------------------

        [Given("{string} is armed with a rifle and ammunition")]
        public Task Arm(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                var gun = (ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_AssaultRifle"));
                pawn.equipment.DestroyAllEquipment();
                pawn.equipment.AddEquipment(gun);
                pawn.skills.GetSkill(SkillDefOf.Shooting).Level = 20;
                Load(ctx, pawn, gun);
            });
        }

        /// <summary>With Combat Extended a gun needs rounds: a full magazine and spares.</summary>
        private static void Load(PickleContext ctx, Pawn pawn, ThingWithComps gun)
        {
            ThingComp user = TestPawns.CompNamed(gun, "CompAmmoUser");
            if (user == null)
            {
                return;
            }
            Traverse comp = Traverse.Create(user);
            object properties = comp.Property("Props").GetValue();
            var links = Traverse.Create(properties).Field("ammoSet").Field("ammoTypes")
                .GetValue<System.Collections.IList>();
            ctx.Require(links != null && links.Count > 0, "the rifle has no ammunition type");
            var ammo = Traverse.Create(links[0]).Field("ammo").GetValue<ThingDef>();
            Thing spares = ThingMaker.MakeThing(ammo);
            spares.stackCount = Math.Min(200, ammo.stackLimit);
            ctx.Require(pawn.inventory.innerContainer.TryAdd(spares), "the ammunition could not be carried");
            comp.Property("CurMagCount").SetValue(Traverse.Create(properties).Field("magazineSize").GetValue<int>());
        }

        [When("the game runs until an elemental has been hurt by {string}, at most {int} ticks", TimeoutSeconds = 600)]
        public async Task HurtBy(PickleContext ctx, string name, int ticks)
        {
            int calls = 0;
            bool hurt = await TickUntil(ctx, ticks, () =>
            {
                Pawn colonist = TestState.Of(ctx).Pawn(ctx, name);
                ThingDef gun = colonist.equipment.Primary?.def;
                List<Pawn> pawns = Newcomers(ctx);
                if (pawns.Any(p => p.health.hediffSet.hediffs.Any(h => h is Hediff_Injury && h.sourceDef == gun)))
                {
                    return true;
                }
                if (calls++ % 30 == 0)
                {
                    KeepFighting(ctx, colonist, pawns, keepDistance: true);
                }
                return false;
            });
            await OnMain(() => ctx.Assert(hurt, $"no elemental was hurt by {name}"));
        }

        [When("the game runs until an elemental has hurt {string}, at most {int} ticks", TimeoutSeconds = 600)]
        public async Task Hurts(PickleContext ctx, string name, int ticks)
        {
            int calls = 0;
            bool hurt = await TickUntil(ctx, ticks, () =>
            {
                Pawn colonist = TestState.Of(ctx).Pawn(ctx, name);
                // Nothing else in the scene is hostile, so any injury is an elemental's doing.
                if (Of(ctx).HurtColonist || Injured(colonist))
                {
                    return true;
                }
                if (calls++ % 30 == 0)
                {
                    KeepFighting(ctx, colonist, Newcomers(ctx), keepDistance: false);
                }
                return false;
            });
            await OnMain(() => ctx.Assert(hurt, $"no elemental hurt {name}"));
        }

        private static bool Injured(Pawn pawn) => pawn.health.hediffSet.hediffs.Any(h => h is Hediff_Injury);

        /// <summary>Heals both sides, so that neither wins before the other has landed a hit, and
        /// keeps the colonist shooting.</summary>
        private static void KeepFighting(PickleContext ctx, Pawn colonist, List<Pawn> pawns, bool keepDistance)
        {
            Of(ctx).HurtColonist |= Injured(colonist);
            foreach (Pawn pawn in pawns.Concat(new[] { colonist }).Where(p => !p.Dead))
            {
                foreach (Hediff hediff in pawn.health.hediffSet.hediffs
                    .Where(h => h is Hediff_Injury || h.def == HediffDefOf.BloodLoss).ToList())
                {
                    pawn.health.RemoveHediff(hediff);
                }
            }
            if (!colonist.Spawned || colonist.Dead || colonist.Downed)
            {
                return;
            }
            colonist.drafter.Drafted = true;
            Pawn target = pawns.Where(p => p.Spawned && !p.Dead && p.Map == colonist.Map)
                .OrderBy(p => p.Position.DistanceToSquared(colonist.Position))
                .FirstOrDefault();
            if (target == null)
            {
                return;
            }
            Map map = colonist.Map;
            // A gun is no use in a melee: step back out of it.
            if (keepDistance && target.Position.DistanceTo(colonist.Position) < 4f
                && CellFinder.TryFindRandomCellNear(target.Position, map, 16,
                    c => c.Standable(map) && c.DistanceTo(target.Position) >= 10f
                        && GenSight.LineOfSight(c, target.Position, map), out IntVec3 cell))
            {
                colonist.Position = cell;
                colonist.Notify_Teleported();
            }
            if (colonist.CurJobDef != JobDefOf.AttackStatic || colonist.CurJob.targetA.Thing != target)
            {
                colonist.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackStatic, target), JobTag.DraftedOrder);
            }
        }
    }
}
