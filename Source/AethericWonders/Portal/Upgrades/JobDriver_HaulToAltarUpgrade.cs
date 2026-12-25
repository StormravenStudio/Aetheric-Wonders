using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>Brings one load of upgrade material to the altar. TargetA is the material, TargetB
    /// the altar.</summary>
    public class JobDriver_HaulToAltarUpgrade : JobDriver
    {
        private Building_PortalAltar Altar => (Building_PortalAltar)job.targetB.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
            this.FailOn(() => !Altar.Upgrade.Ordered);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.A)
                .FailOnSomeonePhysicallyInteracting(TargetIndex.A);
            yield return Toils_Haul.StartCarryThing(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
            Toil deposit = ToilMaker.MakeToil("DepositUpgradeMaterial");
            // Anything left over is put down when the job ends.
            deposit.initAction = () => Altar.Upgrade.TakeFrom(pawn);
            deposit.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return deposit;
        }
    }
}
