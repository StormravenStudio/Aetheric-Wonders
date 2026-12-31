using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Setting a scene: the colony, altars, pawns, what they carry, and the census.</summary>
    [PickleSteps]
    public class ColonySteps
    {
        [AfterScenario]
        public void ResetSeams(PickleContext ctx)
        {
            DestinationFinder.RejectEveryTile = false;
            EncounterScheduler.RunsByItself = true;
        }

        [AfterScenario]
        public void LetGo(PickleContext ctx)
        {
            // Posted, not awaited: hooks may run off the main thread. The next scenario's master
            // save step does it again, and waits, before anything is loaded.
            _ = OnMain(LetGoOfTheMap);
        }

        [Given("the test colony is ready", TimeoutSeconds = 60)]
        public Task ColonyReady(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                CloseBaseModWindows();
                MasterBuild.QuietTheGame();
                TestPawns.SetAether(true);
                AethericWondersMod.Settings.ResetToDefaults();
                DestinationFinder.RejectEveryTile = false;
                // Encounters come only when a step brings them.
                EncounterScheduler.RunsByItself = false;
                SurpriseSteps.Quiet();
                TestState.Of(ctx).HomeMapId = map.uniqueID;
            });
        }

        [Given(@"a fully charged portal altar stands at \({int}, {int}\)")]
        public Task ChargedAltar(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = PlaceAltar(ctx, TestState.Of(ctx).Home(ctx), new IntVec3(x, 0, z));
                altar.Charge = altar.FullCharge;
            });
        }

        [Given(@"an opened portal altar stands at \({int}, {int}\)")]
        public Task OpenedAltar(PickleContext ctx, int x, int z)
        {
            return OnMain(() => { PlaceAltar(ctx, TestState.Of(ctx).Home(ctx), new IntVec3(x, 0, z)); });
        }

        [Given("a second colony has a fully charged portal altar", TimeoutSeconds = 300)]
        public async Task SecondColony(PickleContext ctx)
        {
            await OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                ctx.Require(TileFinder.TryFindNewSiteTile(out PlanetTile tile), "no tile for a second colony");
                MapParent settlement = (MapParent)WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.Settlement);
                settlement.Tile = tile;
                settlement.SetFaction(Faction.OfPlayer);
                Find.WorldObjects.Add(settlement);
                Map map = GetOrGenerateMapUtility.GetOrGenerateMap(tile, home.Size, null);
                Building_PortalAltar altar = PlaceAltar(ctx, map, map.Center);
                altar.Charge = altar.FullCharge;
                Current.Game.CurrentMap = home;
            });
            await FinishLongEvents(ctx);
        }

        internal static ThingDef AltarDef => DefDatabase<ThingDef>.GetNamed("AW_PortalAltar");

        /// <summary>The stone the test altars are built from.</summary>
        internal static ThingDef AltarStuff => DefDatabase<ThingDef>.GetNamed("BlocksGranite");

        /// <summary>Removes what stands where an altar is to go.</summary>
        internal static void ClearForAltar(Map map, IntVec3 cell)
        {
            CellRect rect = GenAdj.OccupiedRect(cell, Rot4.North, AltarDef.size);
            foreach (IntVec3 c in rect.ExpandedBy(2))
            {
                foreach (Thing thing in c.GetThingList(map).ToList())
                {
                    if (!(thing is Pawn) && !thing.Destroyed && thing.def.destroyable)
                    {
                        thing.Destroy();
                    }
                }
            }
        }

        /// <summary>Finished, with no charge; opened unless asked otherwise. Replaces an altar
        /// already there.</summary>
        internal static Building_PortalAltar PlaceAltar(PickleContext ctx, Map map, IntVec3 cell, bool opened = true)
        {
            ClearForAltar(map, cell);
            Building_PortalAltar altar = (Building_PortalAltar)ThingMaker.MakeThing(AltarDef, AltarStuff);
            altar.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(altar, cell, map, Rot4.North);
            altar.Opened = opened;
            return altar;
        }

        [Given(@"a {word} named {string} stands at \({int}, {int}\)")]
        public Task PawnStands(PickleContext ctx, string kind, string name, int x, int z)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Pawn pawn = Make(ctx, kind);
                // Messages and confirmations name pawns, and the scenarios check for these names.
                pawn.Name = pawn.RaceProps.Humanlike ? new NameTriple(name, name, "Test") : (Name)new NameSingle(name);
                GenSpawn.Spawn(pawn, new IntVec3(x, 0, z), state.Home(ctx));
                if (kind == "slave")
                {
                    pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Slave);
                    ctx.Require(pawn.IsSlaveOfColony, "the slave did not become a slave of the colony");
                }
                else if (kind == "prisoner" || kind == "guest")
                {
                    pawn.guest.SetGuestStatus(Faction.OfPlayer, kind == "prisoner" ? GuestStatus.Prisoner : GuestStatus.Guest);
                }
                state.Pawns[name] = pawn.thingIDNumber;
                state.Injuries[pawn.thingIDNumber] = InjuryCount(pawn);
            });
        }

        private static Pawn Make(PickleContext ctx, string kind)
        {
            Pawn pawn;
            switch (kind)
            {
                case "colonist":
                case "slave":
                    pawn = TestPawns.Person(PawnKindDefOf.Colonist, Faction.OfPlayer);
                    break;
                case "prisoner":
                case "guest":
                    Faction other = Find.FactionManager.AllFactionsVisible.FirstOrDefault(f => !f.IsPlayer
                        && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer));
                    ctx.Require(other != null, "no friendly faction for a " + kind);
                    pawn = TestPawns.Person(PawnKindDefOf.Villager, other);
                    break;
                case "baby":
                    pawn = TestPawns.Person(PawnKindDefOf.Colonist, Faction.OfPlayer, DevelopmentalStage.Baby, 0.5f);
                    break;
                case "child":
                    pawn = TestPawns.Person(PawnKindDefOf.Colonist, Faction.OfPlayer, DevelopmentalStage.Child, 9f);
                    break;
                case "colony-animal":
                    pawn = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"), Faction.OfPlayer);
                    break;
                case "wild-animal":
                    pawn = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Hare"), null);
                    break;
                case "golem":
                    pawn = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("TM_StoneGolemK"), Faction.OfPlayer);
                    break;
                case "mechanoid":
                    pawn = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Mech_Lifter"), Faction.OfPlayer);
                    break;
                default:
                    ctx.Require(false, "unknown kind of pawn: " + kind);
                    return null;
            }
            TestPawns.FillNeeds(pawn);
            return pawn;
        }

        private static int InjuryCount(Pawn pawn)
        {
            return pawn.health.hediffSet.hediffs.Count(h => h is Hediff_Injury || h is Hediff_MissingPart);
        }

        [Given("everyone in {string} is outfitted for the trip")]
        public Task Outfit(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                foreach (Pawn pawn in state.PawnList(ctx, names))
                {
                    pawn.inventory.innerContainer.ClearAndDestroyContents();
                    if (pawn.RaceProps.Humanlike)
                    {
                        ctx.Require(pawn.apparel.WornApparelCount > 0, "a test person has no clothes");
                        pawn.equipment.DestroyAllEquipment();
                        pawn.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(
                            DefDatabase<ThingDef>.GetNamed("MeleeWeapon_Knife"), ThingDefOf.Steel));
                        Pack(pawn, ThingDefOf.Silver, 30);
                        Pack(pawn, ThingDefOf.Cloth, 20);
                    }
                    else
                    {
                        Pack(pawn, ThingDefOf.Steel, 30);
                    }
                    Dictionary<ThingDef, int> carried = Carried(pawn);
                    state.Outfits[pawn.thingIDNumber] = carried;
                    state.PlacedDefs.UnionWith(carried.Keys);
                }
            });
        }

        private static void Pack(Pawn pawn, ThingDef def, int count)
        {
            Thing thing = ThingMaker.MakeThing(def);
            thing.stackCount = count;
            pawn.inventory.innerContainer.TryAdd(thing);
        }

        /// <summary>Everything a pawn wears, holds and carries, by kind.</summary>
        internal static Dictionary<ThingDef, int> Carried(Pawn pawn)
        {
            IEnumerable<Thing> things = Enumerable.Empty<Thing>();
            if (pawn.apparel != null)
            {
                things = things.Concat(pawn.apparel.WornApparel);
            }
            if (pawn.equipment != null)
            {
                things = things.Concat(pawn.equipment.AllEquipmentListForReading);
            }
            if (pawn.inventory != null)
            {
                things = things.Concat(pawn.inventory.innerContainer);
            }
            if (pawn.carryTracker?.CarriedThing is Thing held && !(held is Pawn))
            {
                things = things.Concat(new[] { held });
            }
            return things.GroupBy(t => t.def).ToDictionary(g => g.Key, g => g.Sum(t => t.stackCount));
        }

        [Then("everyone in {string} still carries what they set out with")]
        public Task StillCarries(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                foreach (string name in TestState.Names(names))
                {
                    Pawn pawn = state.Pawn(ctx, name);
                    ctx.Require(state.Outfits.TryGetValue(pawn.thingIDNumber, out var outfit), name + " was not outfitted");
                    Dictionary<ThingDef, int> now = Carried(pawn);
                    List<string> missing = outfit.Where(p => !now.TryGetValue(p.Key, out int n) || n < p.Value)
                        .Select(p => $"{p.Value} {p.Key.defName}").ToList();
                    ctx.Assert(missing.Count == 0, $"{name} no longer carries: {string.Join(", ", missing)}");
                }
            });
        }

        [Then("everyone in {string} is alive and unhurt")]
        public Task Unhurt(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                foreach (string name in TestState.Names(names))
                {
                    Pawn pawn = state.Pawn(ctx, name);
                    ctx.Assert(!pawn.Dead, name + " is dead");
                    ctx.Assert(InjuryCount(pawn) <= state.Injuries[pawn.thingIDNumber], name + " was hurt");
                }
            });
        }

        [When("{string} is knocked down")]
        public Task KnockDown(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                pawn.health.AddHediff(HediffDefOf.Anesthetic);
                ctx.Require(pawn.Downed, name + " is still standing");
            });
        }

        [When("{string} picks up {int} {string} on the far side")]
        public Task PicksUp(PickleContext ctx, string name, int count, string defName)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Pawn pawn = state.Pawn(ctx, name);
                ctx.Require(pawn.MapHeld == state.Far(ctx), name + " is not on the far side");
                ThingDef def = DefDatabase<ThingDef>.GetNamed(defName);
                Pack(pawn, def, count);
                state.PlacedDefs.Add(def);
            });
        }

        [Given("I take a census of the colony")]
        public Task TakeCensus(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                state.CensusPawns = state.Pawns.Values.ToList();
                HashSet<ThingDef> defs = new HashSet<ThingDef>(state.PlacedDefs);
                foreach (string name in state.Pawns.Keys.ToList())
                {
                    defs.UnionWith(Carried(state.Pawn(ctx, name)).Keys);
                }
                state.CensusItems = Count(state, defs);
            });
        }

        [Then("the census shows nothing lost and nothing duplicated")]
        public Task CheckCensus(PickleContext ctx)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                ctx.Require(state.CensusPawns != null, "no census was taken");
                var problems = new List<string>();
                foreach (var pair in state.Pawns.Where(p => state.CensusPawns.Contains(p.Value)))
                {
                    List<Pawn> found = TestState.FindAll(pair.Value);
                    if (found.Count != 1 || found[0].Dead || found[0].Destroyed)
                    {
                        problems.Add($"{pair.Key}: found {found.Count} time(s){(found.Any(p => p.Dead) ? ", dead" : "")}");
                    }
                }
                Dictionary<ThingDef, int> now = Count(state, state.CensusItems.Keys);
                problems.AddRange(state.CensusItems.Where(p => now[p.Key] != p.Value)
                    .Select(p => $"{p.Key.defName}: {p.Value} before, {now[p.Key]} now"));
                ctx.Assert(problems.Count == 0, "lost or duplicated: " + string.Join("; ", problems));
            });
        }

        /// <summary>How many of each kind there are, on every map (held and carried too) and in
        /// caravans, leaving out what the far side already had.</summary>
        internal static Dictionary<ThingDef, int> Count(TestState state, IEnumerable<ThingDef> defs)
        {
            return Stacks(state, defs).ToDictionary(p => p.Key, p => p.Value.Sum(t => t.stackCount));
        }

        /// <summary>The stacks that <see cref="Count"/> counts.</summary>
        internal static Dictionary<ThingDef, List<Thing>> Stacks(TestState state, IEnumerable<ThingDef> defs)
        {
            var inCaravans = new List<Thing>();
            foreach (Caravan caravan in Find.WorldObjects.Caravans)
            {
                var held = new List<Thing>();
                ThingOwnerUtility.GetAllThingsRecursively(caravan, held);
                inCaravans.AddRange(held);
            }
            var stacks = new Dictionary<ThingDef, List<Thing>>();
            foreach (ThingDef def in defs)
            {
                var things = new List<Thing>(inCaravans.Where(t => t.def == def));
                foreach (Map map in Find.Maps)
                {
                    var here = new List<Thing>();
                    ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForDef(def), here);
                    things.AddRange(here);
                }
                stacks[def] = things.Distinct().Where(t => !state.FarItems.Contains(t.thingIDNumber)).ToList();
            }
            return stacks;
        }
    }
}
