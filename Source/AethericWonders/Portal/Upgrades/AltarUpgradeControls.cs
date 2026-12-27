using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>What the player sees of the upgrades at the altar: the order and cancel buttons and
    /// the lines of the inspect text.</summary>
    public static class AltarUpgradeControls
    {
        public static IEnumerable<Gizmo> Gizmos(Building_PortalAltar altar)
        {
            AltarUpgrade upgrade = altar.Upgrade;
            // Without its magicyte (a config error) the altar offers no upgrade.
            if (upgrade.CanOrder && altar.Numbers.magicyte != null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "AW_UpgradeAltar".Translate(),
                    defaultDesc = "AW_UpgradeAltarDesc".Translate(upgrade.Step + 1, upgrade.MaxStep, CostText(altar)),
                    icon = ContentFinder<Texture2D>.Get("AethericWonders/UI/UpgradeAltar"),
                    action = upgrade.Order
                };
            }
            else if (upgrade.Ordered)
            {
                yield return new Command_Action
                {
                    defaultLabel = "AW_CancelUpgrade".Translate(),
                    defaultDesc = "AW_CancelUpgradeDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
                    action = () => upgrade.Cancel(altar.Map)
                };
            }
        }

        public static void AddStepLine(Building_PortalAltar altar, List<string> lines)
        {
            AltarUpgrade upgrade = altar.Upgrade;
            if (upgrade.Step > 0)
            {
                lines.Add("AW_UpgradeStep".Translate(upgrade.Step, upgrade.MaxStep));
            }
        }

        /// <summary>What an ordered upgrade still needs.</summary>
        public static void AddOrderedLine(Building_PortalAltar altar, List<string> lines)
        {
            AltarUpgrade upgrade = altar.Upgrade;
            if (!upgrade.Ordered)
            {
                return;
            }
            if (upgrade.HasAllMaterials)
            {
                lines.Add("AW_UpgradeWork".Translate(upgrade.WorkShare.ToStringPercent("F0")));
            }
            else
            {
                lines.Add("AW_UpgradeMaterials".Translate(MaterialsText(altar,
                    kind => upgrade.HeldOf(kind) + "/" + upgrade.Required(kind))));
            }
        }

        private static string CostText(Building_PortalAltar altar)
        {
            return MaterialsText(altar, kind => altar.Upgrade.Required(kind).ToString());
        }

        /// <summary>The materials the next step takes, each with an amount.</summary>
        private static string MaterialsText(Building_PortalAltar altar, System.Func<UpgradeMaterial, string> amount)
        {
            return string.Join(", ", AltarUpgrade.Materials
                .Where(kind => altar.Upgrade.Required(kind) > 0)
                .Select(kind => Name(altar, kind) + " " + amount(kind)));
        }

        private static string Name(Building_PortalAltar altar, UpgradeMaterial kind)
        {
            switch (kind)
            {
                case UpgradeMaterial.StoneBlocks:
                    return "AW_UpgradeStoneBlocks".Translate();
                case UpgradeMaterial.Magicyte:
                    return altar.Numbers.magicyte?.label;
                default:
                    return "AW_UpgradeManaCrystals".Translate();
            }
        }
    }
}
