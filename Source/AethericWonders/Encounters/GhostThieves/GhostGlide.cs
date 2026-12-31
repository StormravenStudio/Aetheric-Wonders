using System;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>How a cloaked ghost moves: in a straight line, cell by cell, through anything
    /// solid. The game's pathfinder can't go through walls, so the pather stays stopped and the
    /// ghost's position is set (specs/001-aether-portal/research.md, R13).</summary>
    public static class GhostGlide
    {
        /// <summary>Something a ghost must never wait or be saved in: a cell nobody can stand in,
        /// or a closed door.</summary>
        public static bool IsSolid(IntVec3 cell, Map map) =>
            !cell.Walkable(map) || (cell.GetDoor(map) is Building_Door door && !door.Open);

        /// <summary>A cell to come out on: walkable, discovered and not a door.</summary>
        public static bool IsFree(IntVec3 cell, Map map) =>
            cell.InBounds(map) && cell.Walkable(map) && !cell.Fogged(map) && cell.GetDoor(map) == null;

        /// <summary>The free cell nearest this one, or Invalid if there is none anywhere
        /// near.</summary>
        public static IntVec3 NearestFree(IntVec3 from, Map map)
        {
            for (int i = 0; i < GenRadial.RadialPattern.Length; i++)
            {
                IntVec3 cell = from + GenRadial.RadialPattern[i];
                if (IsFree(cell, map))
                {
                    return cell;
                }
            }
            return IntVec3.Invalid;
        }

        /// <summary>Glides to a stack: onto its cell, or beside it if that cell is solid.</summary>
        public static Toil ToThing(TargetIndex index)
        {
            return Glide(
                pawn => pawn.CurJob.GetTarget(index).Thing.Position,
                (pawn, goal) => pawn.Position == goal
                    || (IsSolid(goal, pawn.Map) && pawn.Position.AdjacentTo8Way(goal)));
        }

        /// <summary>Glides towards a building, as far as the first cell that touches it.</summary>
        public static Toil ToTouch(TargetIndex index)
        {
            return Glide(
                pawn => pawn.CurJob.GetTarget(index).Thing.Position,
                (pawn, goal) => pawn.CurJob.GetTarget(index).Thing.OccupiedRect().ExpandedBy(1)
                    .Contains(pawn.Position));
        }

        /// <summary>Out of whatever solid thing the ghost is in, to the nearest free cell. Over at
        /// once for a ghost that is in nothing, or that walks.</summary>
        public static Toil Out()
        {
            return Glide(
                pawn => IsFree(pawn.Position, pawn.Map) ? pawn.Position : NearestFree(pawn.Position, pawn.Map),
                (pawn, goal) => !goal.IsValid || pawn.Position == goal);
        }

        /// <summary>The toil. Nothing of it is saved: after loading, the line starts again from
        /// where the ghost is.</summary>
        private static Toil Glide(Func<Pawn, IntVec3> goal, Func<Pawn, IntVec3, bool> arrived)
        {
            var line = new Line();
            float progress = 0f;
            // What the step being taken costs, 0 until worked out, and the load it was worked
            // out for.
            float cost = 0f;
            Thing load = null;
            Toil toil = ToilMaker.MakeToil("GhostGlide");
            toil.handlingFacing = true;
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.tickAction = () =>
            {
                var ghost = (Pawn_GhostThief)toil.actor;
                // A save from before ghosts glided loads with a way still being walked.
                if (ghost.pather.Moving)
                {
                    ghost.pather.StopDead();
                }
                // The cloak has just broken: the job ends in the ghost's next tick.
                if (!ghost.Cloaked)
                {
                    if (!ghost.JustUncloaked)
                    {
                        ghost.jobs.curDriver.ReadyForNextToil();
                    }
                    return;
                }
                // Stunned, it neither moves nor gets anything done.
                if (ghost.stances.FullBodyBusy)
                {
                    return;
                }
                IntVec3 to = goal(ghost);
                if (arrived(ghost, to))
                {
                    ghost.jobs.curDriver.ReadyForNextToil();
                    return;
                }
                // Also when something else has moved the ghost off its line.
                if (to != line.to || ghost.Position != line.At(line.step))
                {
                    line.from = ghost.Position;
                    line.to = to;
                    line.step = 0;
                    cost = 0f;
                }
                IntVec3 next = line.At(line.step + 1);
                if (cost <= 0f || ghost.Loot != load)
                {
                    load = ghost.Loot;
                    cost = next.x != ghost.Position.x && next.z != ghost.Position.z
                        ? ghost.TicksPerMoveDiagonal
                        : ghost.TicksPerMoveCardinal;
                }
                if (++progress < cost)
                {
                    return;
                }
                progress -= cost;
                cost = 0f;
                ghost.rotationTracker.FaceCell(next);
                bool into = IsBreaker(ghost, next);
                if (into || BreaksAtCorner(ghost, next))
                {
                    // Out on the far side first, so that it never stands in the wall uncloaked.
                    // Past a corner, the next cell is the far side already.
                    ghost.Position = Beyond(ghost, line, line.step + (into ? 2 : 1));
                    ghost.pather.StopDead();
                    ghost.BreakCloak();
                    return;
                }
                line.step++;
                ghost.Position = next;
                // The pather would otherwise still hold an old next cell, and go back to it.
                ghost.pather.StopDead();
            };
            return toil;
        }

        private static bool IsBreaker(Pawn_GhostThief ghost, IntVec3 cell)
        {
            Building building = cell.GetEdifice(ghost.Map);
            return building != null && (ghost.Comp.Props.cloakBreakers?.Contains(building.def.defName) ?? false);
        }

        /// <summary>A diagonal step between two solid cells goes through them, so a breaker among
        /// them counts.</summary>
        private static bool BreaksAtCorner(Pawn_GhostThief ghost, IntVec3 next)
        {
            IntVec3 from = ghost.Position;
            if (next.x == from.x || next.z == from.z)
            {
                return false;
            }
            var side = new IntVec3(next.x, 0, from.z);
            var other = new IntVec3(from.x, 0, next.z);
            return IsSolid(side, ghost.Map) && IsSolid(other, ghost.Map)
                && (IsBreaker(ghost, side) || IsBreaker(ghost, other));
        }

        /// <summary>The first free cell on the line from this step on. Without one up to the goal,
        /// the free cell nearest the goal, or else nearest the ghost.</summary>
        private static IntVec3 Beyond(Pawn_GhostThief ghost, Line line, int first)
        {
            for (int i = first; i <= line.Length; i++)
            {
                IntVec3 cell = line.At(i);
                if (IsFree(cell, ghost.Map))
                {
                    return cell;
                }
            }
            IntVec3 near = NearestFree(line.to, ghost.Map);
            if (!near.IsValid)
            {
                near = NearestFree(ghost.Position, ghost.Map);
            }
            return near.IsValid ? near : ghost.Position;
        }

        /// <summary>The cells of a straight line, one step apart, diagonal steps allowed.</summary>
        private class Line
        {
            public IntVec3 from;
            public IntVec3 to = IntVec3.Invalid;
            public int step;

            public int Length => Math.Max(Math.Abs(to.x - from.x), Math.Abs(to.z - from.z));

            public IntVec3 At(int i)
            {
                int length = Length;
                if (length == 0)
                {
                    return from;
                }
                float part = (float)i / length;
                return new IntVec3(from.x + Mathf.RoundToInt((to.x - from.x) * part), 0,
                    from.z + Mathf.RoundToInt((to.z - from.z) * part));
            }
        }
    }
}
