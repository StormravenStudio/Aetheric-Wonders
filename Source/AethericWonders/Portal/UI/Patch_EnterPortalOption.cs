using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>The mod's one patch. The game offers "Enter" on a portal to every selected pawn
    /// that can take orders, mechanoids included, and has no hook per pawn. For our two ends only,
    /// the option is limited to who <see cref="TravellerRules"/> lets through.</summary>
    [HarmonyPatch(typeof(FloatMenuOptionProvider_EnterMapPortal), "GetSingleOptionFor",
        typeof(Thing), typeof(FloatMenuContext))]
    public static class Patch_EnterPortalOption
    {
        public static void Postfix(Thing clickedThing, FloatMenuContext context, ref FloatMenuOption __result)
        {
            // A closed portal keeps the game's own disabled option, which says it is closed.
            if (__result == null || !(clickedThing is Building_PortalEnd portal) || !portal.IsEnterable(out _))
            {
                return;
            }
            if (!context.IsMultiselect)
            {
                AcceptanceReport report = WithLoad(context.FirstSelectedPawn);
                if (!report.Accepted)
                {
                    __result = Refused(portal, report.Reason);
                }
                return;
            }
            List<Pawn> travellers = context.ValidSelectedPawns.Where(p => CanEnter(p, portal).Accepted).ToList();
            if (travellers.Count == 0)
            {
                __result = Refused(portal, CanEnter(context.FirstSelectedPawn, portal).Reason);
                return;
            }
            __result = new FloatMenuOption(portal.EnterString, () =>
            {
                foreach (Pawn pawn in travellers)
                {
                    Job job = JobMaker.MakeJob(JobDefOf.EnterPortal, portal);
                    job.playerForced = true;
                    pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }
            }, MenuOptionPriority.High);
        }

        /// <summary>Our rules, for the pawn and for whoever it carries, who goes through with
        /// it.</summary>
        private static AcceptanceReport WithLoad(Pawn pawn)
        {
            AcceptanceReport report = TravellerRules.CanTravel(pawn);
            if (report.Accepted && pawn.carryTracker?.CarriedThing is Pawn carried)
            {
                return TravellerRules.CanTravel(carried);
            }
            return report;
        }

        /// <summary>Our rules, and what the game asks of anyone who walks in by himself.</summary>
        private static AcceptanceReport CanEnter(Pawn pawn, Building_PortalEnd portal)
        {
            AcceptanceReport report = WithLoad(pawn);
            if (!report.Accepted)
            {
                return report;
            }
            if (!pawn.CanReach(portal, PathEndMode.ClosestTouch, Danger.Deadly))
            {
                return "NoPath".Translate().Resolve();
            }
            if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
            {
                return "Incapable".Translate().Resolve();
            }
            return true;
        }

        private static FloatMenuOption Refused(Building_PortalEnd portal, string reason)
        {
            return new FloatMenuOption("CannotEnterPortal".Translate(portal.Label) + ": " + reason, null);
        }
    }
}
