using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace AethericWonders.Steps
{
    /// <summary>
    /// The definition of the master test map (specs/001-aether-portal/test-plan.md, Test map). The
    /// build reads its values from here, and the stamp keeps the hash of <see cref="CanonicalText"/>.
    /// Bump <see cref="DefinitionVersion"/> when the build code changes in a way these values don't
    /// show. Nothing here touches the game.
    /// </summary>
    internal static class MasterMap
    {
        public const string Name = "aw-colony";
        public const int DefinitionVersion = 1;
        public const string PackageId = "stormravenstudio.aethericwonders";

        public const int WorldSeed = 20261224;
        public const float PlanetCoverage = 0.3f;
        public const int MapSize = 200;

        /// <summary>The build runs at least to this tick: the alert list stays empty before 600.</summary>
        public const int MinTick = 1000;

        public const int PenMin = 10, PenMax = 30;
        public const int FieldMinX = 60, FieldMinZ = 60, FieldMaxX = 160, FieldMaxZ = 140;
        public const string FieldTerrain = "Concrete";

        public static readonly string[] UnfinishedResearch = { "TM_MagicCircle", "TM_ManaStorage" };

        public const string BuildSaveName = "AethericWondersTests-master-build";
        public const string TrialSaveName = "AethericWondersTests-master-trial";
        public const string ScenarioSavePrefix = "AethericWondersTests-";

        public static string WorldSeedString => WorldSeed.ToString(CultureInfo.InvariantCulture);

        public static string CanonicalText => string.Join("\n",
            "name=" + Name,
            "definitionVersion=" + DefinitionVersion,
            "worldSeed=" + WorldSeed,
            "planetCoverage=" + PlanetCoverage.ToString(CultureInfo.InvariantCulture),
            "homeTile=first temperate forest tile, flat or small hills, not coastal, settleable, with caravan routes to 3 biomes",
            "mapSize=" + MapSize,
            "season=Summer",
            "start=quick test (Crashlanded), run until landed and to tick " + MinTick,
            "storyteller=no incidents",
            $"field=({FieldMinX},{FieldMinZ})-({FieldMaxX},{FieldMaxZ}) {FieldTerrain}, unroofed, unfogged, empty",
            $"pen=({PenMin},{PenMin})-({PenMax},{PenMax}) cleared, every starting colonist drafted in it",
            "colonists=no magic class, no psylink",
            "otherPawns=none",
            "items=none on the map",
            "aether=on",
            "research=unfinished " + string.Join(",", UnfinishedResearch),
            "paused=true",
            string.Empty);

        public static string Fingerprint =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(CanonicalText))).ToLowerInvariant();

        public static string FileSha256(string path)
        {
            using FileStream stream = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }
    }

    /// <summary>The stamp next to the master save, written last in a build.</summary>
    internal sealed class MasterStamp
    {
        public string Fingerprint;
        public string RwsSha256;
        public string GameVersion;
        public string Mods;

        public static MasterStamp Read(string path)
        {
            Dictionary<string, string> values = File.ReadAllLines(path)
                .Select(l => l.Split('=', 2))
                .Where(p => p.Length == 2)
                .GroupBy(p => p[0])
                .ToDictionary(g => g.Key, g => g.First()[1]);
            values.TryGetValue("fingerprint", out string fingerprint);
            values.TryGetValue("rwsSha256", out string hash);
            values.TryGetValue("gameVersion", out string version);
            values.TryGetValue("mods", out string mods);
            return new MasterStamp { Fingerprint = fingerprint, RwsSha256 = hash, GameVersion = version, Mods = mods };
        }

        public void Write(string path)
        {
            File.WriteAllText(path,
                "# Master test save stamp, written by the test steps after each build.\n"
                + "fingerprint=" + Fingerprint + "\n"
                + "rwsSha256=" + RwsSha256 + "\n"
                + "gameVersion=" + GameVersion + "\n"
                + "mods=" + Mods + "\n",
                new UTF8Encoding(false));
        }
    }
}
