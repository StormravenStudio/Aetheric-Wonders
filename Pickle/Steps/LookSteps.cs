using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Setting up pictures.</summary>
    [PickleSteps]
    public class LookSteps
    {
        private const int GroundCells = 12;

        [When("I select the portal altar")]
        public Task SelectAltar(PickleContext ctx)
        {
            return OnMain(() => Select(TestState.Of(ctx).Altar(ctx)));
        }

        [When("I select the portal back")]
        public Task SelectPortalBack(PickleContext ctx)
        {
            return OnMain(() => Select(TestState.Of(ctx).PortalBack(ctx)));
        }

        private static void Select(Thing thing)
        {
            Current.Game.CurrentMap = thing.Map;
            Find.Selector.ClearSelection();
            Find.Selector.Select(thing, playSound: false);
        }

        [When("I move the camera to the portal back")]
        public async Task CameraToPortalBack(PickleContext ctx)
        {
            await OnMain(() => CameraJumper.TryJump(TestState.Of(ctx).PortalBack(ctx)));
            await ctx.WaitFrames(5);
        }

        [Given("the ground around the portal back is {word}")]
        public Task Ground(PickleContext ctx, string ground)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                Map map = portalBack.Map;
                TerrainDef terrain = ground switch
                {
                    "grass" => TerrainDefOf.Soil,
                    "snow" => TerrainDefOf.Soil,
                    "sand" => TerrainDefOf.Sand,
                    "stone" => DefDatabase<TerrainDef>.GetNamed("Granite_Rough"),
                    _ => null
                };
                ctx.Require(terrain != null, "unknown ground: " + ground);
                CellRect footprint = portalBack.OccupiedRect();
                foreach (IntVec3 cell in CellRect.CenteredOn(portalBack.Position, GroundCells).ClipInsideMap(map))
                {
                    foreach (Thing thing in cell.GetThingList(map).ToList())
                    {
                        if (thing != portalBack && !thing.Destroyed && thing.def.destroyable)
                        {
                            thing.Destroy();
                        }
                    }
                    map.roofGrid.SetRoof(cell, null);
                    map.fogGrid.Unfog(cell);
                    map.terrainGrid.SetTerrain(cell, terrain);
                    map.snowGrid.SetDepth(cell, ground == "snow" ? 1f : 0f);
                    if (ground == "grass" && !footprint.Contains(cell))
                    {
                        Plant grass = (Plant)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Plant_Grass"));
                        grass.Growth = 1f;
                        GenSpawn.Spawn(grass, cell, map);
                    }
                }
            });
        }
    }
}
