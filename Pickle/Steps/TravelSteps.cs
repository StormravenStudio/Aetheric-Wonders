using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Crossing: orders through the send window's own accept, and where everyone ends up.</summary>
    [PickleSteps]
    public class TravelSteps
    {
        private const int CrossingTicks = 15000;
        private const float BesideCells = 6f;

        [When("I send {string} through to the far side and wait until they arrive", TimeoutSeconds = 400)]
        public async Task SendOver(PickleContext ctx, string names)
        {
            await OnMain(() => Order(ctx, names, fromAltar: true));
            await WaitForArrival(ctx, names, far: true, CrossingTicks);
        }

        [When("I send {string} back home and wait until they arrive", TimeoutSeconds = 400)]
        public async Task SendBack(PickleContext ctx, string names)
        {
            await OnMain(() => Order(ctx, names, fromAltar: false));
            await WaitForArrival(ctx, names, far: false, CrossingTicks);
        }

        [When("I order {string} through from the altar")]
        public Task OrderThrough(PickleContext ctx, string names)
        {
            return OnMain(() => Order(ctx, names, fromAltar: true));
        }

        [When("I order {string} to carry {string} home")]
        public Task OrderCarry(PickleContext ctx, string carrier, string carried)
        {
            return OnMain(() => Order(ctx, carrier + "," + carried, fromAltar: false));
        }

        [When("the game runs until everyone in {string} is on the far side, at most {int} ticks", TimeoutSeconds = 400)]
        public Task UntilFar(PickleContext ctx, string names, int ticks) => WaitForArrival(ctx, names, true, ticks);

        [When("the game runs until everyone in {string} is on the home side, at most {int} ticks", TimeoutSeconds = 400)]
        public Task UntilHome(PickleContext ctx, string names, int ticks) => WaitForArrival(ctx, names, false, ticks);

        // --- carrying, and the right-click menu -------------------------------------------------------

        [Given("{string} is drafted and carrying {string}", TimeoutSeconds = 120)]
        public async Task DraftedCarrying(PickleContext ctx, string carrier, string carried)
        {
            await OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Pawn pawn = state.Pawn(ctx, carrier);
                pawn.drafter.Drafted = true;
                Job job = JobMaker.MakeJob(JobDefOf.CarryDownedPawnDrafted, state.Pawn(ctx, carried));
                job.count = 1;
                ctx.Require(pawn.jobs.TryTakeOrderedJob(job, JobTag.DraftedOrder), "the order to carry was not taken");
            });
            bool done = await TickUntil(ctx, 1200, () =>
            {
                TestState state = TestState.Of(ctx);
                Pawn pawn = state.Pawn(ctx, carrier);
                return pawn.carryTracker.CarriedThing == state.Pawn(ctx, carried)
                    && pawn.CurJobDef != JobDefOf.CarryDownedPawnDrafted;
            });
            await OnMain(() => ctx.Require(done, $"{carrier} never stood carrying {carried}"));
        }

        [Then("the altar's enter option for {string} is refused, and says why")]
        public Task EnterRefused(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                List<FloatMenuOption> options = Menu(ctx, name, altar);
                string refusal = "CannotEnterPortal".Translate(altar.Label) + ": ";
                ctx.Assert(!options.Any(o => !o.Disabled && o.Label.StartsWith(altar.EnterString, StringComparison.Ordinal)),
                    name + " is offered to enter");
                ctx.Assert(options.Any(o => o.Disabled && o.Label.StartsWith(refusal, StringComparison.Ordinal)
                    && o.Label.Length > refusal.Length), "no refusal with a reason: " + Labels(options));
            });
        }

        [When("{string} takes the altar's enter option")]
        public Task TakeEnter(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                List<FloatMenuOption> options = Menu(ctx, name, altar);
                FloatMenuOption option = options.FirstOrDefault(o => !o.Disabled
                    && o.Label.StartsWith(altar.EnterString, StringComparison.Ordinal));
                ctx.Assert(option != null, $"{name} can't enter: {Labels(options)}");
                option.action();
            });
        }

        /// <summary>The menu the player gets by right-clicking the thing with this pawn
        /// selected.</summary>
        private static List<FloatMenuOption> Menu(PickleContext ctx, string name, Thing thing)
        {
            Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
            Current.Game.CurrentMap = thing.Map;
            return FloatMenuMakerMap.GetOptions(new List<Pawn> { pawn }, thing.Position.ToVector3Shifted(), out _);
        }

        private static string Labels(List<FloatMenuOption> options) => string.Join("; ", options.Select(o => o.Label));

        private static void Order(PickleContext ctx, string names, bool fromAltar)
        {
            TestState state = TestState.Of(ctx);
            Building_PortalEnd end = fromAltar ? (Building_PortalEnd)state.Altar(ctx) : state.PortalBack(ctx);
            List<Pawn> pawns = state.PawnList(ctx, names);
            foreach (Pawn pawn in pawns)
            {
                if (pawn.drafter != null && pawn.Drafted)
                {
                    pawn.drafter.Drafted = false;
                }
            }
            Dialog_SendThroughPortal window = new Dialog_SendThroughPortal(end);
            window.Recalculate();
            foreach (Pawn pawn in pawns)
            {
                TransferableOneWay choice = window.Transferables.FirstOrDefault(t => t.things.Contains(pawn));
                ctx.Assert(choice != null, pawn.LabelShort + " can't be chosen in the send window");
                choice.AdjustTo(1);
            }
            window.TryAccept();
        }

        private static async Task WaitForArrival(PickleContext ctx, string names, bool far, int ticks)
        {
            bool arrived = await TickUntil(ctx, ticks, () =>
            {
                TestState state = TestState.Of(ctx);
                Map target = far ? state.Far(ctx) : state.Home(ctx);
                bool all = true;
                foreach (Pawn pawn in state.PawnList(ctx, names))
                {
                    bool there = pawn.MapHeld == target && (pawn.Spawned
                        || (pawn.ParentHolder is Pawn_CarryTracker tracker && tracker.pawn.CurJobDef != JobDefOf.HaulToPortal));
                    all &= there;
                    // Home again, people unload their packs. Drafted as they arrive, the first ones
                    // still have everything when the last one is through.
                    if (there && !far && pawn.Spawned && !pawn.Downed && pawn.drafter != null
                        && pawn.DevelopmentalStage.Adult() && !pawn.Drafted)
                    {
                        pawn.drafter.Drafted = true;
                    }
                }
                return all;
            });
            await OnMain(() => ctx.Assert(arrived, "they did not all arrive: " + names));
            // The flags of a crossing are settled on the tick after it.
            await TickUntil(ctx, 2, () => false);
        }

        [When("I order {string} through from the portal back")]
        public Task OrderBack(PickleContext ctx, string names)
        {
            return OnMain(() => Order(ctx, names, fromAltar: false));
        }

        [When("everyone in {string} is placed on the far side")]
        public Task PlaceFar(PickleContext ctx, string names)
        {
            return OnMain(() => MoveBeside(ctx, TestState.Of(ctx).PawnList(ctx, names), 4));
        }

        [When("every colonist of the colony is placed on the far side")]
        public Task PlaceAllFar(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<Pawn> colonists = TestState.Of(ctx).Home(ctx).mapPawns.FreeColonistsSpawned.ToList();
                ctx.Require(colonists.Count > 0, "there is no colonist to move");
                MoveBeside(ctx, colonists, 10);
            });
        }

        [When("everyone in {string} is placed on the portal back")]
        public Task PlaceOn(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Building_PortalBack portalBack = state.PortalBack(ctx);
                List<IntVec3> cells = portalBack.OccupiedRect().Cells.ToList();
                List<Pawn> pawns = state.PawnList(ctx, names);
                for (int i = 0; i < pawns.Count; i++)
                {
                    Move(pawns[i], cells[i % cells.Count], portalBack.Map);
                }
            });
        }

        [When("everyone in {string} is placed {int} cells from the portal back")]
        public Task PlaceAway(PickleContext ctx, string names, int cells)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Building_PortalBack portalBack = state.PortalBack(ctx);
                Map map = portalBack.Map;
                foreach (Pawn pawn in state.PawnList(ctx, names))
                {
                    IntVec3 cell = GenRadial.RadialCellsAround(portalBack.Position, cells + 8f, false)
                        .FirstOrDefault(c => c.InBounds(map) && c.DistanceTo(portalBack.Position) >= cells
                            && c.Standable(map) && c.GetFirstPawn(map) == null
                            && map.reachability.CanReach(c, portalBack, PathEndMode.Touch,
                                TraverseParms.For(TraverseMode.PassDoors)));
                    ctx.Require(cell != default(IntVec3), $"no room {cells} cells from the portal back");
                    Move(pawn, cell, map);
                }
            });
        }

        private static void MoveBeside(PickleContext ctx, List<Pawn> pawns, int radius)
        {
            Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
            Map map = portalBack.Map;
            CellRect footprint = portalBack.OccupiedRect();
            foreach (Pawn pawn in pawns)
            {
                ctx.Require(CellFinder.TryFindRandomCellNear(portalBack.Position, map, radius,
                    c => c.Standable(map) && !footprint.Contains(c) && c.GetFirstPawn(map) == null, out IntVec3 cell),
                    "no room beside the portal back");
                Move(pawn, cell, map);
            }
        }

        /// <summary>Moves a pawn with everything on it, and no unload flag.</summary>
        private static void Move(Pawn pawn, IntVec3 cell, Map map)
        {
            pawn.DeSpawn();
            GenSpawn.Spawn(pawn, cell, map);
            if (pawn.inventory != null)
            {
                pawn.inventory.UnloadEverything = false;
            }
        }

        [Then("everyone in {string} is on the far side")]
        public Task OnFar(PickleContext ctx, string names)
        {
            return OnMain(() => RequireSide(ctx, names, TestState.Of(ctx).Far(ctx), "the far side"));
        }

        [Then("everyone in {string} is on the home side")]
        public Task OnHome(PickleContext ctx, string names)
        {
            return OnMain(() => RequireSide(ctx, names, TestState.Of(ctx).Home(ctx), "the home side"));
        }

        private static void RequireSide(PickleContext ctx, string names, Map map, string side)
        {
            foreach (Pawn pawn in TestState.Of(ctx).PawnList(ctx, names))
            {
                ctx.Assert(pawn.MapHeld == map, $"{pawn.LabelShort} is not on {side}");
            }
        }

        [Then("everyone in {string} is beside the portal back")]
        public Task BesidePortalBack(PickleContext ctx, string names)
        {
            return OnMain(() => RequireBeside(ctx, names, TestState.Of(ctx).PortalBack(ctx)));
        }

        [Then("everyone in {string} is beside the altar")]
        public Task BesideAltar(PickleContext ctx, string names)
        {
            return OnMain(() => RequireBeside(ctx, names, TestState.Of(ctx).Altar(ctx)));
        }

        private static void RequireBeside(PickleContext ctx, string names, Thing building)
        {
            CellRect rect = building.OccupiedRect();
            foreach (Pawn pawn in TestState.Of(ctx).PawnList(ctx, names))
            {
                IntVec3 cell = pawn.PositionHeld;
                ctx.Assert(pawn.MapHeld == building.Map && rect.ClosestCellTo(cell).DistanceTo(cell) <= BesideCells
                    && cell.Standable(building.Map), $"{pawn.LabelShort} is not beside it, but at {cell}");
            }
        }

        [Then("{string} can be sent through from the altar")]
        public Task CanBeSent(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                ctx.Assert(InWindow(altar, pawn), name + " can't be chosen in the send window");
                ctx.Assert(RightClick(altar, pawn).Any(o => !o.Disabled && o.Label == altar.EnterString),
                    name + " has no option to enter");
            });
        }

        [Then("{string} cannot be sent through from the altar")]
        public Task CannotBeSent(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                ctx.Assert(!InWindow(altar, pawn), name + " can be chosen in the send window");
                ctx.Assert(!RightClick(altar, pawn).Any(o => !o.Disabled && o.Label == altar.EnterString),
                    name + " has an option to enter");
                ctx.Assert(!TravellerRules.CanTravel(pawn).Reason.NullOrEmpty(), "there is no reason for the refusal");
            });
        }

        private static bool InWindow(Building_PortalEnd end, Pawn pawn)
        {
            Dialog_SendThroughPortal window = new Dialog_SendThroughPortal(end);
            window.Recalculate();
            return window.Transferables.Any(t => t.things.Contains(pawn));
        }

        /// <summary>The right-click menu on the portal with that pawn selected.</summary>
        private static List<FloatMenuOption> RightClick(Building_PortalEnd end, Pawn pawn)
        {
            Current.Game.CurrentMap = end.Map;
            return FloatMenuMakerMap.GetOptions(new List<Pawn> { pawn }, end.DrawPos, out _);
        }

        [When("I open the send-through window at the altar")]
        public Task OpenWindow(PickleContext ctx)
        {
            return OnMain(() => Find.WindowStack.Add(new Dialog_SendThroughPortal(TestState.Of(ctx).Altar(ctx))));
        }
    }
}
