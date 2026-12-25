using System;
using HarmonyLib;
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

        private static void ApplyPatches(Harmony harmony)
        {
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(AethericWondersMod).Assembly))
            {
                try
                {
                    // Does nothing for a type without Harmony attributes.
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
