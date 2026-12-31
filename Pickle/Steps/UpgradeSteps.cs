using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Ordering, supplying and building the altar's upgrades, what they cost and the step
    /// they give.</summary>
    [PickleSteps]
    public class UpgradeSteps
    {
        private sealed class Notes
        {
            /// <summary>How many of each material there were before those for the upgrade were laid
            /// out.</summary>
            public Dictionary<ThingDef, int> Before;
        }

        private static readonly ConditionalWeakTable<PickleContext, Notes> Noted =
            new ConditionalWeakTable<PickleContext, Notes>();

        /// <summary>A census of an upgrade's materials, taken after every tick from their laying
        /// out. It may rise only by what is newly inside a drop pod or other skyfaller (something
        /// from outside), and fall only as the altar gains its step, by the upgrade's cost.</summary>
        private sealed class Watch
        {
            public PickleContext Ctx;
            public TestState State;
            public Building_PortalAltar Altar;
            public Dictionary<ThingDef, int> Cost;
            public int Step;
            public int Gained;
            public readonly Dictionary<ThingDef, int> Last = new Dictionary<ThingDef, int>();

            /// <summary>What was in the air after the last look, by stack.</summary>
            private Dictionary<int, int> inAir = new Dictionary<int, int>();

            public readonly List<string> Problems = new List<string>();

            public void Look()
            {
                int gained = Altar.Upgrade.Step - Step;
                Step = Altar.Upgrade.Step;
                Gained += gained;
                var air = new Dictionary<int, int>();
                foreach (KeyValuePair<ThingDef, List<Thing>> kind in ColonySteps.Stacks(State, Cost.Keys))
                {
                    int count = 0;
                    int newlyInAir = 0;
                    foreach (Thing thing in kind.Value)
                    {
                        count += thing.stackCount;
                        if (InAir(thing))
                        {
                            air[thing.thingIDNumber] = thing.stackCount;
                            inAir.TryGetValue(thing.thingIDNumber, out int before);
                            newlyInAir += Math.Max(0, thing.stackCount - before);
                        }
                    }
                    if (Last.TryGetValue(kind.Key, out int last))
                    {
                        // What came from outside, once what the altar took is allowed for.
                        int came = count - last + (gained > 0 ? Cost[kind.Key] : 0);
                        if ((came < 0 || came > newlyInAir) && Problems.Count < 10)
                        {
                            Problems.Add($"at tick {Find.TickManager.TicksGame} {kind.Key.defName} went from {last} "
                                + $"to {count} (steps gained: {gained}, newly in a drop pod: {newlyInAir})");
                        }
                    }
                    Last[kind.Key] = count;
                }
                inAir = air;
            }

            private static bool InAir(Thing thing)
            {
                for (IThingHolder holder = thing.ParentHolder; holder != null; holder = holder.ParentHolder)
                {
                    if (holder is Skyfaller || holder is ActiveTransporter)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        private static Watch watch;

        [AfterScenario]
        public void StopWatching(PickleContext ctx) => watch = null;

        /// <summary>Called after every tick of the tests.</summary>
        internal static void AfterTick() => watch?.Look();

        private static Building_PortalAltar Altar(PickleContext ctx) => TestState.Of(ctx).Altar(ctx);

        private static ThingDef Stone => DefDatabase<ThingDef>.GetNamed("BlocksGranite");

        /// <summary>The materials of a step, with a stone and a crystal to stand for their
        /// kinds.</summary>
        private static List<KeyValuePair<ThingDef, int>> MaterialsOf(Building_PortalAltar altar, int step)
        {
            AltarUpgradeCost cost = altar.Numbers.upgrades[step - 1];
            return new[]
            {
                new KeyValuePair<ThingDef, int>(Stone, cost.stoneBlocks),
                new KeyValuePair<ThingDef, int>(altar.Numbers.magicyte, cost.rawMagicyte),
                new KeyValuePair<ThingDef, int>(altar.Numbers.manaCrystalKinds[0], cost.manaCrystals)
            }.Where(p => p.Value > 0).ToList();
        }

        [Given("all the materials for the next upgrade lie beside the altar")]
        public Task LayOut(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Building_PortalAltar altar = Altar(ctx);
                ctx.Require(altar.Upgrade.Step < altar.Upgrade.MaxStep, "there is no further upgrade");
                List<KeyValuePair<ThingDef, int>> materials = MaterialsOf(altar, altar.Upgrade.Step + 1);
                Noted.GetValue(ctx, _ => new Notes()).Before =
                    ColonySteps.Count(state, materials.Select(p => p.Key));
                IntVec3 cell = new IntVec3(altar.OccupiedRect().minX - 2, 0, altar.Position.z);
                foreach (KeyValuePair<ThingDef, int> material in materials)
                {
                    for (int left = material.Value; left > 0; left -= material.Key.stackLimit)
                    {
                        Thing thing = ThingMaker.MakeThing(material.Key);
                        thing.stackCount = Math.Min(left, material.Key.stackLimit);
                        ctx.Require(GenPlace.TryPlaceThing(thing, cell, altar.Map, ThingPlaceMode.Near),
                            "no room for the " + material.Key.defName);
                    }
                    state.PlacedDefs.Add(material.Key);
                }
                watch = new Watch
                {
                    Ctx = ctx,
                    State = state,
                    Altar = altar,
                    Cost = materials.ToDictionary(p => p.Key, p => p.Value),
                    Step = altar.Upgrade.Step
                };
                watch.Look();
                ctx.Require(materials.All(p => watch.Last[p.Key] == Noted.GetValue(ctx, _ => new Notes()).Before[p.Key]
                    + p.Value), "not all the materials laid out are there to be counted");
            });
        }

        [Then("the altar has used up exactly that upgrade's materials, and none of those laid out were lost or duplicated")]
        public Task UsedExactly(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(watch != null && watch.Ctx == ctx, "no materials were laid out");
                watch.Look();
                ctx.Assert(watch.Gained == 1, $"the altar gained {watch.Gained} steps");
                ctx.Assert(watch.Problems.Count == 0, string.Join("; ", watch.Problems));
                ctx.Assert(watch.Altar.Upgrade.Held.Count == 0, "the altar still holds materials");
            });
        }

        /// <summary>Presses one of the altar's buttons.</summary>
        private static void Press(PickleContext ctx, string labelKey)
        {
            string label = labelKey.Translate();
            Command_Action button = Altar(ctx).GetGizmos().OfType<Command_Action>()
                .FirstOrDefault(c => c.defaultLabel == label);
            ctx.Assert(button != null, $"the altar has no button \"{label}\"");
            button.action();
        }

        [When("I order the altar's next upgrade")]
        public Task Order(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Press(ctx, "AW_UpgradeAltar");
                ctx.Assert(Altar(ctx).Upgrade.Ordered, "no upgrade was ordered");
            });
        }

        [When("I cancel the altar's upgrade")]
        public Task Cancel(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Press(ctx, "AW_CancelUpgrade");
                ctx.Assert(!Altar(ctx).Upgrade.Ordered, "the upgrade is still ordered");
            });
        }

        [When("the game runs until the altar is at upgrade step {int}, at most {int} ticks", TimeoutSeconds = 900)]
        public async Task UntilStep(PickleContext ctx, int step, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => Altar(ctx).UpgradeStep == step);
            await OnMain(() => ctx.Assert(done, $"the altar is at step {Altar(ctx).UpgradeStep}; {Status(ctx)}"));
        }

        [When("the game runs until the altar holds all the materials for the upgrade, at most {int} ticks",
            TimeoutSeconds = 400)]
        public async Task UntilSupplied(PickleContext ctx, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => Altar(ctx).Upgrade.HasAllMaterials);
            await OnMain(() => ctx.Assert(done, "the materials are not all there; " + Status(ctx)));
        }

        private static string Status(PickleContext ctx)
        {
            AltarUpgrade upgrade = Altar(ctx).Upgrade;
            return $"ordered: {upgrade.Ordered}, work: {upgrade.WorkShare}, held: "
                + string.Join(", ", upgrade.Held.Select(t => t.stackCount + " " + t.def.defName));
        }

        [Then("the materials for that upgrade have been used up")]
        public Task UsedUp(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(Noted.TryGetValue(ctx, out Notes notes) && notes.Before != null,
                    "no materials were laid out");
                ctx.Assert(Altar(ctx).Upgrade.Held.Count == 0, "the altar still holds materials");
                Dictionary<ThingDef, int> now = ColonySteps.Count(TestState.Of(ctx), notes.Before.Keys);
                List<string> left = notes.Before.Where(p => now[p.Key] != p.Value)
                    .Select(p => $"{p.Key.defName}: {p.Value} before, {now[p.Key]} now").ToList();
                ctx.Assert(left.Count == 0, "not used up: " + string.Join("; ", left));
            });
        }

        [Then("each of the three upgrades costs more than the one before")]
        public Task Dearer(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = Altar(ctx);
                List<float> values = Enumerable.Range(1, altar.Upgrade.MaxStep)
                    .Select(step => MaterialsOf(altar, step).Sum(p => p.Key.BaseMarketValue * p.Value))
                    .ToList();
                ctx.Assert(values.Count == 3 && values[0] < values[1] && values[1] < values[2],
                    "the materials are worth " + string.Join(", ", values));
            });
        }

        [Then("upgrade {int} needs unrefined magicyte and no aether crystals")]
        public Task MagicyteOnly(PickleContext ctx, int step)
        {
            return OnMain(() =>
            {
                AltarUpgradeCost cost = Altar(ctx).Numbers.upgrades[step - 1];
                ctx.Assert(Altar(ctx).Numbers.magicyte.defName == "RawMagicyte" && cost.rawMagicyte > 0
                    && cost.manaCrystals == 0, $"{cost.rawMagicyte} magicyte and {cost.manaCrystals} crystals");
            });
        }

        [Then("upgrade {int} needs aether crystals")]
        public Task NeedsCrystals(PickleContext ctx, int step)
        {
            return OnMain(() => ctx.Assert(Altar(ctx).Numbers.upgrades[step - 1].manaCrystals > 0,
                $"upgrade {step} needs no crystals"));
        }

        [Given("the altar is set to upgrade step {int}")]
        public Task SetStep(PickleContext ctx, int step)
        {
            return OnMain(() => { Altar(ctx).Upgrade.Step = step; });
        }

        [Then("the altar is at upgrade step {int}")]
        public Task AtStep(PickleContext ctx, int step)
        {
            return OnMain(() => ctx.Assert(Altar(ctx).UpgradeStep == step,
                $"the altar is at step {Altar(ctx).UpgradeStep}"));
        }

        /// <summary>The layers the drawing code draws now, each with a picture that loaded. A
        /// missing one would be drawn as the game's error picture.</summary>
        private static List<AltarLayer> Drawn(PickleContext ctx)
        {
            Building_PortalAltar altar = Altar(ctx);
            ctx.Require(altar.Spawned, "the altar is not on a map");
            List<AltarLayer> layers = AltarLayers.Shown(altar).ToList();
            List<string> missing = layers.Where(l => l.graphic.Graphic.MatSingle == BaseContent.BadMat)
                .Select(l => l.graphic.texPath).Distinct().ToList();
            ctx.Assert(missing.Count == 0, "no picture for: " + string.Join(", ", missing));
            return layers;
        }

        [Then("the altar shows {int} floating crystals")]
        public Task Crystals(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                int drawn = Drawn(ctx).Count(l => l.kind == AltarLayerKind.Crystal);
                ctx.Assert(drawn == count, $"{drawn} crystals are drawn");
            });
        }

        [Then("the altar is drawn with the brighter glow")]
        public Task Brighter(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Drawn(ctx).Any(l => l.kind == AltarLayerKind.Glow && l.brighter),
                "no brighter glow is drawn"));
        }

        [Then("the altar is not drawn with the brighter glow")]
        public Task NotBrighter(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!Drawn(ctx).Any(l => l.brighter), "the brighter glow is drawn"));
        }

        [Then("the encounter clock uses upgrade step {int}")]
        public Task ClockStep(PickleContext ctx, int step)
        {
            return OnMain(() =>
            {
                PortalTrip trip = TestState.Of(ctx).Trip(ctx);
                EncounterContext context = EncounterContext.For(trip, EncounterEnd.Home,
                    EncounterScheduler.StepFor(trip));
                ctx.Require(context != null, "there is no encounter context");
                ctx.Assert(context.upgradeStep == step, $"the clock uses step {context.upgradeStep}");
            });
        }

        [Then("the altar offers no further upgrade")]
        public Task NoFurther(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string label = "AW_UpgradeAltar".Translate();
                Building_PortalAltar altar = Altar(ctx);
                ctx.Assert(!altar.Upgrade.CanOrder
                    && !altar.GetGizmos().OfType<Command_Action>().Any(c => c.defaultLabel == label),
                    "a further upgrade can be ordered");
            });
        }
    }
}
