using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>A builder does the work of an upgrade once the altar holds its materials.</summary>
    public class WorkGiver_BuildAltarUpgrade : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest =>
            ThingRequest.ForDef(AethericWondersDefOf.AW_PortalAltar);

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return t is Building_PortalAltar altar && altar.Faction == pawn.Faction && altar.Upgrade.HasAllMaterials
                && !altar.IsForbidden(pawn) && !altar.IsBurning() && pawn.CanReserve(altar, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(AethericWondersDefOf.AW_BuildAltarUpgrade, t);
        }
    }
}
