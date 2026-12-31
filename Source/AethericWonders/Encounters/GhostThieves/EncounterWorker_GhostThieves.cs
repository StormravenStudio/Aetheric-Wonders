using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using Verse;

namespace AethericWonders
{
    /// <summary>From this home colony wealth on, so many ghosts come at once.</summary>
    public class GhostCountStep
    {
        public int wealth;
        public int count = 1;
    }

    public class GhostThievesProperties : EncounterWorkerProperties
    {
        public PawnKindDef pawnKind;

        /// <summary>Steps, not a curve: nothing in between them.</summary>
        public List<GhostCountStep> countByWealth;

        public override IEnumerable<string> ConfigErrors()
        {
            if (pawnKind == null)
            {
                yield return "workerProperties.pawnKind is missing";
            }
            if (countByWealth.NullOrEmpty())
            {
                yield return "workerProperties.countByWealth is empty";
            }
            else if (countByWealth.Any(s => s.count < 1))
            {
                yield return "workerProperties.countByWealth has a step with no ghosts";
            }
        }

        /// <summary>The highest step reached; below them all, the lowest.</summary>
        public GhostCountStep StepFor(float wealth) =>
            countByWealth.Where(s => s.wealth <= wealth).OrderByDescending(s => s.wealth).FirstOrDefault()
            ?? countByWealth.OrderBy(s => s.wealth).First();
    }

    /// <summary>Cloaked thieves come through at home, take materials and run for the portal. What
    /// they do once here is their own AI's (<see cref="JobGiver_GhostThief"/>).</summary>
    public class EncounterWorker_GhostThieves : EncounterWorker
    {
        private GhostThievesProperties Properties => (GhostThievesProperties)def.workerProperties;

        public override bool CanHappen(EncounterContext c)
        {
            return c.end == EncounterEnd.Home && c.arrivalCell.IsValid && TheftRules.AnyOn(c.map);
        }

        public int CountFor(float wealth)
        {
            GhostCountStep step = Properties.StepFor(wealth);
            return AethericWondersMod.Settings.GhostCount(step.wealth, step.count);
        }

        public override void DoOptions(Listing_Standard listing, AethericWondersSettings settings)
        {
            foreach (GhostCountStep step in Properties.countByWealth)
            {
                int count = settings.GhostCount(step.wealth, step.count);
                int chosen = AethericWondersSettings.Slider(listing,
                    "AW_SettingGhostCount".Translate(step.wealth.ToString("N0"), count), count,
                    AethericWondersSettings.MinGhostCount, AethericWondersSettings.MaxGhostCount,
                    "AW_SettingGhostCountDesc".Translate());
                if (chosen != count)
                {
                    settings.SetGhostCount(step.wealth, chosen, step.count);
                }
            }

            IntRange fromDef = CompGhostThief.Numbers.lootValue;
            IntRange loot = settings.GhostLoot(fromDef);
            int lowest = AethericWondersSettings.Slider(listing,
                "AW_SettingGhostLootLowest".Translate(loot.min), loot.min,
                AethericWondersSettings.MinGhostLoot, AethericWondersSettings.MaxGhostLoot,
                "AW_SettingGhostLootDesc".Translate());
            int highest = AethericWondersSettings.Slider(listing,
                "AW_SettingGhostLootHighest".Translate(loot.max), loot.max,
                AethericWondersSettings.MinGhostLoot, AethericWondersSettings.MaxGhostLoot,
                "AW_SettingGhostLootDesc".Translate());
            // Neither slider pushes the other: the one that is moved stops at it.
            if (lowest != loot.min)
            {
                settings.SetGhostLoot(new IntRange(Math.Min(lowest, loot.max), loot.max), fromDef);
            }
            else if (highest != loot.max)
            {
                settings.SetGhostLoot(new IntRange(loot.min, Math.Max(highest, loot.min)), fromDef);
            }
        }

        public override bool TryStart(EncounterContext c, out LookTargets arrived)
        {
            var ghosts = new List<Pawn>();
            int count = CountFor(c.map.wealthWatcher.WealthTotal);
            for (int i = 0; i < count; i++)
            {
                if (!c.TryFindCellNearEnd(out IntVec3 cell))
                {
                    cell = c.arrivalCell;
                }
                ghosts.Add(GhostThieves.Spawn(Properties.pawnKind, cell, c.map, c.trip.altar));
            }
            arrived = new LookTargets(ghosts);
            return true;
        }

        /// <summary>Every ghost drops what it carries and fades. By every map, because the altar
        /// may be gone already; only one portal is ever open.</summary>
        public override void PortalClosing(PortalTrip trip)
        {
            foreach (Map map in Find.Maps.ToList())
            {
                foreach (Pawn_GhostThief ghost in GhostThieves.On(map).ToList())
                {
                    ghost.FadeAway();
                }
            }
        }
    }
}
