using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>Colonists bring the materials for an ordered upgrade to the altar.</summary>
    public class WorkGiver_HaulToAltarUpgrade : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest =>
            ThingRequest.ForDef(AethericWondersDefOf.AW_PortalAltar);

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
            JobOnThing(pawn, t, forced) != null;

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_PortalAltar altar) || altar.Faction != pawn.Faction || !altar.Upgrade.Ordered
                || altar.IsForbidden(pawn) || !pawn.CanReach(altar, PathEndMode.Touch, pawn.NormalMaxDanger()))
            {
                return null;
            }
            AltarUpgrade upgrade = altar.Upgrade;
            // What others are already bringing need not be fetched again.
            int[] wanted = AltarUpgrade.Materials.Select(upgrade.StillNeeded).ToArray();
            foreach (Pawn other in pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction))
            {
                Job theirs = other.CurJob;
                if (other != pawn && theirs?.def == AethericWondersDefOf.AW_HaulToAltarUpgrade
                    && theirs.targetB.Thing == altar && theirs.targetA.Thing != null
                    && upgrade.KindOf(theirs.targetA.Thing.def) is UpgradeMaterial brought)
                {
                    wanted[(int)brought] -= theirs.count;
                }
            }
            if (wanted.All(n => n <= 0))
            {
                return null;
            }
            Thing material = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map,
                ThingRequest.ForGroup(ThingRequestGroup.HaulableEver), PathEndMode.ClosestTouch,
                TraverseParms.For(pawn), 9999f,
                thing => upgrade.KindOf(thing.def) is UpgradeMaterial kind && wanted[(int)kind] > 0
                    && !thing.IsForbidden(pawn) && pawn.CanReserve(thing, 1, -1, null, forced));
            if (material == null)
            {
                return null;
            }
            int count = Mathf.Min(material.stackCount, wanted[(int)upgrade.KindOf(material.def).Value],
                pawn.carryTracker.MaxStackSpaceEver(material.def));
            if (count <= 0)
            {
                return null;
            }
            Job job = JobMaker.MakeJob(AethericWondersDefOf.AW_HaulToAltarUpgrade, material, altar);
            job.count = count;
            return job;
        }
    }
}
