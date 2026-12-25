using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>Sends mages to the altar by themselves, as part of the base mod's magic work. A
    /// direct order comes from the altar's own right-click option.</summary>
    public class WorkGiver_ChannelMana : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest =>
            ThingRequest.ForDef(AethericWondersDefOf.AW_PortalAltar);

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => !BaseMod.Bridge.HasMana(pawn);

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return t is Building_PortalAltar altar && altar.Faction == pawn.Faction && altar.MagesMayCharge
                && altar.WantsWork && !altar.IsForbidden(pawn) && JobDriver_ChannelMana.HasFullMana(pawn)
                && ChargingSpot.TryFind(pawn, altar, pawn.NormalMaxDanger(), out _);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return ChargingSpot.TryFind(pawn, (Building_PortalAltar)t, pawn.NormalMaxDanger(), out IntVec3 spot)
                ? JobMaker.MakeJob(AethericWondersDefOf.AW_ChannelMana, t, spot)
                : null;
        }
    }
}
