using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The base mod's pumps, conduits and reservoirs, its aether switch, and the link to
    /// it.</summary>
    [PickleSteps]
    public class AetherSteps
    {
        private const string PumpDef = "TM_AetherPump";
        private const string ConduitDef = "TM_AetherConduit";
        private const string ReservoirDef = "TM_AetherReservoir";

        /// <summary>What a stocked reservoir holds: the measured amount (research.md).</summary>
        private const float Stock = 150f;

        /// <summary>All a reservoir takes.</summary>
        private const float Capacity = 1500f;

        /// <summary>Right beside the altar's east edge, when the altar stands at (100, 100).</summary>
        private static readonly IntVec3 BesideCell = new IntVec3(102, 0, 100);

        /// <summary>Beside the conduits, a cell clear of the altar.</summary>
        private static readonly IntVec3 OnConduitsCell = new IntVec3(103, 0, 101);

        /// <summary>In the order they are used.</summary>
        private static readonly IntVec3[] PumpCells =
        {
            new IntVec3(106, 0, 100), new IntVec3(106, 0, 103), new IntVec3(106, 0, 97)
        };

        /// <summary>The bridge as it was before a scenario broke the link.</summary>
        private static IBaseModBridge wholeBridge;

        [AfterScenario]
        public void RestoreLink(PickleContext ctx)
        {
            if (wholeBridge != null)
            {
                BaseMod.Bridge = wholeBridge;
                wholeBridge = null;
            }
        }

        // --- pumps and conduits ------------------------------------------------------------------

        /// <summary>Leaves exactly this many pumps joined to the altar.</summary>
        [Given("{int} aether pumps are joined to the altar by conduits")]
        public Task Pumps(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                ctx.Require(count >= 1 && count <= PumpCells.Length, "one to three pumps, not " + count);
                TestState state = TestState.Of(ctx);
                Map map = state.Home(ctx);
                Remove(map, PumpDef);
                Remove(map, ConduitDef);
                // Along the row from the altar, then up and down past the pumps.
                for (int x = 102; x < 105; x++)
                {
                    Place(map, ConduitDef, new IntVec3(x, 0, 100));
                }
                for (int z = 97; z <= 103; z++)
                {
                    Place(map, ConduitDef, new IntVec3(105, 0, z));
                }
                for (int i = 0; i < count; i++)
                {
                    Place(map, PumpDef, PumpCells[i]);
                }
                state.PumpsPlaced = true;
                KeepPumpsRunning(map);
            });
        }

        [When("the conduits are removed")]
        public Task RemoveConduits(PickleContext ctx)
        {
            return OnMain(() => Remove(TestState.Of(ctx).Home(ctx), ConduitDef));
        }

        internal static void KeepPumpsRunning(Map map)
        {
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                if (building.def.defName != PumpDef)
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

        // --- reservoirs --------------------------------------------------------------------------

        [Given("a stocked aether reservoir hangs on the same conduits")]
        public Task StockedOnConduits(PickleContext ctx)
        {
            return OnMain(() => Reservoir(ctx, OnConduitsCell, Stock));
        }

        [Given("an empty aether reservoir hangs on the same conduits")]
        public Task EmptyOnConduits(PickleContext ctx)
        {
            return OnMain(() => Reservoir(ctx, OnConduitsCell, 0f));
        }

        [Given("a stocked aether reservoir stands right beside the altar")]
        public Task StockedBeside(PickleContext ctx)
        {
            return OnMain(() => Reservoir(ctx, BesideCell, Stock));
        }

        [Given("a full aether reservoir stands right beside the altar")]
        public Task FullBeside(PickleContext ctx)
        {
            return OnMain(() => Reservoir(ctx, BesideCell, Capacity));
        }

        [Given("a full aether reservoir hangs on the same conduits and is kept full")]
        public Task FullOnConduits(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Reservoir(ctx, OnConduitsCell, Capacity);
                TestState.Of(ctx).ReservoirKeptFull = true;
            });
        }

        internal static void TopUpReservoir(Map map)
        {
            Thing thing = OnConduitsCell.GetThingList(map).FirstOrDefault(t => t.def.defName == ReservoirDef);
            if (thing != null)
            {
                Store(TestPawns.CompNamed(thing, "CompAetherReservoir"), Capacity);
            }
        }

        private static void Store(ThingComp reservoir, float units)
        {
            AccessTools.Method(reservoir.GetType(), "SetStoredForTesting")
                .Invoke(reservoir, new object[] { units, -1, 0f });
        }

        /// <summary>Left in its default buffer mode, never switched.</summary>
        private static void Reservoir(PickleContext ctx, IntVec3 cell, float units)
        {
            Thing thing = Place(TestState.Of(ctx).Home(ctx), ReservoirDef, cell);
            ThingComp comp = TestPawns.CompNamed(thing, "CompAetherReservoir");
            ctx.Require(comp != null, "the reservoir has no reservoir comp");
            if (units > 0f)
            {
                Store(comp, units);
            }
        }

        [Then("the reservoir on the conduits has gained aether")]
        public Task ReservoirGained(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                Thing thing = OnConduitsCell.GetThingList(map).FirstOrDefault(t => t.def.defName == ReservoirDef);
                ctx.Require(thing != null, "there is no reservoir on the conduits");
                float held = Traverse.Create(TestPawns.CompNamed(thing, "CompAetherReservoir"))
                    .Property("StoredAether").GetValue<float>();
                ctx.Assert(held > 0f, "the reservoir holds " + held);
            });
        }

        // --- the altar's end of the pipes ----------------------------------------------------------

        [When("{int} units of {word} aether arrive at the altar through the pipes")]
        public Task Arrive(PickleContext ctx, int units, string kind)
        {
            return OnMain(() =>
            {
                // The base mod's numbers: -1 is pure mana, 0 to 3 are the others.
                int slot = Array.IndexOf(new[] { "pure", "necrotic", "wild", "anima", "void" }, kind) - 1;
                ctx.Require(slot >= -1, "unknown kind of aether: " + kind);
                float taken = Traverse.Create(Intake(ctx))
                    .Method("AcceptFluidFromPipe", new object[] { slot, (float)units }).GetValue<float>();
                ctx.Assert(Math.Abs(taken - units) < 0.01f, $"the altar took {taken} of {units} units");
            });
        }

        [Then("the altar asks the pipes for no more aether")]
        public Task AsksForNoMore(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(
                !Traverse.Create(Intake(ctx)).Property("CanAcceptFromPipe").GetValue<bool>(),
                "the altar still asks for aether"));
        }

        private static ThingComp Intake(PickleContext ctx)
        {
            ThingComp intake = TestPawns.CompNamed(TestState.Of(ctx).Altar(ctx), "CompAetherIntake");
            ctx.Require(intake != null, "the altar has no connection to the pipes");
            return intake;
        }

        // --- the base mod ------------------------------------------------------------------------

        [Given("the base mod's aether system is switched {word}")]
        public Task SwitchAether(PickleContext ctx, string word)
        {
            return OnMain(() =>
            {
                ctx.Require(word == "on" || word == "off", "on or off, not " + word);
                TestPawns.SetAether(word == "on");
            });
        }

        [When("the link to the base mod is treated as broken")]
        public Task BreakLink(PickleContext ctx)
        {
            return OnMain(() =>
            {
                wholeBridge ??= BaseMod.Bridge;
                BaseMod.Bridge = new MissingBridge();
            });
        }

        [Given("the cooldown option is set to {int} days")]
        public Task Cooldown(PickleContext ctx, int days)
        {
            return OnMain(() => { AethericWondersMod.Settings.cooldownDays = days; });
        }

        // --- placing -----------------------------------------------------------------------------

        private static Thing Place(Map map, string defName, IntVec3 cell)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamed(defName);
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ColonySteps.AltarStuff : null);
            if (def.CanHaveFaction)
            {
                thing.SetFaction(Faction.OfPlayer);
            }
            return GenSpawn.Spawn(thing, cell, map, Rot4.North);
        }

        private static void Remove(Map map, string defName)
        {
            List<Thing> things = map.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed(defName)).ToList();
            foreach (Thing thing in things)
            {
                thing.Destroy();
            }
        }
    }
}
