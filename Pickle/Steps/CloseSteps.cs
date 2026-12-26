using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The clock, closing, the stranded, the far map and the walk home.</summary>
    [PickleSteps]
    public class CloseSteps
    {
        /// <summary>What a scenario noted, to compare with later.</summary>
        private sealed class Notes
        {
            public PlanetTile? Destination;
            public int? TicksLeft;
            public readonly Dictionary<int, bool> OnHomeSide = new Dictionary<int, bool>();
        }

        private static readonly ConditionalWeakTable<PickleContext, Notes> Noted =
            new ConditionalWeakTable<PickleContext, Notes>();

        private static Notes NotesOf(PickleContext ctx) => Noted.GetValue(ctx, _ => new Notes());

        // --- the clock -------------------------------------------------------------------------------

        [When("the portal has {float} days left")]
        public Task SetDaysLeft(PickleContext ctx, float days)
        {
            return OnMain(() =>
            {
                TestState.Of(ctx).Trip(ctx).closesTick = Find.TickManager.TicksGame
                    + (int)Math.Round(days * GenDate.TicksPerDay);
            });
        }

        [Then("the portal has between {float} and {float} days left")]
        public Task DaysLeft(PickleContext ctx, float low, float high)
        {
            return OnMain(() =>
            {
                float days = TestState.Of(ctx).Trip(ctx).TicksLeft / (float)GenDate.TicksPerDay;
                ctx.Assert(days >= low - 0.001f && days <= high + 0.001f, $"the portal has {days} days left");
            });
        }

        [Then("the altar and the portal back show the same time left")]
        public Task SameTimeLeft(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                string line = "AW_PortalTimeLeft".Translate(state.Trip(ctx).TicksLeft.ToStringTicksToPeriod());
                ctx.Assert(state.Altar(ctx).GetInspectString().Contains(line), "the altar does not show: " + line);
                ctx.Assert(state.PortalBack(ctx).GetInspectString().Contains(line), "the portal back does not show: " + line);
            });
        }

        [Then("{int} low-time warnings have been sent")]
        public Task Warnings(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                int sent = LowTimeWarnings().Count();
                ctx.Assert(sent == count, $"{sent} low-time warnings have been sent");
            });
        }

        [Then("the low-time warning points at {string}")]
        public Task WarningPointsAt(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Letter letter = LowTimeWarnings().LastOrDefault();
                ctx.Require(letter != null, "there is no low-time warning");
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                ctx.Assert(letter.lookTargets?.targets?.Any(t => t.Thing == pawn) == true,
                    "the warning does not point at " + name);
            });
        }

        private static IEnumerable<Letter> LowTimeWarnings()
        {
            string label = "AW_PortalLowLabel".Translate();
            return Find.Archive.ArchivablesListForReading.OfType<Letter>().Where(l => l.Label.Resolve() == label);
        }

        [When("I note the time left")]
        public Task NoteTimeLeft(PickleContext ctx)
        {
            return OnMain(() => { NotesOf(ctx).TicksLeft = TestState.Of(ctx).Trip(ctx).TicksLeft; });
        }

        [Then("the time left is the noted one")]
        public Task NotedTimeLeft(PickleContext ctx)
        {
            return OnMain(() =>
            {
                int? noted = NotesOf(ctx).TicksLeft;
                ctx.Require(noted != null, "no time was noted");
                int left = TestState.Of(ctx).Trip(ctx).TicksLeft;
                ctx.Assert(Math.Abs(left - noted.Value) <= 250, $"{noted} ticks were left, now {left}");
            });
        }

        [When("I note the destination")]
        public Task NoteDestination(PickleContext ctx)
        {
            return OnMain(() => { NotesOf(ctx).Destination = TestState.Of(ctx).Trip(ctx).destination.Tile; });
        }

        [Then("the destination differs from the noted one")]
        public Task DestinationDiffers(PickleContext ctx)
        {
            return OnMain(() =>
            {
                PlanetTile? noted = NotesOf(ctx).Destination;
                ctx.Require(noted != null, "no destination was noted");
                ctx.Assert(TestState.Of(ctx).Trip(ctx).destination.Tile != noted.Value, "it is the same place");
            });
        }

        // --- closing ---------------------------------------------------------------------------------

        [When("the portal is closed early")]
        public Task CloseEarly(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState.Of(ctx).Trip(ctx);
                GameComponent_Portal.Instance.CloseTrip();
            });
        }

        [When("I choose to close the portal at the altar")]
        public Task ChooseClose(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Command_Action command = CloseCommand(TestState.Of(ctx).Altar(ctx));
                ctx.Assert(command != null, "the altar has no button to close the portal");
                command.action();
            });
        }

        [Then("the portal back offers no way to close the portal")]
        public Task NoWayBack(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Building_PortalBack portalBack = state.PortalBack(ctx);
                ctx.Assert(CloseCommand(portalBack) == null, "the portal back has a button to close the portal");
                string close = "AW_ClosePortal".Translate();
                Pawn pawn = portalBack.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault();
                ctx.Require(pawn != null, "nobody is on the far side");
                ctx.Assert(!portalBack.GetFloatMenuOptions(pawn).Any(o => o.Label.Contains(close)),
                    "the portal back has an option to close the portal");
            });
        }

        private static Command_Action CloseCommand(Building building)
        {
            string label = "AW_ClosePortal".Translate();
            return building.GetGizmos().OfType<Command_Action>().FirstOrDefault(c => c.defaultLabel == label);
        }

        private static Dialog_MessageBox Confirmation(PickleContext ctx)
        {
            Dialog_MessageBox dialog = Find.WindowStack.Windows.OfType<Dialog_MessageBox>().LastOrDefault();
            ctx.Assert(dialog != null, "no confirmation is open");
            return dialog;
        }

        [Then("a confirmation is open that names {string}")]
        public Task ConfirmationNames(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                string text = Confirmation(ctx).text.Resolve();
                ctx.Assert(text.Contains(name), "the confirmation does not name " + name + ": " + text);
            });
        }

        [When("I cancel the confirmation")]
        public Task Cancel(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Dialog_MessageBox dialog = Confirmation(ctx);
                dialog.buttonBAction?.Invoke();
                dialog.Close(doCloseSound: false);
            });
        }

        [When("I accept the confirmation")]
        public Task Accept(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Dialog_MessageBox dialog = Confirmation(ctx);
                dialog.buttonAAction();
                dialog.Close(doCloseSound: false);
            });
        }

        [Then("no portal back stands on the far side")]
        public Task NoPortalBack(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!Find.Maps.Any(m => m.listerThings.AllThings.OfType<Building_PortalBack>().Any()),
                "a portal back still stands"));
        }

        [Then("nobody can cross from the altar")]
        public Task NobodyCrosses(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                string send = altar.EnterString + "...";
                ctx.Assert(!altar.IsEnterable(out _), "the altar can be entered");
                ctx.Assert(!altar.GetGizmos().OfType<Command_Action>().Any(c => c.defaultLabel == send),
                    "the altar has a button to send pawns through");
            });
        }

        [Then("the player was told that {string} are stranded")]
        public Task ToldStranded(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                string label = "AW_PortalClosedLabel".Translate();
                ChoiceLetter letter = Find.Archive.ArchivablesListForReading.OfType<ChoiceLetter>()
                    .LastOrDefault(l => l.Label.Resolve() == label);
                ctx.Assert(letter != null, "there is no message that the portal closed");
                string text = letter.Text.Resolve();
                List<string> missing = TestState.Names(names).Where(n => !text.Contains(n)).ToList();
                ctx.Assert(missing.Count == 0, $"not named: {string.Join(", ", missing)} in: {text}");
            });
        }

        [Then("nobody is still trying to use the portal")]
        public Task NobodyTrying(PickleContext ctx)
        {
            return OnMain(() =>
            {
                var problems = new List<string>();
                foreach (Map map in Find.Maps)
                {
                    problems.AddRange(map.mapPawns.AllPawnsSpawned
                        .Where(p => p.CurJobDef == JobDefOf.EnterPortal || p.CurJobDef == JobDefOf.HaulToPortal)
                        .Select(p => $"{p.LabelShort} has the job {p.CurJobDef.defName}"));
                    if (map.lordManager.lords.Any(l => l.LordJob is LordJob_LoadAndEnterPortal))
                    {
                        problems.Add("a group is still loading");
                    }
                    problems.AddRange(map.listerThings.AllThings.OfType<Building_PortalEnd>()
                        .Where(e => e.LoadInProgress).Select(e => e.LabelShort + " still has something to load"));
                }
                ctx.Assert(problems.Count == 0, string.Join("; ", problems));
            });
        }

        [When("the game runs until {string} is carrying {string}, at most {int} ticks", TimeoutSeconds = 300)]
        public async Task RunUntilCarrying(PickleContext ctx, string carrier, string carried, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () =>
            {
                TestState state = TestState.Of(ctx);
                return state.Pawn(ctx, carrier).carryTracker.CarriedThing == state.Pawn(ctx, carried);
            });
            await OnMain(() => ctx.Assert(done, $"{carrier} never carried {carried}"));
        }

        [When("I note where everyone in {string} is")]
        public Task NoteSides(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                foreach (Pawn pawn in state.PawnList(ctx, names))
                {
                    ctx.Require(pawn.MapHeld != null, pawn.LabelShort + " is on no map");
                    NotesOf(ctx).OnHomeSide[pawn.thingIDNumber] = pawn.MapHeld == state.Home(ctx);
                }
            });
        }

        [Then("everyone in {string} is on the side noted")]
        public Task NotedSides(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                foreach (Pawn pawn in state.PawnList(ctx, names))
                {
                    ctx.Require(NotesOf(ctx).OnHomeSide.TryGetValue(pawn.thingIDNumber, out bool home),
                        "no side was noted for " + pawn.LabelShort);
                    Map expected = home ? state.Home(ctx) : state.Far(ctx);
                    ctx.Assert(pawn.MapHeld == expected, $"{pawn.LabelShort} is not on the side noted");
                }
            });
        }

        // --- losing the altar or the colony ------------------------------------------------------------

        [When("the portal altar is destroyed")]
        public Task DestroyAltar(PickleContext ctx) =>
            LoseAltar(ctx, true, altar => altar.Destroy(DestroyMode.KillFinalize));

        [When("the portal altar is deconstructed")]
        public Task DeconstructAltar(PickleContext ctx) =>
            LoseAltar(ctx, true, altar => altar.Destroy(DestroyMode.Deconstruct));

        [When("the portal altar is taken off the map")]
        public Task DespawnAltar(PickleContext ctx) => LoseAltar(ctx, false, altar => altar.DeSpawn());

        /// <summary>What the altar leaves behind of itself is cleared away, so that a census is not
        /// thrown off by stone and silver that come back from it. No more than that may appear. The
        /// materials it held for an upgrade stay, and so does what pawns there carried and may put
        /// down: by count, because these may end up in one stack with the refund.</summary>
        private static Task LoseAltar(PickleContext ctx, bool refunds, Action<Building_PortalAltar> lose)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                Map map = altar.Map;
                CellRect area = altar.OccupiedRect().ExpandedBy(6).ClipInsideMap(map);
                Dictionary<ThingDef, int> keep = new Dictionary<ThingDef, int>();
                IEnumerable<Thing> carried = map.mapPawns.AllPawnsSpawned.Where(p => area.Contains(p.Position))
                    .Select(p => p is Pawn_GhostThief ghost ? ghost.Loot : p.carryTracker?.CarriedThing)
                    .Where(t => t != null && t.def.category == ThingCategory.Item);
                foreach (Thing thing in ItemsIn(map, area).Distinct().Concat(altar.Upgrade.Held).Concat(carried))
                {
                    keep.TryGetValue(thing.def, out int count);
                    keep[thing.def] = count + thing.stackCount;
                }
                // At most the share that deconstructing gives back, rounded up.
                Dictionary<ThingDef, int> refund = new Dictionary<ThingDef, int>();
                if (refunds)
                {
                    foreach (ThingDefCountClass cost in altar.def.CostListAdjusted(altar.Stuff))
                    {
                        refund[cost.thingDef] = (int)Math.Ceiling(cost.count * altar.def.resourcesFractionWhenDeconstructed);
                    }
                }
                lose(altar);
                foreach (IGrouping<ThingDef, Thing> kind in ItemsIn(map, area).Distinct().GroupBy(t => t.def).ToList())
                {
                    keep.TryGetValue(kind.Key, out int wanted);
                    int surplus = kind.Sum(t => t.stackCount) - wanted;
                    refund.TryGetValue(kind.Key, out int due);
                    ctx.Assert(surplus <= due,
                        $"{surplus} more {kind.Key.defName} lie there, and the altar gives back at most {due}");
                    foreach (Thing thing in kind.ToList())
                    {
                        if (surplus <= 0)
                        {
                            break;
                        }
                        int gone = Math.Min(surplus, thing.stackCount);
                        surplus -= gone;
                        thing.SplitOff(gone).Destroy();
                    }
                }
            });
        }

        private static IEnumerable<Thing> ItemsIn(Map map, CellRect area)
        {
            return area.Cells.SelectMany(c => c.GetThingList(map)).Where(t => t.def.category == ThingCategory.Item);
        }

        [When("the home colony is abandoned", TimeoutSeconds = 120)]
        public async Task Abandon(PickleContext ctx)
        {
            await OnMain(() =>
            {
                MapParent home = TestState.Of(ctx).Home(ctx).Parent;
                SettlementAbandonUtility.TryAbandonViaInterface(home);
                // The game asks first when colony pawns are there.
                Dialog_MessageBox dialog = Find.WindowStack.Windows.OfType<Dialog_MessageBox>().LastOrDefault();
                if (dialog != null)
                {
                    dialog.buttonAAction();
                    dialog.Close(doCloseSound: false);
                }
            });
            await FinishLongEvents(ctx);
        }

        [Then("the game is not over")]
        public Task NotOver(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!Find.GameEnder.gameEnding
                && !Find.LetterStack.LettersListForReading.Any(l => l.def == LetterDefOf.GameEnded),
                "the game is over"));
        }

        // --- the far map -----------------------------------------------------------------------------

        private static Map FarMap() => Find.Maps.FirstOrDefault(m => m.Parent is PortalDestination);

        [Then("the far map is gone")]
        public Task FarGone(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(FarMap() == null, "the far map is still there"));
        }

        [Then("the far map is still there")]
        public Task FarThere(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(FarMap() != null, "the far map is gone"));
        }

        [When("{int} {string} are stored on the far side")]
        public Task Store(PickleContext ctx, int count, string defName)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                Thing thing = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(defName));
                thing.stackCount = count;
                ctx.Require(GenPlace.TryPlaceThing(thing, portalBack.Position, portalBack.Map, ThingPlaceMode.Near),
                    "no room for the items");
            });
        }

        [When("{string} is kept healthy")]
        public Task KeptHealthy(PickleContext ctx, string name)
        {
            return OnMain(() => TestPawns.FillNeeds(TestState.Of(ctx).Pawn(ctx, name)));
        }

        // --- walking home -----------------------------------------------------------------------------

        [When("everyone in {string} forms a caravan on the far side and sets out for home", TimeoutSeconds = 120)]
        public async Task WalkHome(PickleContext ctx, string names)
        {
            await OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                FormCaravan(ctx, state.Far(ctx), state.PawnList(ctx, names), state.Home(ctx));
            });
            await FinishLongEvents(ctx);
        }

        [When("a caravan from the colony reaches the far site and takes {string} away", TimeoutSeconds = 120)]
        public async Task Fetch(PickleContext ctx, string names)
        {
            await OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Map far = state.Far(ctx);
                Map home = state.Home(ctx);
                Pawn helper = TestPawns.Person(PawnKindDefOf.Colonist, Faction.OfPlayer);
                TestPawns.FillNeeds(helper);
                Caravan caravan = CaravanMaker.MakeCaravan(new[] { helper }, Faction.OfPlayer, far.Tile, true);
                CaravanEnterMapUtility.Enter(caravan, far, CaravanEnterMode.Edge);
                List<Pawn> pawns = state.PawnList(ctx, names);
                pawns.Add(helper);
                FormCaravan(ctx, far, pawns, home);
            });
            await FinishLongEvents(ctx);
        }

        /// <summary>The far map's own form-caravan window, with just these pawns, every item that is the
        /// colony's (carried or lying there, as a downed pawn's things are), and the colony as the
        /// destination. What is left behind goes with the far map, so it has to be chosen.</summary>
        private static void FormCaravan(PickleContext ctx, Map map, List<Pawn> pawns, Map home)
        {
            FormCaravanComp comp = map.Parent.GetComponent<FormCaravanComp>();
            ctx.Assert(comp != null && comp.CanReformNow(), "no caravan can be formed there now");
            Dialog_FormCaravan window = new Dialog_FormCaravan(map, reform: true);
            window.PostOpen();
            // The window turns to the world to have a route picked; the step picks it below.
            Find.WorldRoutePlanner.Stop();
            CameraJumper.TryHideWorld();
            List<TransferableOneWay> choices = Traverse.Create(window).Field("transferables")
                .GetValue<List<TransferableOneWay>>();
            foreach (TransferableOneWay choice in choices.Where(c => c.AnyThing is Pawn))
            {
                choice.AdjustTo(pawns.Contains((Pawn)choice.AnyThing) ? 1 : 0);
            }
            foreach (Pawn pawn in pawns)
            {
                ctx.Assert(choices.Any(c => c.things.Contains(pawn)), pawn.LabelShort + " can't be chosen for the caravan");
            }
            // The far side's own items stay out: stacked with the colony's, they would upset the census.
            HashSet<int> farItems = TestState.Of(ctx).FarItems;
            foreach (TransferableOneWay choice in choices.Where(c => c.HasAnyThing && !(c.AnyThing is Pawn)).ToList())
            {
                choice.things.RemoveAll(t => farItems.Contains(t.thingIDNumber));
                if (choice.HasAnyThing)
                {
                    choice.AdjustTo(choice.GetMaximumToTransfer());
                }
                else
                {
                    choices.Remove(choice);
                }
            }
            window.Notify_ChoseRoute(home.Tile);
            AccessTools.Method(typeof(Dialog_FormCaravan), "TrySend").Invoke(window, null);
        }

        [Then("everyone in {string} is in a caravan heading for the colony")]
        public Task HeadingHome(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Map home = state.Home(ctx);
                foreach (Pawn pawn in state.PawnList(ctx, names))
                {
                    Caravan caravan = pawn.GetCaravan();
                    ctx.Assert(caravan != null, pawn.LabelShort + " is not in a caravan");
                    ctx.Assert(caravan.pather.Moving && caravan.pather.Destination == home.Tile,
                        pawn.LabelShort + "'s caravan is not heading for the colony");
                }
            });
        }

        [Then("everyone in {string} is in a caravan")]
        public Task InCaravan(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                foreach (Pawn pawn in TestState.Of(ctx).PawnList(ctx, names))
                {
                    ctx.Assert(pawn.GetCaravan() != null, pawn.LabelShort + " is not in a caravan");
                }
            });
        }

        // --- giving up animals ------------------------------------------------------------------------

        [When("I choose to give up the animals on the far site")]
        public Task GiveUp(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Command_Action command = GiveUpCommand(ctx);
                ctx.Assert(command != null, "the far site has no button to give up the animals");
                command.action();
            });
        }

        [Then("the far site offers no way to give up the animals")]
        public Task NoGiveUp(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(GiveUpCommand(ctx) == null, "the animals can be given up"));
        }

        private static Command_Action GiveUpCommand(PickleContext ctx)
        {
            PortalDestination site = Find.WorldObjects.AllWorldObjects.OfType<PortalDestination>().FirstOrDefault();
            ctx.Require(site != null, "there is no far site");
            string label = "AW_GiveUpAnimals".Translate();
            return site.GetGizmos().OfType<Command_Action>().FirstOrDefault(c => c.defaultLabel == label);
        }
    }
}
