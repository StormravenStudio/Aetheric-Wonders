using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>Dev mode shortcuts for bringing something through an open portal.</summary>
    internal static class DebugActions_Encounters
    {
        private const string Category = "Aetheric Wonders";

        [DebugAction(Category, "Encounter: at the colony", allowedGameStates = AllowedGameStates.Playing)]
        private static void AtHome()
        {
            Choose(EncounterEnd.Home);
        }

        [DebugAction(Category, "Encounter: on the far side", allowedGameStates = AllowedGameStates.Playing)]
        private static void Away()
        {
            Choose(EncounterEnd.Away);
        }

        /// <summary>Starts one whatever the odds and the options say.</summary>
        private static void Choose(EncounterEnd end)
        {
            if (GameComponent_Portal.Instance?.Trip == null)
            {
                Messages.Message("No aether portal is open.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            var options = new List<FloatMenuOption>();
            foreach (EncounterDef def in DefDatabase<EncounterDef>.AllDefsListForReading)
            {
                options.Add(new FloatMenuOption(def.LabelCap, () =>
                {
                    if (EncounterScheduler.Force(def, end) == null)
                    {
                        Messages.Message("Nothing came through.", MessageTypeDefOf.RejectInput, historical: false);
                    }
                }));
            }
            if (options.Count > 0)
            {
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }
    }
}
