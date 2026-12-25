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
        }

        public void DoWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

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
            }

            listing.Gap();
            if (listing.ButtonText("AW_SettingDefaults".Translate()))
            {
                ResetToDefaults();
            }
            listing.End();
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

        private static int Slider(Listing_Standard listing, string label, int value, int min, int max, string tooltip) =>
            Mathf.RoundToInt(listing.SliderLabeled(label, value, min, max, SliderLabelShare, tooltip));

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref cooldownDays, "cooldownDays", DefaultCooldownDays);
            Scribe_Values.Look(ref timeOpenDays, "timeOpenDays", DefaultTimeOpenDays);
            Scribe_Values.Look(ref pipeChargePercent, "pipeChargePercent", DefaultPipeChargePercent);
            Scribe_Collections.Look(ref switchedOff, "switchedOffEncounters", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                switchedOff = switchedOff ?? new List<string>();
                cooldownDays = Mathf.Clamp(cooldownDays, MinCooldownDays, MaxCooldownDays);
                timeOpenDays = Mathf.Clamp(timeOpenDays, MinTimeOpenDays, MaxTimeOpenDays);
                pipeChargePercent = Mathf.Clamp(pipeChargePercent, MinPipeChargePercent, MaxPipeChargePercent);
            }
        }
    }
}
