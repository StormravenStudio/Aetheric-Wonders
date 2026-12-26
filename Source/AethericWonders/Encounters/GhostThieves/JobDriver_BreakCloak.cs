using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace AethericWonders
{
    /// <summary>The mage's order: go within range and sight of a cloaked ghost, and spend mana to
    /// break its cloak.</summary>
    public class JobDriver_BreakCloak : JobDriver
    {
        private Pawn_GhostThief Target => (Pawn_GhostThief)job.targetA.Thing;

        private static CompProperties_GhostThief Numbers => BreakCloakOrder.Numbers;

        private bool InRange => BreakCloakOrder.InRange(pawn, Target);

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !Target.Cloaked);

            Toil approach = ToilMaker.MakeToil("BreakCloakApproach");
            approach.tickAction = () =>
            {
                if (InRange)
                {
                    pawn.pather.StopDead();
                    ReadyForNextToil();
                }
                else if (!pawn.pather.Moving)
                {
                    if (!pawn.CanReach(Target, PathEndMode.Touch, Danger.Deadly))
                    {
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    pawn.pather.StartPath(Target, PathEndMode.Touch);
                }
            };
            approach.defaultCompleteMode = ToilCompleteMode.Never;
            yield return approach;

            Toil cast = Toils_General.Wait(Numbers.breakCloakWarmupTicks);
            cast.WithProgressBarToilDelay(TargetIndex.A);
            cast.handlingFacing = true;
            cast.tickAction = () => pawn.rotationTracker.FaceTarget(Target);
            yield return cast;

            Toil finish = ToilMaker.MakeToil("BreakCloak");
            finish.initAction = () =>
            {
                // It may have slipped out of range or sight during the cast.
                if (!InRange)
                {
                    JumpToToil(approach);
                    return;
                }
                if (BaseMod.Bridge.TrySpendMana(pawn, Numbers.breakCloakMana))
                {
                    Target.BreakCloak();
                }
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    /// <summary>Who can break a cloak, and sending them. The button on the ghost picks the mage
    /// itself; the right-click line (<see cref="FloatMenuOptionProvider_BreakCloak"/>) is for the
    /// selected one.</summary>
    public static class BreakCloakOrder
    {
        public static CompProperties_GhostThief Numbers =>
            AethericWondersDefOf.AW_GhostThief.race.GetCompProperties<CompProperties_GhostThief>();

        /// <summary>A stand-in from the game until the button has its own icon.</summary>
        private static Texture2D Icon => TexCommand.Attack;

        /// <summary>Whether the pawn can break the cloak from where it stands.</summary>
        public static bool InRange(Pawn pawn, Pawn_GhostThief ghost) =>
            pawn.Position.DistanceTo(ghost.Position) <= Numbers.breakCloakRange
            && GenSight.LineOfSight(pawn.Position, ghost.Position, pawn.Map);

        /// <summary>The button of a cloaked ghost. The game asks for it every frame while the
        /// ghost is selected.</summary>
        public static Command_Action Button(Pawn_GhostThief ghost)
        {
            Pawn mage = NearestMage(ghost, out string whyNot);
            // The cost is a flat amount; the text gives it as a share of the picked mage's own mana.
            float max = mage == null ? 0f : BaseMod.Bridge.ManaMax(mage);
            string cost = max > 0f
                ? (Numbers.breakCloakMana / max).ToStringPercent("F0")
                : "AW_BreakCloakCostByMage".Translate().ToString();
            var button = new Command_Action
            {
                defaultLabel = "AW_BreakCloak".Translate(),
                defaultDesc = "AW_BreakCloakDesc".Translate(cost),
                icon = Icon,
                action = () => SendNearest(ghost)
            };
            if (mage == null)
            {
                button.Disable(whyNot);
            }
            return button;
        }

        /// <summary>Why this mage can't be sent to this ghost, or null. A mage who is downed or
        /// out of their mind gets no right-click menu from the game, so neither is asked
        /// here.</summary>
        public static string WhyNot(Pawn mage, Pawn_GhostThief ghost)
        {
            if (BaseMod.Bridge.ManaLevel(mage) < Numbers.breakCloakMana)
            {
                return "AW_BreakCloakNoMana".Translate(mage.LabelShortCap);
            }
            if (!CanGetThere(mage, ghost))
            {
                return "AW_BreakCloakNoPath".Translate(mage.LabelShortCap);
            }
            return null;
        }

        public static void Order(Pawn pawn, Pawn_GhostThief ghost)
        {
            pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(AethericWondersDefOf.AW_BreakCloak, ghost), JobTag.Misc);
        }

        /// <summary>Chooses at the moment of the press: with several ghosts selected the game
        /// presses every one's button in turn, and each takes another mage.</summary>
        private static void SendNearest(Pawn_GhostThief ghost)
        {
            if (!ghost.Spawned || !ghost.Cloaked)
            {
                return;
            }
            Pawn mage = NearestMage(ghost, out string whyNot);
            if (mage == null)
            {
                Messages.Message(whyNot, ghost, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            Order(mage, ghost);
        }

        /// <summary>The nearest mage who can do it and isn't breaking a cloak already. Without
        /// one, or with one already on the way to this ghost, null and why.</summary>
        private static Pawn NearestMage(Pawn_GhostThief ghost, out string whyNot)
        {
            List<Pawn> people = ghost.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < people.Count; i++)
            {
                if (IsBreaking(people[i], ghost))
                {
                    whyNot = "AW_BreakCloakOnTheWay".Translate(people[i].LabelShortCap);
                    return null;
                }
            }

            float cost = Numbers.breakCloakMana;
            bool anyMage = false;
            bool anyWithMana = false;
            Pawn nearest = null;
            int best = int.MaxValue;
            for (int i = 0; i < people.Count; i++)
            {
                Pawn pawn = people[i];
                if (!pawn.IsColonist || !BaseMod.Bridge.HasMana(pawn))
                {
                    continue;
                }
                anyMage = true;
                if (BaseMod.Bridge.ManaLevel(pawn) < cost)
                {
                    continue;
                }
                anyWithMana = true;
                int distance = pawn.Position.DistanceToSquared(ghost.Position);
                // The way there is the dearest to ask about, so it comes last.
                if (distance < best && pawn.IsColonistPlayerControlled && !pawn.Downed && !pawn.Deathresting
                    && !IsBreaking(pawn) && (pawn.GetLord()?.AllowsFloatMenu(pawn).Accepted ?? true)
                    && CanGetThere(pawn, ghost))
                {
                    nearest = pawn;
                    best = distance;
                }
            }

            if (nearest != null)
            {
                whyNot = null;
            }
            else if (!anyMage)
            {
                whyNot = "AW_BreakCloakNoMage".Translate();
            }
            else if (!anyWithMana)
            {
                whyNot = "AW_BreakCloakNoneWithMana".Translate();
            }
            else
            {
                whyNot = "AW_BreakCloakNoneFree".Translate();
            }
            return nearest;
        }

        private static bool CanGetThere(Pawn pawn, Pawn_GhostThief ghost) =>
            InRange(pawn, ghost) || pawn.CanReach(ghost, PathEndMode.Touch, Danger.Deadly);

        /// <summary>Whether the pawn has the order, being carried out or waiting its turn, for
        /// this ghost or, with none given, for any.</summary>
        private static bool IsBreaking(Pawn pawn, Pawn_GhostThief ghost = null)
        {
            if (IsOrder(pawn.CurJob, ghost))
            {
                return true;
            }
            JobQueue queue = pawn.jobs?.jobQueue;
            for (int i = 0; queue != null && i < queue.Count; i++)
            {
                if (IsOrder(queue[i].job, ghost))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsOrder(Job job, Pawn_GhostThief ghost) =>
            job != null && job.def == AethericWondersDefOf.AW_BreakCloak && (ghost == null || job.targetA.Thing == ghost);
    }
}
