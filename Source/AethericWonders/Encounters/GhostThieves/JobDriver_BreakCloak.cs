using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace AethericWonders
{
    /// <summary>The mage's order, a game of tag: go up to a cloaked ghost and spend mana to break
    /// its cloak the moment they stand next to it. A ghost that can't be touched or reached is
    /// followed and waited for, as near as the mage can get.</summary>
    public class JobDriver_BreakCloak : JobDriver
    {
        /// <summary>How often the way is looked at again.</summary>
        private const int RepathTicks = 15;

        /// <summary>How far around an unreachable ghost a cell to wait on is looked for.</summary>
        private const float WaitRadius = 50f;

        private Pawn_GhostThief Target => (Pawn_GhostThief)job.targetA.Thing;

        private static CompProperties_GhostThief Numbers => CompGhostThief.Numbers;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !Target.Cloaked);
            this.FailOn(() => BaseMod.Bridge.ManaLevel(pawn) < Numbers.breakCloakMana);

            Toil tag = ToilMaker.MakeToil("BreakCloak");
            tag.initAction = Follow;
            tag.tickAction = () =>
            {
                if (BreakCloakOrder.CanTouch(pawn, Target))
                {
                    Touch();
                }
                else if (pawn.IsHashIntervalTick(RepathTicks))
                {
                    Follow();
                }
            };
            tag.defaultCompleteMode = ToilCompleteMode.Never;
            yield return tag;

            // Never reached from the toil above. An order saved during the old cast, which was
            // the second toil, loads here and starts again.
            Toil oldCast = ToilMaker.MakeToil("BreakCloakOldSave");
            oldCast.tickAction = () => JumpToToil(tag);
            oldCast.defaultCompleteMode = ToilCompleteMode.Never;
            yield return oldCast;
        }

        /// <summary>A way that fails doesn't end the order; it is looked for again.</summary>
        public override void Notify_PatherFailed()
        {
            pawn.pather.StopDead();
        }

        private void Touch()
        {
            pawn.pather.StopDead();
            pawn.rotationTracker.FaceTarget(Target);
            bool paid = BaseMod.Bridge.TrySpendMana(pawn, Numbers.breakCloakMana);
            if (paid)
            {
                Target.BreakCloak();
            }
            EndJobWith(paid ? JobCondition.Succeeded : JobCondition.Incompletable);
        }

        private void Follow()
        {
            if (pawn.CanReach(Target, PathEndMode.Touch, Danger.Deadly))
            {
                // The pather follows a thing by itself once it is on the way.
                if ((!pawn.pather.Moving || pawn.pather.Destination.Thing != Target)
                    && !pawn.CanReachImmediate(Target, PathEndMode.Touch))
                {
                    pawn.pather.StartPath(Target, PathEndMode.Touch);
                }
                return;
            }
            IntVec3 cell = NearestCellToWaitOn();
            if (!cell.IsValid)
            {
                // Nothing nearer than where the mage is.
                pawn.pather.StopDead();
            }
            else if (!pawn.pather.Moving || pawn.pather.Destination.Cell != cell)
            {
                pawn.pather.StartPath(cell, PathEndMode.OnCell);
            }
        }

        /// <summary>The cell nearest the ghost that the mage can get to, if it is nearer than the
        /// one they are on.</summary>
        private IntVec3 NearestCellToWaitOn()
        {
            IntVec3 ghost = Target.Position;
            int own = pawn.Position.DistanceToSquared(ghost);
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(ghost, WaitRadius, true))
            {
                if (cell.DistanceToSquared(ghost) >= own)
                {
                    break;
                }
                if (cell.InBounds(pawn.Map) && cell.Standable(pawn.Map)
                    && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly))
                {
                    return cell;
                }
            }
            return IntVec3.Invalid;
        }
    }

    /// <summary>Who can break a cloak, and sending them. The button on the ghost picks the mage
    /// itself; the right-click line (<see cref="FloatMenuOptionProvider_BreakCloak"/>) is for the
    /// selected one.</summary>
    public static class BreakCloakOrder
    {
        /// <summary>How many frames the button's search for a mage holds good.</summary>
        private const int SearchFrames = 20;

        private static CompProperties_GhostThief Numbers => CompGhostThief.Numbers;

        /// <summary>Whether the pawn stands next to the ghost, diagonally too. Nobody can touch a
        /// ghost inside something solid, a closed door among them, or across a sealed
        /// corner.</summary>
        public static bool CanTouch(Pawn pawn, Pawn_GhostThief ghost) =>
            !GhostGlide.IsSolid(ghost.Position, ghost.Map)
                && pawn.CanReachImmediate(ghost, PathEndMode.Touch);

        /// <summary>The button of a cloaked ghost. The game asks for it every frame while the
        /// ghost is selected, so its search is kept for a few frames.</summary>
        public static Command_Action Button(Pawn_GhostThief ghost)
        {
            CompGhostThief comp = ghost.Comp;
            if (comp.searchedMap != ghost.Map || Time.frameCount - comp.searchedFrame >= SearchFrames)
            {
                comp.searchedMage = NearestMage(ghost, out comp.searchedWhyNot);
                comp.searchedMap = ghost.Map;
                comp.searchedFrame = Time.frameCount;
            }
            Pawn mage = comp.searchedMage;
            string whyNot = comp.searchedWhyNot;
            // The cost is a flat amount; the text gives it as a share of the picked mage's own mana.
            float max = mage == null ? 0f : BaseMod.Bridge.ManaMax(mage);
            string cost = max > 0f
                ? (Numbers.breakCloakMana / max).ToStringPercent("F0")
                : "AW_BreakCloakCostByMage".Translate().ToString();
            var button = new Command_Action
            {
                defaultLabel = "AW_BreakCloak".Translate(),
                defaultDesc = "AW_BreakCloakDesc".Translate(cost),
                icon = ContentFinder<Texture2D>.Get("AethericWonders/UI/BreakCloak"),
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
            return null;
        }

        public static void Order(Pawn pawn, Pawn_GhostThief ghost)
        {
            pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(AethericWondersDefOf.AW_BreakCloak, ghost), JobTag.Misc);
            ghost.Comp.ForgetSearch();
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

        /// <summary>The nearest mage who can do it and isn't breaking a cloak already; one with a
        /// way to the ghost goes before one who would have to wait for it. Without any, or with
        /// one already on the way to this ghost, null and why.</summary>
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
            Pawn waiting = null;
            int bestWaiting = int.MaxValue;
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
                if (distance >= best || !pawn.IsColonistPlayerControlled || pawn.Downed || pawn.Deathresting
                    || IsBreaking(pawn) || !(pawn.GetLord()?.AllowsFloatMenu(pawn).Accepted ?? true))
                {
                    continue;
                }
                // The way there is the dearest to ask about, so it comes last.
                if (pawn.CanReach(ghost, PathEndMode.Touch, Danger.Deadly))
                {
                    nearest = pawn;
                    best = distance;
                }
                else if (distance < bestWaiting)
                {
                    waiting = pawn;
                    bestWaiting = distance;
                }
            }
            nearest = nearest ?? waiting;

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
