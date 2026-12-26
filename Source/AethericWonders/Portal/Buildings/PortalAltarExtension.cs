using System.Collections.Generic;
using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>One upgrade step of the altar: what it takes to build.</summary>
    public class AltarUpgradeCost
    {
        /// <summary>Stone blocks of any kind.</summary>
        public int stoneBlocks;

        /// <summary>Unrefined magicyte.</summary>
        public int rawMagicyte;

        /// <summary>Mana crystals, of any kind.</summary>
        public int manaCrystals;

        public int work;
    }

    /// <summary>What one kind of pump moved in a step when the altar was balanced.</summary>
    public class PumpBaseline
    {
        /// <summary>A defName and not a Def, because other mods may take the pump away.</summary>
        public string pump;

        public float perStep;
    }

    /// <summary>
    /// The balance numbers of the portal altar (specs/001-aether-portal/data-model.md, Numbers for
    /// balancing), set on its Def. The values here are the ones the Def ships. The building's own cost
    /// and work are ordinary Def fields; the odds per upgrade step are on each encounter.
    /// </summary>
    public class PortalAltarExtension : DefModExtension
    {
        /// <summary>Units of aether for the first opening.</summary>
        public float firstOpeningUnits = 1700f;

        /// <summary>Units of a full charge at the default cooldown. Scales with the cooldown option.</summary>
        public float fullChargeUnits = 3400f;

        /// <summary>Units a mage gives for 1.0 of mana.</summary>
        public float unitsPerMana = 520f;

        /// <summary>Mana a channelling mage pays each second.</summary>
        public float manaPerSecond = 0.01f;

        /// <summary>The share of mana that mages keep on a new altar.</summary>
        public float defaultManaToKeep = 0.2f;

        /// <summary>Units each tick from a psycaster meditating nearby.</summary>
        public float unitsPerMeditationTick = 0.0144f;

        /// <summary>How near a meditating psycaster counts, in cells.</summary>
        public float meditationRadius = 4f;

        /// <summary>The upgrades' unrefined magicyte.</summary>
        public ThingDef magicyte;

        /// <summary>The kinds of mana crystal the upgrades take.</summary>
        public List<ThingDef> manaCrystalKinds;

        /// <summary>Upgrade steps 1 to 3, in order.</summary>
        public List<AltarUpgradeCost> upgrades = new List<AltarUpgradeCost>
        {
            new AltarUpgradeCost { stoneBlocks = 150, rawMagicyte = 150, work = 4000 },
            new AltarUpgradeCost { stoneBlocks = 200, rawMagicyte = 250, manaCrystals = 6, work = 6000 },
            new AltarUpgradeCost { stoneBlocks = 250, rawMagicyte = 400, manaCrystals = 15, work = 8000 }
        };

        /// <summary>The pumps whose strength the mod options can measure.</summary>
        public List<PumpBaseline> pumpBaselines = new List<PumpBaseline>();

        /// <summary>Makes every stone block of the game, other mods' too, a stuff the altar can be
        /// built from. Here because it is before the game checks the Defs and before anything has
        /// asked what the altar can be made of.</summary>
        public override void ResolveReferences(Def parentDef)
        {
            base.ResolveReferences(parentDef);
            StuffCategoryDef category = DefDatabase<StuffCategoryDef>.GetNamed("AW_StoneBlocks");
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.stuffProps?.categories != null
                    && def.thingCategories?.Contains(ThingCategoryDefOf.StoneBlocks) == true
                    && !def.stuffProps.categories.Contains(category))
                {
                    def.stuffProps.categories.Add(category);
                }
            }
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (firstOpeningUnits <= 0f || fullChargeUnits <= 0f)
            {
                yield return "firstOpeningUnits and fullChargeUnits must be above 0";
            }
            if (defaultManaToKeep < 0f || defaultManaToKeep > 0.9f)
            {
                yield return "defaultManaToKeep must be from 0 to 0.9";
            }
            if (upgrades == null || upgrades.Count != 3)
            {
                yield return "upgrades must have exactly three steps";
            }
            if (magicyte == null || manaCrystalKinds.NullOrEmpty())
            {
                yield return "magicyte and manaCrystalKinds must be set";
            }
        }
    }
}
