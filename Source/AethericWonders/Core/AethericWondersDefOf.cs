using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>This mod's own Defs that the code names.</summary>
    [DefOf]
    public static class AethericWondersDefOf
    {
        public static ThingDef AW_PortalAltar;
        public static ThingDef AW_PortalBack;
        public static WorldObjectDef AW_PortalDestination;
        public static JobDef AW_SwitchOnPortal;
        public static JobDef AW_ChannelMana;
        public static JobDef AW_MeditateAtAltar;

        static AethericWondersDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(AethericWondersDefOf));
        }
    }
}
