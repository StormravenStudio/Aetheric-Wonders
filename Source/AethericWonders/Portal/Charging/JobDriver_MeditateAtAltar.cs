using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>The order "meditate at the altar": the game's own meditation, without its demand
    /// for a fitting focus type, so that any psycaster can do it. TargetA is where the pawn
    /// stands, TargetC the altar. The altar counts the meditation itself.</summary>
    public class JobDriver_MeditateAtAltar : JobDriver_Meditate
    {
        private Building_PortalAltar Altar => (Building_PortalAltar)job.targetC.Thing;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.C);
            this.FailOn(() => !Altar.WantsWork);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            Toil meditate = ToilMaker.MakeToil("MeditateAtAltar");
            meditate.socialMode = RandomSocialMode.Off;
            meditate.handlingFacing = true;
            meditate.defaultCompleteMode = ToilCompleteMode.Delay;
            meditate.defaultDuration = job.def.joyDuration;
            meditate.FailOn(() => !MeditationUtility.CanMeditateNow(pawn)
                || !MeditationUtility.SafeEnvironmentalConditions(pawn, TargetLocA, Map));
            meditate.AddPreTickAction(() =>
            {
                pawn.rotationTracker.FaceTarget(job.targetC);
                MeditationTick();
            });
            yield return meditate;
        }
    }
}
