using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>The mage's order: go within range and sight of a cloaked ghost, and spend mana to
    /// break its cloak.</summary>
    public class JobDriver_BreakCloak : JobDriver
    {
        private Pawn_GhostThief Target => (Pawn_GhostThief)job.targetA.Thing;

        private static CompProperties_GhostThief Numbers => BreakCloakOrder.Numbers;

        private bool InRange =>
            pawn.Position.DistanceTo(Target.Position) <= Numbers.breakCloakRange
            && GenSight.LineOfSight(pawn.Position, Target.Position, pawn.Map);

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

    /// <summary>Who can give the order, and giving it.</summary>
    public static class BreakCloakOrder
    {
        public static CompProperties_GhostThief Numbers =>
            AethericWondersDefOf.AW_GhostThief.race.GetCompProperties<CompProperties_GhostThief>();

        /// <summary>A colonist with mana, while a cloaked ghost is on their map.</summary>
        public static bool Offered(Pawn pawn) =>
            pawn.Spawned && pawn.IsColonistPlayerControlled && GhostThieves.AnyCloakedOn(pawn.Map)
            && BaseMod.Bridge.HasMana(pawn);

        /// <summary>Null if the pawn can't give the order at all.</summary>
        public static Command_Action Button(Pawn pawn)
        {
            if (!Offered(pawn))
            {
                return null;
            }
            float cost = Numbers.breakCloakMana;
            // The cost is a flat amount; the text gives it as a share of this mage's own mana.
            float max = BaseMod.Bridge.ManaMax(pawn);
            var button = new Command_Action
            {
                defaultLabel = "AW_BreakCloak".Translate(),
                defaultDesc = "AW_BreakCloakDesc".Translate((max > 0f ? cost / max : cost).ToStringPercent("F0")),
                // A stand-in from the game until the button has its own icon.
                icon = TexCommand.Attack,
                action = () => Choose(pawn)
            };
            if (pawn.Downed)
            {
                button.Disable("AW_BreakCloakDowned".Translate(pawn.LabelShortCap));
            }
            else if (BaseMod.Bridge.ManaLevel(pawn) < cost)
            {
                button.Disable("AW_BreakCloakNoMana".Translate(pawn.LabelShortCap));
            }
            return button;
        }

        public static bool CanTarget(Thing thing) => thing is Pawn_GhostThief ghost && ghost.Spawned && ghost.Cloaked;

        public static void Order(Pawn pawn, Pawn_GhostThief ghost)
        {
            pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(AethericWondersDefOf.AW_BreakCloak, ghost), JobTag.Misc);
        }

        private static void Choose(Pawn pawn)
        {
            var parameters = new TargetingParameters
            {
                canTargetPawns = true,
                canTargetBuildings = false,
                validator = target => CanTarget(target.Thing)
            };
            Find.Targeter.BeginTargeting(parameters, target =>
            {
                if (CanTarget(target.Thing))
                {
                    Order(pawn, (Pawn_GhostThief)target.Thing);
                }
            });
        }
    }

    /// <summary>Puts the button on people. A component of ours, so that no patch is needed.</summary>
    public class CompBreakCloakOrder : ThingComp
    {
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            Command_Action button = BreakCloakOrder.Button((Pawn)parent);
            if (button != null)
            {
                yield return button;
            }
        }
    }

    /// <summary>Gives every humanlike race the component, at startup and in code, so that races
    /// from other mods have it too.</summary>
    [StaticConstructorOnStartup]
    public static class BreakCloakRaces
    {
        static BreakCloakRaces()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading
                .Where(d => d.race != null && d.race.Humanlike))
            {
                def.comps.Add(new CompProperties(typeof(CompBreakCloakOrder)));
            }
        }
    }
}
