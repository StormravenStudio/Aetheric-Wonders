using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>A mage gives mana to the altar until only the share they keep is left, the way
    /// the base mod's mana siphon works. TargetA is the altar, TargetB where the mage stands.</summary>
    public class JobDriver_ChannelMana : JobDriver
    {
        /// <summary>A mage starts only with full mana. As the base mod counts "full".</summary>
        private const float FullShare = 0.99f;

        private Building_PortalAltar Altar => (Building_PortalAltar)job.targetA.Thing;

        /// <summary>Whether this pawn has the full mana it takes to start.</summary>
        public static bool HasFullMana(Pawn pawn)
        {
            float max = BaseMod.Bridge.ManaMax(pawn);
            return max > 0f && BaseMod.Bridge.ManaLevel(pawn) >= max * FullShare;
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // The altar itself is not reserved: several mages channel together.
            return pawn.ReserveSittableOrSpot(job.targetB.Cell, job, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            // Switching mage charging off also sends away those who came by themselves.
            this.FailOn(() => !Altar.WantsWork || (!Altar.MagesMayCharge && !job.playerForced));
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            Toil channel = ToilMaker.MakeToil("ChannelMana");
            channel.handlingFacing = true;
            channel.defaultCompleteMode = ToilCompleteMode.Never;
            channel.tickIntervalAction = delta =>
            {
                pawn.rotationTracker.FaceTarget(job.targetA);
                Give(delta);
            };
            yield return channel;
        }

        private void Give(int delta)
        {
            Building_PortalAltar altar = Altar;
            PortalAltarExtension numbers = altar.Numbers;
            float spare = BaseMod.Bridge.ManaLevel(pawn) - BaseMod.Bridge.ManaMax(pawn) * altar.ManaToKeep;
            float amount = Mathf.Min(spare, numbers.manaPerSecond / GenTicks.TicksPerRealSecond * delta);
            if (amount <= 0f)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            float taken = altar.AddCharge(amount * numbers.unitsPerMana, ChargeSource.Mages);
            // Only what the altar took is paid for.
            // Never more than they have, whatever rounding did on the way there and back.
            float price = Mathf.Min(taken / numbers.unitsPerMana, BaseMod.Bridge.ManaLevel(pawn));
            if (taken <= 0f || !BaseMod.Bridge.TrySpendMana(pawn, price))
            {
                EndJobWith(JobCondition.Incompletable);
            }
            else if (amount >= spare)
            {
                EndJobWith(JobCondition.Succeeded);
            }
        }
    }
}
