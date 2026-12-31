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
    /// <summary>Ghosts going through walls and doors (C9): building the stage, and what was
    /// recorded of the ghosts over the ticks.</summary>
    public partial class GhostSteps
    {
        // --- building --------------------------------------------------------------------------------

        private static CellRect Corners(int x1, int z1, int x2, int z2) => CellRect.FromLimits(x1, z1, x2, z2);

        /// <summary>A finished building, remembered by Def and cell, so that it can be found again
        /// after a load.</summary>
        private static void Put(PickleContext ctx, Map map, ThingDef def, IntVec3 cell, Rot4 rotation)
        {
            Thing thing = Make(def);
            if (def.CanHaveFaction)
            {
                thing.SetFaction(Faction.OfPlayer);
            }
            GenSpawn.Spawn(thing, cell, map, rotation, WipeMode.Vanish);
            Of(ctx).Built[cell] = def;
        }

        [Given(@"a solid block of {string} stands from \({int}, {int}\) to \({int}, {int}\)")]
        public Task Block(PickleContext ctx, string defName, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                ThingDef def = Named(ctx, defName);
                foreach (IntVec3 cell in Corners(x1, z1, x2, z2))
                {
                    Put(ctx, home, def, cell, Rot4.North);
                }
            });
        }

        [Given(@"a closed room of {string} stands from \({int}, {int}\) to \({int}, {int}\)")]
        public Task Room(PickleContext ctx, string defName, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                ThingDef def = Named(ctx, defName);
                foreach (IntVec3 cell in Corners(x1, z1, x2, z2).EdgeCells)
                {
                    Put(ctx, home, def, cell, Rot4.North);
                }
            });
        }

        [Given(@"a {string} is set in the wall at \({int}, {int}\)")]
        public Task DoorInWall(PickleContext ctx, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                IntVec3 cell = new IntVec3(x, 0, z);
                Building wall = cell.GetEdifice(home);
                ctx.Require(wall != null, "there is no wall at " + cell);
                wall.Destroy();
                // A door in a wall that runs north to south is passed east to west.
                bool upright = (cell + IntVec3.North).GetEdifice(home) != null
                    && (cell + IntVec3.South).GetEdifice(home) != null;
                Put(ctx, home, Named(ctx, defName), cell, upright ? Rot4.East : Rot4.North);
                ctx.Require(cell.GetDoor(home) != null, defName + " is not a door");
            });
        }

        [When(@"what was built from \({int}, {int}\) to \({int}, {int}\) is taken down")]
        public Task TakeDown(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                CellRect rect = Corners(x1, z1, x2, z2);
                List<Thing> built = rect.Cells
                    .SelectMany(c => c.GetThingList(home))
                    .Where(t => t.def.category == ThingCategory.Building && t.def.destroyable)
                    .Distinct().ToList();
                ctx.Require(built.Count > 0, "nothing is built there");
                foreach (Thing thing in built)
                {
                    thing.Destroy();
                }
                foreach (IntVec3 cell in rect.Cells)
                {
                    Of(ctx).Built.Remove(cell);
                }
            });
        }

        [Then("nothing built for the test has been damaged or destroyed")]
        public Task Intact(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Built.Count > 0, "nothing was built");
                Map home = TestState.Of(ctx).Home(ctx);
                var wrong = new List<string>();
                foreach (KeyValuePair<IntVec3, ThingDef> built in Of(ctx).Built)
                {
                    Thing thing = built.Key.GetThingList(home).FirstOrDefault(t => t.def == built.Value);
                    if (thing == null)
                    {
                        wrong.Add($"the {built.Value.defName} at {built.Key} is gone");
                    }
                    else if (thing.def.useHitPoints && thing.HitPoints < thing.MaxHitPoints)
                    {
                        wrong.Add($"the {built.Value.defName} at {built.Key} is damaged");
                    }
                }
                ctx.Assert(wrong.Count == 0, $"{wrong.Count}: {string.Join("; ", wrong.Take(5))}");
            });
        }

        [Given(@"the cells from \({int}, {int}\) to \({int}, {int}\) are undiscovered")]
        public Task Fog(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                CellRect rect = Corners(x1, z1, x2, z2);
                home.fogGrid.Refog(rect);
                ctx.Require(rect.Cells.All(c => c.Fogged(home)), "the cells are still discovered");
            });
        }

        // --- doors -----------------------------------------------------------------------------------

        private static Building_Door DoorAt(PickleContext ctx, int x, int z)
        {
            Building_Door door = new IntVec3(x, 0, z).GetDoor(TestState.Of(ctx).Home(ctx));
            ctx.Assert(door != null, $"there is no door at ({x}, {z})");
            return door;
        }

        [Given(@"the door at \({int}, {int}\) is standing open")]
        public Task HeldOpen(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Building_Door door = DoorAt(ctx, x, z);
                FieldInfo holdOpen = AccessTools.Field(typeof(Building_Door), "holdOpenInt");
                MethodInfo open = AccessTools.Method(typeof(Building_Door), "DoorOpen");
                ctx.Require(holdOpen != null && open != null, "the game's door has changed");
                holdOpen.SetValue(door, true);
                open.Invoke(door, new object[] { 110 });
                ctx.Require(door.Open, "the door did not open");
            });
        }

        [Given(@"the door at \({int}, {int}\) is forbidden")]
        public Task Forbid(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Building_Door door = DoorAt(ctx, x, z);
                door.SetForbidden(true, warnOnFail: false);
                ctx.Require(door.IsForbidden(Faction.OfPlayer), "the door can't be forbidden");
            });
        }

        [Then(@"the door at \({int}, {int}\) has been opened")]
        public Task Opened(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                DoorAt(ctx, x, z);
                ctx.Assert(GhostRecorder.OpenedDoors.Contains(new IntVec3(x, 0, z)), "it has not been opened");
            });
        }

        [Then("no door has been opened")]
        public Task NoneOpened(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(GhostRecorder.OpenedDoors.Count == 0,
                "opened: " + string.Join(", ", GhostRecorder.OpenedDoors)));
        }

        [Then(@"the door at \({int}, {int}\) is closed")]
        public Task Closed(PickleContext ctx, int x, int z)
        {
            return OnMain(() => ctx.Assert(!DoorAt(ctx, x, z).Open, "the door is open"));
        }

        // --- where the ghost is and has been ---------------------------------------------------------

        /// <summary>Walkable, discovered and not a door. The spec's rule, not the mod's own
        /// method.</summary>
        private static bool Free(IntVec3 cell, Map map) =>
            cell.InBounds(map) && cell.Walkable(map) && !cell.Fogged(map) && cell.GetDoor(map) == null;

        private static HashSet<IntVec3> CellsOf(PickleContext ctx, string name)
        {
            ctx.Require(GhostRecorder.Cells.TryGetValue(Ghost(ctx, name).thingIDNumber, out HashSet<IntVec3> cells),
                $"nothing was recorded of the ghost {name}");
            return cells;
        }

        [Then(@"the ghost {string} has been on the cell \({int}, {int}\)")]
        public Task HasBeenOn(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() => ctx.Assert(CellsOf(ctx, name).Contains(new IntVec3(x, 0, z)),
                $"the ghost {name} has not been there"));
        }

        [Then("every cell the ghost {string} has been on is in row {int}")]
        public Task OneRow(PickleContext ctx, string name, int row)
        {
            return OnMain(() =>
            {
                List<IntVec3> off = CellsOf(ctx, name).Where(c => c.z != row).ToList();
                ctx.Assert(off.Count == 0, "it has also been on " + string.Join(", ", off.Take(10)));
            });
        }

        [Then("the ghost {string} has never been inside something solid with its cloak broken")]
        public Task NeverInSolid(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                CellsOf(ctx, name);
                GhostRecorder.InSolid.TryGetValue(Ghost(ctx, name).thingIDNumber, out string found);
                ctx.Assert(found == null, found);
            });
        }

        [Then("the ghost {string} is inside something solid")]
        public Task InSolid(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                RequireInSolid(ctx, ghost, name);
                Of(ctx).SaidSolid.Add(ghost);
            });
        }

        private static void RequireInSolid(PickleContext ctx, Pawn_GhostThief ghost, string name)
        {
            Building_Door door = ghost.Position.GetDoor(ghost.Map);
            ctx.Assert(!ghost.Position.Walkable(ghost.Map) || (door != null && !door.Open),
                $"the ghost {name} is in the open at {ghost.Position}");
        }

        [Then(@"the ghost {string} stands inside the walls from \({int}, {int}\) to \({int}, {int}\)")]
        public Task InsideWalls(PickleContext ctx, string name, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                IntVec3 cell = Present(ctx, name).Position;
                ctx.Assert(Corners(x1, z1, x2, z2).ContractedBy(1).Contains(cell), $"the ghost {name} is at {cell}");
            });
        }

        [Then(@"the ghost {string} stands on a free cell within {int} cells of \({int}, {int}\)")]
        public Task FreeNear(PickleContext ctx, string name, int cells, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                ctx.Assert(Free(ghost.Position, ghost.Map)
                        && ghost.Position.DistanceTo(new IntVec3(x, 0, z)) <= cells,
                    $"the ghost {name} is at {ghost.Position}, free: {Free(ghost.Position, ghost.Map)}");
            });
        }

        [Then("the ghost {string} is gone or stands on a free cell")]
        public Task GoneOrFree(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Ghost(ctx, name);
                ctx.Assert(!ghost.Spawned || Free(ghost.Position, ghost.Map),
                    $"the ghost {name} is at {ghost.Position}");
            });
        }

        [When("I note where the ghost {string} is")]
        public Task NoteCell(PickleContext ctx, string name)
        {
            return OnMain(() => { Of(ctx).Noted = Present(ctx, name).Position; });
        }

        [Then("the ghost {string} is where it was noted")]
        public Task WhereNoted(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Noted.HasValue, "no cell was noted");
                IntVec3 cell = Present(ctx, name).Position;
                ctx.Assert(cell == Of(ctx).Noted.Value, $"it is at {cell}, noted {Of(ctx).Noted.Value}");
            });
        }
    }
}
