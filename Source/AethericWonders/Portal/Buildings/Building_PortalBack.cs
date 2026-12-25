using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>The way back, on the far side. It belongs to one trip and is removed with it.
    /// The player can't damage, claim or deconstruct it.</summary>
    public class Building_PortalBack : Building_PortalEnd
    {
        public Building_PortalAltar altar;

        public override void PreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
        {
            absorbed = true;
        }

        public override AcceptanceReport ClaimableBy(Faction by)
        {
            return false;
        }

        public override AcceptanceReport DeconstructibleBy(Faction faction)
        {
            return false;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref altar, "altar");
        }
    }
}
