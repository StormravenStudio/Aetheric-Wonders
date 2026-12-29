using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Clean close-up pictures for the Workshop cover: a tidy stage, a clear midday, a camera
    /// closer than the player can zoom and no interface. What is changed outside the map is put back
    /// after each scenario; the map itself is loaded anew by the next one.</summary>
    [PickleSteps]
    public class CoverSteps
    {
        private const string FloorTerrain = "TileSlate";

        private static float? shippedMinSize;

        [AfterScenario]
        public void Restore(PickleContext ctx)
        {
            // Posted, not awaited: hooks may run off the main thread.
            _ = OnMain(() =>
            {
                if (Current.ProgramState != ProgramState.Playing)
                {
                    shippedMinSize = null;
                    return;
                }
                Find.UIRoot.screenshotMode.Active = false;
                if (shippedMinSize.HasValue)
                {
                    Find.CameraDriver.config.sizeRange.min = shippedMinSize.Value;
                    shippedMinSize = null;
                }
            });
        }

        [Given("it is a clear midday at home")]
        public Task MiddayAtHome(PickleContext ctx)
        {
            return OnMain(() => { ClearAt(TestState.Of(ctx).Home(ctx), 12f); });
        }

        [Given("it is a clear midnight at home")]
        public Task MidnightAtHome(PickleContext ctx)
        {
            return OnMain(() => { ClearAt(TestState.Of(ctx).Home(ctx), 0f); });
        }

        [When("it is a clear midday on the far side")]
        public Task MiddayFar(PickleContext ctx) => ClearFar(ctx, 12f);

        [When("it is a clear midnight on the far side")]
        public Task MidnightFar(PickleContext ctx) => ClearFar(ctx, 0f);

        private static Task ClearFar(PickleContext ctx, float hour)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                int passed = ClearAt(state.Far(ctx), hour);
                // The far side is at another longitude; the portal must not lose the hours skipped.
                state.Trip(ctx).closesTick += passed;
            });
        }

        /// <summary>Moves the clock on to that hour on that map, under a clear sky. Returns the
        /// ticks skipped.</summary>
        private static int ClearAt(Map map, float hour)
        {
            int skipped = Mathf.RoundToInt(Mathf.Repeat(hour - GenLocalDate.HourFloat(map), 24f) * GenDate.TicksPerHour);
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + skipped);
            foreach (Map each in Find.Maps)
            {
                each.weatherManager.curWeather = WeatherDefOf.Clear;
                each.weatherManager.lastWeather = WeatherDefOf.Clear;
                each.weatherManager.curWeatherAge = 100000;
            }
            return skipped;
        }

        /// <summary>A stone tile floor from corner to corner with a granite wall along the given row.
        /// Altars and pawns already there stay.</summary>
        [Given(@"a tiled stage from \({int}, {int}\) to \({int}, {int}\) with a stone wall along row {int}")]
        public Task Stage(PickleContext ctx, int minX, int minZ, int maxX, int maxZ, int wallZ)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                TerrainDef floor = DefDatabase<TerrainDef>.GetNamed(FloorTerrain);
                foreach (IntVec3 cell in CellRect.FromLimits(minX, minZ, maxX, maxZ).ClipInsideMap(map))
                {
                    foreach (Thing thing in cell.GetThingList(map).ToList())
                    {
                        if (!(thing is Pawn) && !(thing is Building_PortalEnd) && !thing.Destroyed && thing.def.destroyable)
                        {
                            thing.Destroy();
                        }
                    }
                    map.roofGrid.SetRoof(cell, null);
                    map.fogGrid.Unfog(cell);
                    map.snowGrid.SetDepth(cell, 0f);
                    map.terrainGrid.SetTerrain(cell, floor);
                    if (cell.z == wallZ)
                    {
                        Place(map, ThingDefOf.Wall, ColonySteps.AltarStuff, cell);
                    }
                }
            });
        }

        [Given(@"a burning torch stands at \({int}, {int}\)")]
        public Task Torch(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Thing torch = Place(TestState.Of(ctx).Home(ctx), DefDatabase<ThingDef>.GetNamed("TorchLamp"),
                    ThingDefOf.WoodLog, new IntVec3(x, 0, z));
                CompRefuelable fuel = torch.TryGetComp<CompRefuelable>();
                fuel?.Refuel(fuel.Props.fuelCapacity);
            });
        }

        [Given(@"a pot of roses stands at \({int}, {int}\)")]
        public Task Roses(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                IntVec3 cell = new IntVec3(x, 0, z);
                Place(map, DefDatabase<ThingDef>.GetNamed("PlantPot"), ColonySteps.AltarStuff, cell);
                Plant rose = (Plant)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Plant_Rose"));
                rose.Growth = 1f;
                GenSpawn.Spawn(rose, cell, map);
            });
        }

        private static Thing Place(Map map, ThingDef def, ThingDef stuff, IntVec3 cell)
        {
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff : null);
            thing.SetFaction(Faction.OfPlayer);
            return GenSpawn.Spawn(thing, cell, map);
        }

        /// <summary>Turns a pawn where it stands. No ticks may run afterwards, or it walks off.</summary>
        [When("{string} turns to the {word}")]
        public Task Turn(PickleContext ctx, string name, string direction)
        {
            return OnMain(() =>
            {
                Rot4 facing = default;
                switch (direction)
                {
                    case "north": facing = Rot4.North; break;
                    case "east": facing = Rot4.East; break;
                    case "south": facing = Rot4.South; break;
                    case "west": facing = Rot4.West; break;
                    default: ctx.Require(false, "unknown direction: " + direction); break;
                }
                TestState.Of(ctx).Pawn(ctx, name).Rotation = facing;
            });
        }

        /// <summary>One colonist on each side of the portal back, both turned towards the viewer's
        /// side of it.</summary>
        [When("{string} and {string} stand beside the portal back")]
        public Task Beside(PickleContext ctx, string left, string right)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Building_PortalBack portalBack = state.PortalBack(ctx);
                CellRect rect = portalBack.OccupiedRect();
                Stand(state, portalBack.Map, left, new IntVec3(rect.minX - 1, 0, rect.minZ), Rot4.East);
                Stand(state, portalBack.Map, right, new IntVec3(rect.maxX + 1, 0, rect.minZ), Rot4.South);
            });
        }

        private static void Stand(TestState state, Map map, string name, IntVec3 cell, Rot4 facing)
        {
            Pawn pawn = TestPawns.Person(PawnKindDefOf.Colonist, Faction.OfPlayer);
            pawn.Name = new NameTriple(name, name, "Test");
            TestPawns.FillNeeds(pawn);
            GenSpawn.Spawn(pawn, cell, map);
            pawn.Rotation = facing;
            state.Pawns[name] = pawn.thingIDNumber;
        }

        /// <summary>The camera size is the number of cells from the middle of the screen to its top.
        /// </summary>
        [When(@"I frame the home side on \({float}, {float}\) at camera size {float}")]
        public async Task FrameHome(PickleContext ctx, float x, float z, float size)
        {
            await OnMain(() => Frame(TestState.Of(ctx).Home(ctx), new Vector3(x, 0f, z), size));
            await CheckFrame(ctx, size);
        }

        [When("I frame the portal back at camera size {float}")]
        public async Task FramePortalBack(PickleContext ctx, float size)
        {
            await OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                Frame(portalBack.Map, portalBack.OccupiedRect().CenterVector3, size);
            });
            await CheckFrame(ctx, size);
        }

        /// <summary>Also hides the interface: names, alerts, letters, messages and buttons.</summary>
        private static void Frame(Map map, Vector3 centre, float size)
        {
            CloseBaseModWindows();
            MasterBuild.CloseDialogs();
            Current.Game.CurrentMap = map;
            Find.Selector.ClearSelection();
            Find.UIRoot.screenshotMode.Active = true;
            CameraDriver camera = Find.CameraDriver;
            if (size < camera.config.sizeRange.min)
            {
                if (!shippedMinSize.HasValue)
                {
                    shippedMinSize = camera.config.sizeRange.min;
                }
                camera.config.sizeRange.min = size;
            }
            camera.SetRootPosAndSize(centre, size);
        }

        /// <summary>Lets the picture be drawn, and fails if the camera did not come that close.</summary>
        private static async Task CheckFrame(PickleContext ctx, float size)
        {
            await ctx.WaitFrames(30);
            await OnMain(() => ctx.Assert(Mathf.Abs(Find.Camera.orthographicSize - size) < 0.05f,
                $"the camera size is {Find.Camera.orthographicSize}, not {size}"));
        }
    }
}
