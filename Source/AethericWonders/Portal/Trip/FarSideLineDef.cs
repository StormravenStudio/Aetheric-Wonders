using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>A short line about the far side for the opening message. The description is the
    /// line.</summary>
    public class FarSideLineDef : Def
    {
        /// <summary>The kinds of land it fits, by defName, so that naming one from a DLC or mod that
        /// isn't there does no harm. Empty for any land.</summary>
        public List<string> biomes = new List<string>();

        /// <summary>It fits from this temperature, in degrees Celsius.</summary>
        public float minTemperature = -1000f;

        /// <summary>It fits below this temperature, in degrees Celsius.</summary>
        public float maxTemperature = 1000f;

        public bool FitsLand(BiomeDef biome) => biomes.Count == 0 || biomes.Contains(biome.defName);

        public bool FitsTemperature(float degrees) => degrees >= minTemperature && degrees < maxTemperature;

        /// <summary>The lines that fit this land at this temperature.</summary>
        public static IEnumerable<FarSideLineDef> Fitting(BiomeDef biome, float degrees)
        {
            return DefDatabase<FarSideLineDef>.AllDefsListForReading
                .Where(line => line.FitsLand(biome) && line.FitsTemperature(degrees));
        }
    }
}
