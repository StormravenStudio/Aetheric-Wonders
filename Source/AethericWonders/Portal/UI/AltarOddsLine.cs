using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>The line on the open altar's card that says how likely each encounter is (FR-036).
    /// The card is drawn every frame, so the text is kept for a moment; what the player changes
    /// shows at once, also while paused. Never saved.</summary>
    public class AltarOddsLine
    {
        private const int KeepTicks = 60;
        private const int HoursAhead = 24;

        /// <summary>A smaller chance would read as 0%.</summary>
        private const float SmallestShown = 0.005f;

        private PortalTrip trip;
        private int inputs;
        private int workedOutAt;
        private string text;

        /// <summary>The line for the open trip, or null if there is nothing to list.</summary>
        public string For(PortalTrip open)
        {
            if (open == null || open.closing)
            {
                return null;
            }
            int now = Find.TickManager.TicksGame;
            int current = Inputs(open);
            if (open != trip || current != inputs || now < workedOutAt || now - workedOutAt >= KeepTicks)
            {
                trip = open;
                inputs = current;
                workedOutAt = now;
                text = WorkOut(open, now);
            }
            return text;
        }

        /// <summary>Makes the next call work the line out anew.</summary>
        public void Forget() => trip = null;

        private static int Inputs(PortalTrip open)
        {
            int hash = Gen.HashCombineInt(open.openedTick, open.closesTick);
            hash = Gen.HashCombineInt(hash, EncounterScheduler.StepFor(open));
            List<EncounterDef> defs = DefDatabase<EncounterDef>.AllDefsListForReading;
            for (int i = 0; i < defs.Count; i++)
            {
                hash = Gen.HashCombineInt(hash, EncounterScheduler.IsSkipped(defs[i]) ? 0 : 1);
            }
            return hash;
        }

        private static string WorkOut(PortalTrip open, int now)
        {
            int left = open.TicksLeft;
            // The portal closes before the roll that falls on its closing tick.
            int rolls = Math.Min(HoursAhead, (left - 1) / GenDate.TicksPerHour);
            // The hourly rolls are counted from the opening.
            float ageDays = (now - open.openedTick) / GenDate.TicksPerHour / (float)GenDate.HoursPerDay;
            int step = EncounterScheduler.StepFor(open);
            var entries = new List<string>();
            foreach (EncounterDef def in DefDatabase<EncounterDef>.AllDefsListForReading)
            {
                float chance = EncounterScheduler.ChanceAhead(def, open, ageDays, step, rolls);
                if (chance <= 0f)
                {
                    continue;
                }
                string figure = chance < SmallestShown
                    ? "AW_AltarOddsUnderOne".Translate().Resolve()
                    : chance.ToStringPercent("F0");
                entries.Add("AW_AltarOddsEntry".Translate(def.label, figure).Resolve());
            }
            if (entries.Count == 0)
            {
                return null;
            }
            string key = left < GenDate.TicksPerDay ? "AW_AltarOddsClosing" : "AW_AltarOdds";
            return key.Translate(string.Join(", ", entries)).Resolve();
        }
    }
}
