using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace AethericWonders.Steps
{
    /// <summary>Making test pawns, and keeping magic out of them. Main thread only.</summary>
    internal static class TestPawns
    {
        private const string BaseModPackageId = "Torann.ARimworldOfMagic";

        /// <summary>A healthy person who can do every kind of work, with no magic class and no
        /// psylink (the base mod and the game can give them at random).</summary>
        public static Pawn Person(PawnKindDef kind, Faction faction,
            DevelopmentalStage stage = DevelopmentalStage.Adult, float age = 30f)
        {
            Pawn pawn = null;
            for (int i = 0; i < 100; i++)
            {
                pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction,
                    forceGenerateNewPawn: true, canGeneratePawnRelations: false, allowAddictions: false,
                    mustBeCapableOfViolence: stage == DevelopmentalStage.Adult,
                    // A baby is always downed, and the generator has to be told that is fine.
                    allowDowned: stage == DevelopmentalStage.Baby,
                    fixedBiologicalAge: age, fixedChronologicalAge: age, developmentalStages: stage));
                RemoveMagic(pawn);
                if (stage != DevelopmentalStage.Adult
                    || (pawn.CombinedDisabledWorkTags == WorkTags.None
                        && !pawn.health.hediffSet.hediffs.Any(h => h.def.isBad)))
                {
                    break;
                }
            }
            return pawn;
        }

        public static void RemoveMagic(Pawn pawn)
        {
            // The base mod's class progression outranks traits: left in place, it keeps a mage a
            // mage, or keeps a pawn from ever becoming one.
            ThingComp progression = CompNamed(pawn, "CompClassProgression");
            if (progression != null)
            {
                AccessTools.Field(progression.GetType(), "state").SetValue(progression, null);
            }
            if (pawn.story?.traits != null)
            {
                foreach (Trait trait in pawn.story.traits.allTraits.Where(t => IsFromBaseMod(t.def)).ToList())
                {
                    pawn.story.traits.RemoveTrait(trait);
                }
            }
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs
                         .Where(h => IsFromBaseMod(h.def) || h.def == HediffDefOf.PsychicAmplifier).ToList())
            {
                pawn.health.RemoveHediff(hediff);
            }
            // The magic comp remembers its first answer to "is this a mage".
            ThingComp magic = CompNamed(pawn, "CompAbilityUserMagic");
            if (magic != null)
            {
                Traverse.Create(magic).Field("initializedIsMagicUser").SetValue(false);
                Traverse.Create(magic).Field("TickConditionsMet").SetValue(false);
            }
        }

        public static ThingComp CompNamed(Thing thing, string typeName)
        {
            return (thing as ThingWithComps)?.AllComps.FirstOrDefault(c => c.GetType().Name == typeName);
        }

        /// <summary>Fed, rested and in a good mood.</summary>
        public static void FillNeeds(Pawn pawn)
        {
            if (pawn.needs == null)
            {
                return;
            }
            foreach (Need need in pawn.needs.AllNeeds)
            {
                need.CurLevel = need.MaxLevel;
            }
        }

        private static bool IsFromBaseMod(Def def)
        {
            return string.Equals(def.modContentPack?.PackageId, BaseModPackageId, System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Switches the base mod's aether system on or off, as its own option does.</summary>
        public static void SetAether(bool on)
        {
            System.Type settings = AccessTools.TypeByName("TorannMagic.ModOptions.Settings");
            object instance = AccessTools.Field(settings, "Instance").GetValue(null);
            AccessTools.Field(settings, "enableAetherFlow").SetValue(instance, on);
            // Its one parameter is optional, which reflection does not fill in.
            AccessTools.Method(AccessTools.TypeByName("TorannMagic.AetherFlow.AetherFlowToggleUtility"),
                "NotifySettingSyncIfNeeded").Invoke(null, new object[] { false });
        }
    }
}
