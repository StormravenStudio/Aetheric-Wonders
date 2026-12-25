using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>The mod options (specs/001-aether-portal/data-model.md, Mod settings).</summary>
    public class AethericWondersSettings : ModSettings
    {
        public const int DefaultCooldownDays = 5;
        public const int MinCooldownDays = 1;
        public const int MaxCooldownDays = 20;

        public const int DefaultTimeOpenDays = 3;
        public const int MinTimeOpenDays = 1;
        public const int MaxTimeOpenDays = 10;

        /// <summary>How long a full charge takes at the flow the numbers are set for.</summary>
        public int cooldownDays = DefaultCooldownDays;

        /// <summary>How long a portal stays open. Read when a portal opens.</summary>
        public int timeOpenDays = DefaultTimeOpenDays;

        /// <summary>The encounters that are switched off, by defName. Every other one is on, a new
        /// one too.</summary>
        private List<string> switchedOff = new List<string>();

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
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref cooldownDays, "cooldownDays", DefaultCooldownDays);
            Scribe_Values.Look(ref timeOpenDays, "timeOpenDays", DefaultTimeOpenDays);
            Scribe_Collections.Look(ref switchedOff, "switchedOffEncounters", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                switchedOff = switchedOff ?? new List<string>();
                cooldownDays = Mathf.Clamp(cooldownDays, MinCooldownDays, MaxCooldownDays);
                timeOpenDays = Mathf.Clamp(timeOpenDays, MinTimeOpenDays, MaxTimeOpenDays);
            }
        }
    }
}
