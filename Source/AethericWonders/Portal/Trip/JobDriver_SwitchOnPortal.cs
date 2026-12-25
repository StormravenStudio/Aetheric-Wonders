using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>Walks to a full altar and switches the portal on. TargetA is the altar.</summary>
    public class JobDriver_SwitchOnPortal : JobDriver
    {
        private const int SwitchOnTicks = 120;

        private Building_PortalAltar Altar => (Building_PortalAltar)job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !Altar.CanSwitchOn.Accepted);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(SwitchOnTicks, TargetIndex.A)
                .FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch)
                .WithProgressBarToilDelay(TargetIndex.A);
            Toil switchOn = ToilMaker.MakeToil("SwitchOnPortal");
            switchOn.initAction = () => GameComponent_Portal.Instance.StartOpening(Altar);
            yield return switchOn;
        }
    }
}
