using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>The altar's controls for the mages: whether they come by themselves, and the share
    /// of their mana they keep.</summary>
    public static class AltarChargeGizmos
    {
        /// <summary>The most that can be kept, in percent.</summary>
        private const int MostKept = 90;

        public static IEnumerable<Gizmo> For(Building_PortalAltar altar)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "AW_MagesCharge".Translate(),
                defaultDesc = "AW_MagesChargeDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("AethericWonders/UI/MagesCharge"),
                isActive = () => altar.MagesMayCharge,
                toggleAction = () => altar.MagesMayCharge = !altar.MagesMayCharge
            };
            yield return new Command_Action
            {
                defaultLabel = "AW_ManaKept".Translate(altar.ManaToKeep.ToStringPercent("F0")),
                defaultDesc = "AW_ManaKeptDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/SetTargetFuelLevel"),
                action = () => Find.WindowStack.Add(new Dialog_Slider(
                    value => "AW_ManaKept".Translate((value / 100f).ToStringPercent("F0")),
                    0, MostKept, value => altar.ManaToKeep = value / 100f,
                    Mathf.RoundToInt(altar.ManaToKeep * 100f)))
            };
        }
    }
}
