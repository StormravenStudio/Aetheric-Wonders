using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>The work of an upgrade. TargetA is the altar. The work done stays on the altar, so
    /// that another can carry on.</summary>
    public class JobDriver_BuildAltarUpgrade : JobDriver
    {
        private const float SkillPerTick = 0.25f;

        private Building_PortalAltar Altar => (Building_PortalAltar)job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil work = ToilMaker.MakeToil("BuildAltarUpgrade");
            work.handlingFacing = true;
            work.defaultCompleteMode = ToilCompleteMode.Never;
            work.activeSkill = () => SkillDefOf.Construction;
            work.tickIntervalAction = delta =>
            {
                Building_PortalAltar altar = Altar;
                if (!altar.Upgrade.HasAllMaterials)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                pawn.rotationTracker.FaceTarget(job.targetA);
                pawn.skills?.Learn(SkillDefOf.Construction, SkillPerTick * delta);
                altar.Upgrade.DoWork(pawn.GetStatValue(StatDefOf.ConstructionSpeed) * delta);
                if (!altar.Upgrade.Ordered)
                {
                    EndJobWith(JobCondition.Succeeded);
                }
            };
            work.WithProgressBar(TargetIndex.A, () => Altar.Upgrade.WorkShare);
            yield return work;
        }
    }
}
