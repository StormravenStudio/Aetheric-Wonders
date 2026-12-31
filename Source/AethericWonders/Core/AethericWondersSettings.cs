using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>The mod options and their window (specs/001-aether-portal/data-model.md, Mod
    /// settings).</summary>
    public class AethericWondersSettings : ModSettings
    {
        public const int DefaultCooldownDays = 5;
        public const int MinCooldownDays = 1;
        public const int MaxCooldownDays = 20;

        public const int DefaultTimeOpenDays = 3;
        public const int MinTimeOpenDays = 1;
        public const int MaxTimeOpenDays = 10;

        public const int DefaultPipeChargePercent = 100;
        public const int MinPipeChargePercent = 10;
        public const int MaxPipeChargePercent = 500;

        public const int MinGhostCount = 1;
        public const int MaxGhostCount = 20;

        public const int MinGhostLoot = 50;
        public const int MaxGhostLoot = 5000;

        /// <summary>The share of a row that a slider's label takes.</summary>
        private const float SliderLabelShare = 0.6f;

        /// <summary>How long a full charge takes at the flow the numbers are set for.</summary>
        public int cooldownDays = DefaultCooldownDays;

        /// <summary>How long a portal stays open. Read when a portal opens.</summary>
        public int timeOpenDays = DefaultTimeOpenDays;

        /// <summary>How much of a unit of charge each unit from the pipes is worth, in percent.
        /// Mages and psycasters are not affected.</summary>
        public int pipeChargePercent = DefaultPipeChargePercent;

        /// <summary>The encounters that are switched off, by defName. Every other one is on, a new
        /// one too.</summary>
        private List<string> switchedOff = new List<string>();

        // The ghosts' options hold only what the player changed, so that new defaults in XML reach
        // those who changed nothing.

        /// <summary>Ghosts at once, by the wealth of their step.</summary>
        private Dictionary<int, int> ghostCounts = new Dictionary<int, int>();

        /// <summary>The lowest and highest one ghost takes, in silver; -1 for the XML's.</summary>
        private int ghostLootLowest = -1;
        private int ghostLootHighest = -1;

        /// <summary>Where the window is scrolled to.</summary>
        public Vector2 scroll;

        private float contentHeight;

        public int GhostCount(int stepWealth, int fromDef) =>
            ghostCounts.TryGetValue(stepWealth, out int count) ? count : fromDef;

        public void SetGhostCount(int stepWealth, int count, int fromDef)
        {
            if (count == fromDef)
            {
                ghostCounts.Remove(stepWealth);
            }
            else
            {
                ghostCounts[stepWealth] = Mathf.Clamp(count, MinGhostCount, MaxGhostCount);
            }
        }

        /// <summary>The range one ghost picks its value from, never the lowest above the
        /// highest.</summary>
        public IntRange GhostLoot(IntRange fromDef)
        {
            int lowest = ghostLootLowest < 0 ? fromDef.min : ghostLootLowest;
            int highest = ghostLootHighest < 0 ? fromDef.max : ghostLootHighest;
            return new IntRange(Mathf.Min(lowest, highest), highest);
        }

        public void SetGhostLoot(IntRange range, IntRange fromDef)
        {
            int highest = Mathf.Clamp(range.max, MinGhostLoot, MaxGhostLoot);
            int lowest = Mathf.Clamp(range.min, MinGhostLoot, highest);
            ghostLootLowest = lowest == fromDef.min ? -1 : lowest;
            ghostLootHighest = highest == fromDef.max ? -1 : highest;
        }

        /// <summary>Takes over the ghosts' options of another, such as one just read from
        /// disk.</summary>
        public void CopyGhostOptions(AethericWondersSettings from)
        {
            ghostCounts = new Dictionary<int, int>(from.ghostCounts);
            ghostLootLowest = from.ghostLootLowest;
            ghostLootHighest = from.ghostLootHighest;
        }

        /// <summary>Altar units for one unit from the pipes.</summary>
        public float PipeChargeFactor => pipeChargePercent / 100f;

        public bool IsEncounterOn(EncounterDef def) => !switchedOff.Contains(def.defName);

        public void SetEncounterOn(EncounterDef def, bool on)
        {
            switchedOff.Remove(def.defName);
            if (!on)
            {
                switchedOff.Add(def.defName);
            }
        }

        public void ResetToDefaults()
        {
            switchedOff.Clear();
            cooldownDays = DefaultCooldownDays;
            timeOpenDays = DefaultTimeOpenDays;
            pipeChargePercent = DefaultPipeChargePercent;
            ghostCounts.Clear();
            ghostLootLowest = -1;
            ghostLootHighest = -1;
        }

        public void DoWindowContents(Rect inRect)
        {
            // Scrolls once it no longer fits; the height is the one of the last drawing.
            bool fits = contentHeight <= inRect.height;
            var view = new Rect(0f, 0f, fits ? inRect.width : inRect.width - GenUI.ScrollBarWidth,
                Mathf.Max(contentHeight, inRect.height));
            Widgets.BeginScrollView(inRect, ref scroll, view);
            // One column, or a long list would go on beside itself.
            var listing = new Listing_Standard { maxOneColumn = true };
            listing.Begin(view);

            cooldownDays = Slider(listing, "AW_SettingCooldown".Translate(cooldownDays), cooldownDays,
                MinCooldownDays, MaxCooldownDays, "AW_SettingCooldownDesc".Translate());
            timeOpenDays = Slider(listing, "AW_SettingTimeOpen".Translate(timeOpenDays), timeOpenDays,
                MinTimeOpenDays, MaxTimeOpenDays, "AW_SettingTimeOpenDesc".Translate());
            pipeChargePercent = Slider(listing, "AW_SettingPipeCharge".Translate(PipeChargeFactor.ToStringPercent("F0")),
                pipeChargePercent, MinPipeChargePercent, MaxPipeChargePercent, "AW_SettingPipeChargeDesc".Translate());
            PumpStrength(listing);

            listing.GapLine();
            listing.Label("AW_SettingEncounters".Translate());
            foreach (EncounterDef def in DefDatabase<EncounterDef>.AllDefsListForReading)
            {
                bool on = IsEncounterOn(def);
                bool was = on;
                listing.CheckboxLabeled(def.LabelCap, ref on, def.description);
                if (on != was)
                {
                    SetEncounterOn(def, on);
                }
                if (on)
                {
                    def.Worker.DoOptions(listing, this);
                }
            }

            listing.Gap();
            if (listing.ButtonText("AW_SettingDefaults".Translate()))
            {
                ResetToDefaults();
            }
            contentHeight = listing.CurHeight;
            listing.End();
            Widgets.EndScrollView();
        }

        /// <summary>What the player's pumps suggest for the pipe charge. The slider only moves
        /// when the button is pressed.</summary>
        private void PumpStrength(Listing_Standard listing)
        {
            if (!BaseMod.Bridge.Available(BridgeArea.PumpReadout))
            {
                return;
            }
            GameComponent_PumpMeter meter = GameComponent_PumpMeter.Instance;
            if (meter == null || !meter.TryGetStrength(out float strength))
            {
                listing.Label("AW_SettingPumpNone".Translate());
                return;
            }
            int suggested = Mathf.Clamp(Mathf.RoundToInt(100f / strength),
                MinPipeChargePercent, MaxPipeChargePercent);
            listing.Label("AW_SettingPumpStrength".Translate(
                strength.ToStringPercent("F0"), (suggested / 100f).ToStringPercent("F0")));
            if (listing.ButtonText("AW_SettingUseSuggested".Translate()))
            {
                pipeChargePercent = suggested;
            }
        }

        internal static int Slider(Listing_Standard listing, string label, int value, int min, int max, string tooltip) =>
            Mathf.RoundToInt(listing.SliderLabeled(label, value, min, max, SliderLabelShare, tooltip));

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref cooldownDays, "cooldownDays", DefaultCooldownDays);
            Scribe_Values.Look(ref timeOpenDays, "timeOpenDays", DefaultTimeOpenDays);
            Scribe_Values.Look(ref pipeChargePercent, "pipeChargePercent", DefaultPipeChargePercent);
            Scribe_Collections.Look(ref switchedOff, "switchedOffEncounters", LookMode.Value);
            Scribe_Collections.Look(ref ghostCounts, "ghostCounts", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref ghostLootLowest, "ghostLootLowest", -1);
            Scribe_Values.Look(ref ghostLootHighest, "ghostLootHighest", -1);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                switchedOff = switchedOff ?? new List<string>();
                ghostCounts = ghostCounts ?? new Dictionary<int, int>();
                foreach (int wealth in new List<int>(ghostCounts.Keys))
                {
                    ghostCounts[wealth] = Mathf.Clamp(ghostCounts[wealth], MinGhostCount, MaxGhostCount);
                }
                if (ghostLootLowest >= 0)
                {
                    ghostLootLowest = Mathf.Clamp(ghostLootLowest, MinGhostLoot, MaxGhostLoot);
                }
                if (ghostLootHighest >= 0)
                {
                    ghostLootHighest = Mathf.Clamp(ghostLootHighest, MinGhostLoot, MaxGhostLoot);
                }
                cooldownDays = Mathf.Clamp(cooldownDays, MinCooldownDays, MaxCooldownDays);
                timeOpenDays = Mathf.Clamp(timeOpenDays, MinTimeOpenDays, MaxTimeOpenDays);
                pipeChargePercent = Mathf.Clamp(pipeChargePercent, MinPipeChargePercent, MaxPipeChargePercent);
            }
        }
    }
}
