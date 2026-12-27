using RimWorld;
using Verse;
using Verse.AI;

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
        public static JobDef AW_HaulToAltarUpgrade;
        public static JobDef AW_BuildAltarUpgrade;
        public static JobDef AW_GhostSteal;
        public static JobDef AW_GhostLeave;
        public static JobDef AW_GhostWait;
        public static JobDef AW_BreakCloak;
        public static DutyDef AW_GhostCloaked;
        public static DutyDef AW_GhostUncloaked;
        public static PawnKindDef AW_GhostThief;
        public static FactionDef AW_GhostThiefFaction;

        static AethericWondersDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(AethericWondersDefOf));
        }
    }
}
