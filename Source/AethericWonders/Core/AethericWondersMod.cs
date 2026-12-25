using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>Mod entry point: one Harmony instance, and every patch class of this assembly
    /// applied by itself, so that one that no longer fits can't take the others with it.</summary>
    public class AethericWondersMod : Mod
    {
        public const string HarmonyId = "stormravenstudio.aethericwonders";

        public static AethericWondersSettings Settings { get; private set; }

        public AethericWondersMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<AethericWondersSettings>();
            ApplyPatches(new Harmony(HarmonyId));
        }

        public override string SettingsCategory() => "AW_SettingsCategory".Translate();

        public override void DoSettingsWindowContents(Rect inRect) => Settings.DoWindowContents(inRect);

        private static void ApplyPatches(Harmony harmony)
        {
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(AethericWondersMod).Assembly))
            {
                // Only patch classes: Harmony would take a method named Cleanup, Prepare or
                // TargetMethod on any other type for a part of a patch.
                if (!type.IsDefined(typeof(HarmonyPatch), false))
                {
                    continue;
                }
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    LogOnce.Error("patch:" + type.FullName, $"Could not apply the patch {type.Name}: {ex}");
                }
            }
        }
    }
}
