using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>All a ghost ever decides: take a stack, carry it to the altar, or wait. It has no
    /// way to attack and is never given one.</summary>
    public class JobGiver_GhostThief : ThinkNode_JobGiver
    {
        private const int WaitTicks = 120;

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!(pawn is Pawn_GhostThief ghost))
            {
                return null;
            }
            CompGhostThief comp = ghost.Comp;
            if (ghost.Loot != null)
            {
                return LeaveOrWait(ghost);
            }
            if (!TheftRules.StillThere(comp.target, ghost.Map) || !TheftRules.CanGetTo(ghost, comp.target))
            {
                comp.target = TheftRules.ChooseTarget(ghost);
            }
            if (comp.target != null)
            {
                comp.nothingSince = -1;
                return JobMaker.MakeJob(AethericWondersDefOf.AW_GhostSteal, comp.target);
            }
            // Things out of reach are waited for. With nothing at all, it goes home in the end.
            if (TheftRules.AnyOn(ghost.Map))
            {
                comp.nothingSince = -1;
                return Wait();
            }
            int now = Find.TickManager.TicksGame;
            if (comp.nothingSince < 0)
            {
                comp.nothingSince = now;
            }
            return now - comp.nothingSince >= comp.Props.emptyHandedTicks ? LeaveOrWait(ghost) : Wait();
        }

        private static Job LeaveOrWait(Pawn_GhostThief ghost)
        {
            Building_PortalAltar altar = ghost.Comp.altar;
            if (altar != null && altar.Spawned && altar.Map == ghost.Map && altar.OtherEnd != null
                && (ghost.Cloaked || ghost.CanReach(altar, PathEndMode.Touch, Danger.Deadly)))
            {
                return JobMaker.MakeJob(AethericWondersDefOf.AW_GhostLeave, altar);
            }
            return Wait();
        }

        private static Job Wait()
        {
            Job job = JobMaker.MakeJob(AethericWondersDefOf.AW_GhostWait);
            job.expiryInterval = WaitTicks;
            return job;
        }
    }

    /// <summary>Goes to the stack and takes as much of it as a ghost takes.</summary>
    public class JobDriver_GhostSteal : JobDriver
    {
        // No reservation: several ghosts may share a stack (TheftRules.ChooseTarget).
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            // Settled when the job starts or loads: a cloak breaks once, and that ends the job.
            yield return ((Pawn_GhostThief)pawn).Cloaked
                ? GhostGlide.ToThing(TargetIndex.A)
                : Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
            Toil take = ToilMaker.MakeToil("GhostTake");
            take.initAction = () =>
            {
                Thing thing = job.targetA.Thing;
                var ghost = (Pawn_GhostThief)pawn;
                ghost.TakeLoot(thing, TheftRules.CountToTake(thing, ghost.Comp.LootValue));
            };
            take.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return take;
        }
    }

    /// <summary>Goes to the altar and through the portal.</summary>
    public class JobDriver_GhostLeave : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => ((Building_PortalAltar)job.targetA.Thing).OtherEnd == null);
            yield return ((Pawn_GhostThief)pawn).Cloaked
                ? GhostGlide.ToTouch(TargetIndex.A)
                : Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil leave = ToilMaker.MakeToil("GhostLeave");
            leave.initAction = () => ((Pawn_GhostThief)pawn).LeaveThroughPortal();
            leave.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return leave;
        }
    }

    /// <summary>Stands still until it looks again. Not the game's wait job, which strikes at
    /// whoever stands beside; the game still uses that one for a moment between jobs, so the
    /// ghost's kind cannot attack in melee either.</summary>
    public class JobDriver_GhostWait : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            // A cloaked ghost never waits inside something solid or in a door.
            yield return GhostGlide.Out();
            Toil wait = ToilMaker.MakeToil("GhostWait");
            wait.initAction = () => pawn.pather.StopDead();
            wait.defaultCompleteMode = ToilCompleteMode.Never;
            yield return wait;
        }
    }
}
