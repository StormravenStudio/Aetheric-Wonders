using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>
    /// TEMPORARY measuring probe for T036, to be deleted with probe-charging.feature. It measures
    /// what reaches the altar per game day and writes it to Player.log with the prefix [AWProbe].
    /// The altar is emptied at every sample, so that it never fills and stops taking.
    /// </summary>
    [PickleSteps]
    public class ProbeSteps
    {
        private const string Prefix = "[AWProbe] ";
        private const int SampleTicks = 60;
        private const int StepsPerDay = GenDate.TicksPerDay / 15;

        private static readonly IntVec3 AltarCell = new IntVec3(100, 0, 100);

        /// <summary>Right beside the altar's east edge.</summary>
        private static readonly IntVec3 ReservoirCell = new IntVec3(102, 0, 100);

        private static readonly IntVec3 PumpCell = new IntVec3(106, 0, 100);

        private static void Note(string text) => Log.Message(Prefix + text);

        // --- the scene --------------------------------------------------------------------------

        [Given("the probe joins a {word} pump to the altar with conduits")]
        public Task Pump(PickleContext ctx, string tier)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                string suffix = tier == "standard" ? string.Empty : "_" + tier;
                ThingDef pump = DefDatabase<ThingDef>.GetNamedSilentFail("TM_AetherPump" + suffix);
                ThingDef conduit = DefDatabase<ThingDef>.GetNamedSilentFail("TM_AetherConduit" + suffix);
                bool overhaul = ModsConfig.IsActive("DankPyon.Medieval.Overhaul");
                if (pump == null || conduit == null)
                {
                    Note($"CANNOT PLACE the {tier} pump or conduit: the Def does not exist (Medieval Overhaul active: {overhaul})");
                    ctx.Require(false, "no such pump");
                }
                Note($"{tier} pump: Def exists, in the build menu: {pump.designationCategory != null}, "
                    + $"Medieval Overhaul active: {overhaul}");
                for (int x = 102; x < PumpCell.x; x++)
                {
                    Place(map, conduit, new IntVec3(x, 0, 100));
                }
                Place(map, pump, PumpCell);
            });
        }

        [Given("the probe puts a reservoir holding {int} units beside the altar")]
        public Task Reservoir(PickleContext ctx, int units)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                Thing thing = Place(map, DefDatabase<ThingDef>.GetNamed("TM_AetherReservoir"), ReservoirCell);
                ThingComp comp = CompNamed(thing, "CompAetherReservoir");
                ctx.Require(comp != null, "the reservoir has no reservoir comp");
                AccessTools.Method(comp.GetType(), "SetStoredForTesting")
                    .Invoke(comp, new object[] { (float)units, -1, 0f });
            });
        }

        /// <summary>"open" is overhead mountain alone; "cavern" adds stone walls around it.</summary>
        [Given("the probe puts a ley-tap under {word} mountain beside the reservoir")]
        public Task LeyTap(PickleContext ctx, string kind)
        {
            return OnMain(() =>
            {
                ctx.Require(kind == "open" || kind == "cavern", "open or cavern, not " + kind);
                Map map = TestState.Of(ctx).Home(ctx);
                CellRect room = CellRect.FromLimits(96, 94, 109, 106);
                if (kind == "cavern")
                {
                    foreach (IntVec3 c in room.EdgeCells)
                    {
                        Place(map, ThingDefOf.Wall, c);
                    }
                }
                RoofDef thick = DefDatabase<RoofDef>.GetNamed("RoofRockThick");
                foreach (IntVec3 c in room)
                {
                    map.roofGrid.SetRoof(c, thick);
                }
                Thing tap = Place(map, DefDatabase<ThingDef>.GetNamed("TM_GeomanticLeyTap"), new IntVec3(103, 0, 99));
                object comp = CompNamed(tap, "CompGeomanticLeyTap");
                Note($"ley-tap placed ({kind} mountain), active: {Traverse.Create(comp).Property("IsActive").GetValue()}");
            });
        }

        [Given("the probe makes {string} an experienced mage", TimeoutSeconds = 120)]
        public async Task Experienced(PickleContext ctx, string name)
        {
            await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                Traverse comp = Traverse.Create(CompNamed(pawn, "CompAbilityUserMagic"));
                comp.Property("MagicUserLevel").SetValue(60);
                Traverse data = comp.Property("MagicData");
                foreach (string skill in new[] { "regen", "spirit", "eff" })
                {
                    var list = data.Property("MagicPowerSkill_global_" + skill).GetValue() as IEnumerable;
                    ctx.Require(list != null, "no global skill " + skill);
                    foreach (object entry in list)
                    {
                        Traverse power = Traverse.Create(entry);
                        power.Field("level").SetValue(power.Field("levelMax").GetValue<int>());
                        Note($"experienced mage: global {skill} at rank {power.Field("level").GetValue<int>()}");
                    }
                }
            });
            // The base mod works out mana and recovery from the skills every so often.
            await TickUntil(ctx, 1200, () => false);
            await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                TestPawns.FillNeeds(pawn);
            });
        }

        private static Thing Place(Map map, ThingDef def, IntVec3 cell)
        {
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ColonySteps.AltarStuff : null);
            if (def.CanHaveFaction)
            {
                thing.SetFaction(Faction.OfPlayer);
            }
            return GenSpawn.Spawn(thing, cell, map, Rot4.North);
        }

        private static ThingComp CompNamed(Thing thing, string typeName) =>
            (thing as ThingWithComps)?.AllComps.FirstOrDefault(c => c.GetType().Name == typeName);

        // --- the measurement ----------------------------------------------------------------------

        private sealed class Run
        {
            public string Label;
            public string Mode;
            public Building_PortalAltar Altar;
            public MapComponent Flow;
            public List<Pawn> Pawns;

            public int StartTick;
            public int StartSteps;
            public int Target;
            public float Total;
            public float FullAfterDays = -1f;

            public int Day = 1;
            public int DayTick;
            public int DaySteps;
            public float DayTotal;
            public int Samples;
            public int Channelling;
            public int Meditating;

            public bool InVisit;
            public int VisitTick;
            public float VisitTotal;

            public int Elapsed => Find.TickManager.TicksGame - StartTick;

            public int Steps => Traverse.Create(Flow).Property("Solver").Property("CompletedSteps").GetValue<int>();
        }

        /// <summary>Modes: exact (fast-forward, waiting for every aether step, so 4,000 a day),
        /// test (fast-forward as the other steps do it), and normal, superfast and ultrafast (the
        /// game's own loop at that speed; superfast is the fastest a player has).</summary>
        [When("the probe measures {string} for {float} days at {word} speed", TimeoutSeconds = 7200)]
        public async Task Measure(PickleContext ctx, string label, float days, string mode)
        {
            await FinishLongEvents(ctx);
            Run run = await OnMain(() => Begin(ctx, label, days, mode));
            if (mode == "exact" || mode == "test")
            {
                await TickUntil(ctx, run.Target, () =>
                {
                    if (mode == "exact")
                    {
                        Traverse.Create(run.Flow).Field("activeStepTask").GetValue<Task>()?.Wait();
                    }
                    if (Find.TickManager.TicksGame % SampleTicks == 0)
                    {
                        Sample(run);
                    }
                    return false;
                });
            }
            else
            {
                TimeSpeed speed = mode == "normal" ? TimeSpeed.Normal
                    : mode == "superfast" ? TimeSpeed.Superfast : TimeSpeed.Ultrafast;
                int lastElapsed = 0;
                DateTime moved = DateTime.UtcNow;
                while (true)
                {
                    int elapsed = await OnMain(() =>
                    {
                        Find.TickManager.CurTimeSpeed = speed;
                        Sample(run);
                        return run.Elapsed;
                    });
                    if (elapsed >= run.Target)
                    {
                        break;
                    }
                    if (elapsed > lastElapsed)
                    {
                        lastElapsed = elapsed;
                        moved = DateTime.UtcNow;
                    }
                    ctx.Require((DateTime.UtcNow - moved).TotalSeconds < 60,
                        "the game is not running; something is holding it paused");
                    await ctx.WaitFrames(5);
                }
                await OnMain(() => { Find.TickManager.CurTimeSpeed = TimeSpeed.Paused; });
            }
            await OnMain(() => End(run));
        }

        private static Run Begin(PickleContext ctx, string label, float days, string mode)
        {
            ctx.Require(mode == "exact" || mode == "test" || mode == "normal" || mode == "superfast"
                || mode == "ultrafast", "unknown speed " + mode);
            Map map = TestState.Of(ctx).Home(ctx);
            Run run = new Run
            {
                Label = label,
                Mode = mode,
                Altar = TestState.Of(ctx).Altar(ctx),
                Flow = map.components.First(c => c.GetType().Name == "MapComponent_AetherFlow"),
                Pawns = TestState.Of(ctx).Pawns.Keys.ToList().Select(n => TestState.Of(ctx).Pawn(ctx, n)).ToList(),
                Target = (int)(days * GenDate.TicksPerDay)
            };
            run.Altar.Charge = 0f;
            run.StartTick = Find.TickManager.TicksGame;
            run.StartSteps = run.DaySteps = run.Steps;

            object network = AccessTools.Method(run.Flow.GetType(), "GetPipeNetworkFor")
                .Invoke(run.Flow, new object[] { run.Altar });
            string joined = network == null
                ? "none"
                : string.Join(", ", new[] { "Pumps", "Reservoirs", "ExternalConsumers" }.Select(f =>
                    f + "=" + ((ICollection)Traverse.Create(network).Field(f).GetValue()).Count));
            Note($"START {label}: {days} days at {mode} speed; altar's pipe network: {joined}; "
                + $"full charge is {run.Altar.FullCharge:F0}; wants aether: {run.Altar.WantsAether}");
            foreach (Pawn pawn in run.Pawns)
            {
                Note($"START {label}: {Describe(pawn)}");
            }
            return run;
        }

        /// <summary>Works the reservoir by hand: 0.15 days on siphon, then 0.05 days on buffer.</summary>
        private static void WorkReservoir(Run run)
        {
            foreach (Building building in run.Altar.Map.listerBuildings.allBuildingsColonist)
            {
                ThingComp comp = CompNamed(building, "CompAetherReservoir");
                if (comp == null)
                {
                    continue;
                }
                const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                FieldInfo mode = comp.GetType().GetFields(All).FirstOrDefault(f => f.FieldType.IsEnum
                    && Enum.GetNames(f.FieldType).Any(n => n.IndexOf("Siphon", StringComparison.OrdinalIgnoreCase) >= 0));
                if (mode == null)
                {
                    Note("CANNOT FIND the reservoir's mode; fields: " + string.Join(", ",
                        comp.GetType().GetFields(All).Select(f => f.FieldType.Name + " " + f.Name)));
                    throw new InvalidOperationException("no reservoir mode field");
                }
                string[] names = Enum.GetNames(mode.FieldType);
                bool siphon = run.Elapsed % 12000 < 9000;
                string wanted = names.First(n =>
                    n.IndexOf(siphon ? "Siphon" : "Buffer", StringComparison.OrdinalIgnoreCase) >= 0);
                object value = Enum.Parse(mode.FieldType, wanted);
                if (!value.Equals(mode.GetValue(comp)))
                {
                    float held = Traverse.Create(comp).Property("StoredAether").GetValue<float>();
                    Note($"{run.Label}: tick {run.Elapsed}, mode {mode.GetValue(comp)} to {wanted} (of "
                        + $"{string.Join(", ", names)}), reservoir holds {held:F1}, altar has had {run.Total:F1}");
                    mode.SetValue(comp, value);
                }
            }
        }

        private static void Sample(Run run)
        {
            if (run.Label.Contains("by hand"))
            {
                WorkReservoir(run);
            }
            float gained = run.Altar.Charge;
            run.Altar.Charge = 0f;
            run.Total += gained;
            run.Samples++;
            int elapsed = run.Elapsed;
            if (run.FullAfterDays < 0f && run.Total >= run.Altar.FullCharge)
            {
                run.FullAfterDays = elapsed / (float)GenDate.TicksPerDay;
                Note($"{run.Label}: a full charge's worth ({run.Altar.FullCharge:F0}) had come in after "
                    + $"{run.FullAfterDays:F2} days");
            }
            MaintainMachines(run);

            foreach (Pawn pawn in run.Pawns)
            {
                // Fed and content, so that they live through days on a bare field; rest is left
                // alone, so that they sleep.
                if (pawn.needs.food != null) pawn.needs.food.CurLevel = pawn.needs.food.MaxLevel;
                if (pawn.needs.joy != null) pawn.needs.joy.CurLevel = pawn.needs.joy.MaxLevel;
                if (pawn.needs.mood != null) pawn.needs.mood.CurLevel = pawn.needs.mood.MaxLevel;

                bool channelling = pawn.CurJobDef?.defName == "AW_ChannelMana";
                if (channelling)
                {
                    run.Channelling++;
                }
                if (pawn.HasPsylink && pawn.psychicEntropy.IsCurrentlyMeditating)
                {
                    run.Meditating++;
                }
                if (channelling && !run.InVisit)
                {
                    run.InVisit = true;
                    run.VisitTick = elapsed;
                    run.VisitTotal = run.Total - gained;
                }
                else if (!channelling && run.InVisit)
                {
                    run.InVisit = false;
                    Note($"{run.Label}: channelling from day {run.VisitTick / 60000f:F2} to {elapsed / 60000f:F2}, "
                        + $"{run.Total - run.VisitTotal:F1} units; {Describe(pawn)}");
                }
            }

            if (elapsed - run.DayTick >= GenDate.TicksPerDay)
            {
                Day(run, elapsed);
            }
        }

        /// <summary>The standard pump has no power net here, and pumps can break down.</summary>
        private static void MaintainMachines(Run run)
        {
            foreach (Building building in run.Altar.Map.listerBuildings.allBuildingsColonist)
            {
                if (!building.def.defName.StartsWith("TM_AetherPump", StringComparison.Ordinal))
                {
                    continue;
                }
                CompPowerTrader power = building.GetComp<CompPowerTrader>();
                if (power != null && !power.PowerOn)
                {
                    power.PowerOn = true;
                }
                CompBreakdownable breakdown = building.GetComp<CompBreakdownable>();
                if (breakdown != null && breakdown.BrokenDown)
                {
                    breakdown.Notify_Repaired();
                }
            }
        }

        private static void Day(Run run, int elapsed)
        {
            int ticks = elapsed - run.DayTick;
            int steps = run.Steps;
            Note($"{run.Label} day {run.Day}: +{run.Total - run.DayTotal:F1} units in {ticks} ticks, "
                + $"{steps - run.DaySteps} aether steps; total {run.Total:F1}{Surroundings(run)}{Activity(run)}");
            run.Day++;
            run.DayTick = elapsed;
            run.DayTotal = run.Total;
            run.DaySteps = steps;
            run.Samples = run.Channelling = run.Meditating = 0;
        }

        private static void End(Run run)
        {
            Sample(run);
            if (run.Elapsed - run.DayTick >= GenDate.TicksPerHour)
            {
                Day(run, run.Elapsed);
            }
            int ticks = run.Elapsed;
            int steps = run.Steps - run.StartSteps;
            float perDay = run.Total * GenDate.TicksPerDay / ticks;
            float perFullSteps = steps > 0 ? run.Total * StepsPerDay / steps : 0f;
            Note($"RESULT {run.Label}: {run.Total:F1} units in {ticks / 60000f:F2} days at {run.Mode} speed = "
                + $"{perDay:F1} per game day; {steps * 1000f / ticks:F1} aether steps per 1000 ticks "
                + $"(66.7 is every one); at every step that would be {perFullSteps:F1} per day; "
                + (run.FullAfterDays >= 0f
                    ? $"full charge after {run.FullAfterDays:F2} days"
                    : perDay > 0f
                        ? $"full charge would take {run.Altar.FullCharge / perDay:F1} days"
                        : "it never fills"));
        }

        private static string Describe(Pawn pawn)
        {
            string text = pawn.LabelShort + (pawn.HasPsylink ? " has a psylink" : string.Empty);
            if (BaseMod.Bridge.HasMana(pawn))
            {
                Traverse comp = Traverse.Create(CompNamed(pawn, "CompAbilityUserMagic"));
                text += $" mana {BaseMod.Bridge.ManaLevel(pawn):F2} of {BaseMod.Bridge.ManaMax(pawn):F2}, "
                    + $"recovery rate {comp.Field("mpRegenRate").GetValue<float>():F2}";
            }
            return text;
        }

        private static string Surroundings(Run run)
        {
            Map map = run.Altar.Map;
            string text = string.Empty;
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                ThingComp reservoir = CompNamed(building, "CompAetherReservoir");
                if (reservoir != null)
                {
                    object[] sample = { building.Position, 0f };
                    MethodInfo density = AccessTools.Method(run.Flow.GetType(), "TrySampleLocalCellDensityFast");
                    density.Invoke(run.Flow, sample);
                    text += $"; reservoir holds {Traverse.Create(reservoir).Property("StoredAether").GetValue<float>():F1}"
                        + $", air there {(float)sample[1] * 100f:F0} percent";
                }
                ThingComp pump = CompNamed(building, "CompAetherPump");
                if (pump != null)
                {
                    text += $"; pump's last step moved {Traverse.Create(pump).Property("LastStepTransferred").GetValue<float>():F3}";
                }
            }
            return text;
        }

        private static string Activity(Run run)
        {
            if (run.Pawns.Count == 0 || run.Samples == 0)
            {
                return string.Empty;
            }
            return $"; channelling {100f * run.Channelling / run.Samples:F1} percent of the time, meditating "
                + $"{100f * run.Meditating / run.Samples:F1} percent; {string.Join(", ", run.Pawns.Select(Describe))}";
        }
    }
}
