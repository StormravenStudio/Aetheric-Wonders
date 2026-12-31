using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>
    /// The master test save: built by the test code into this mod's Pickle/Fixtures/ when it is
    /// missing or stale, stamped, loaded by every scenario with Pickle's own step, and never saved
    /// over. Nobody makes it by hand.
    /// </summary>
    [PickleSteps]
    public class MasterSaveSteps
    {
        /// <summary>The master passed a trial load in this game session.</summary>
        private static bool trialLoadPassed;

        private sealed class Env
        {
            public string FixturesDir;
            public string Rws;
            public string Stamp;
            public string GameVersion;
            public string Mods;
        }

        [Given("the master test save {string} is up to date", TimeoutSeconds = 900)]
        public async Task UpToDate(PickleContext ctx, string name)
        {
            ctx.Require(name == MasterMap.Name, $"the one master test save is \"{MasterMap.Name}\"");
            // Before any save is loaded: what is selected would be drawn while the map is replaced.
            await OnMain(LetGoOfTheMap);
            Env env = await OnMain(() => Locate(ctx));

            string reason = RebuildReason(env);
            bool built = reason != null;
            if (built)
            {
                await Build(ctx, env, reason);
            }
            if (built || !trialLoadPassed)
            {
                List<string> problems = await TrialLoad(ctx, env);
                if (problems.Count > 0 && !built)
                {
                    await Build(ctx, env, "the trial load failed:\n" + string.Join("\n", problems.Take(20)));
                    problems = await TrialLoad(ctx, env);
                }
                ctx.Require(problems.Count == 0, "the master test save does not load cleanly:\n" + string.Join("\n", problems.Take(20)));
                trialLoadPassed = true;
            }

            // Watches the load that follows; closed by "the loaded map matches ...".
            await OnMain(LogCapture.Start);
        }

        [Given("the loaded map matches the master test map definition", TimeoutSeconds = 120)]
        public Task MapMatches(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(LogCapture.IsCapturing, "run 'the master test save ... is up to date' before loading it");
                List<string> failing = LogCapture.Stop();
                ctx.Require(failing.Count == 0, "loading the master test save logged:\n" + string.Join("\n", failing.Take(20)));
                RequireMap(ctx);
                MasterBuild.QuietTheGame();
                List<string> problems = MasterBuild.CheckMap(Find.CurrentMap);
                ctx.Require(problems.Count == 0, "the loaded map does not match the definition:\n" + string.Join("\n", problems));
            });
        }

        [Then("the master test save {string} was not changed")]
        public async Task NotChanged(PickleContext ctx, string name)
        {
            ctx.Require(name == MasterMap.Name, $"the one master test save is \"{MasterMap.Name}\"");
            Env env = await OnMain(() => Locate(ctx));
            ctx.Assert(File.Exists(env.Rws) && File.Exists(env.Stamp), "the master test save or its stamp is gone");
            ctx.Assert(MasterMap.FileSha256(env.Rws) == MasterStamp.Read(env.Stamp).RwsSha256, "the master test save was changed");
        }

        [When("I save and reload the game", TimeoutSeconds = 400)]
        public async Task SaveAndReload(PickleContext ctx)
        {
            Env env = await OnMain(() => Locate(ctx));
            string saveName = MasterMap.ScenarioSavePrefix + "reload-" + Guid.NewGuid().ToString("N");
            string path = await OnMain(() =>
            {
                RequireMap(ctx);
                return GenFilePaths.FilePathForSavedGame(saveName);
            });
            ctx.Require(!path.StartsWith(env.FixturesDir, StringComparison.OrdinalIgnoreCase) && !File.Exists(path),
                "refusing to save to " + path);
            try
            {
                await OnMain(() => GameDataSaveLoader.SaveGame(saveName));
                await FinishLongEvents(ctx);
                ctx.Require(File.Exists(path), "the game did not write " + path);
                await LoadAndCheck(ctx, saveName);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>A copy of the master as a colony that never had this mod would have saved it.</summary>
        [When("I load a copy of the master test save {string} with every trace of Aetheric Wonders removed", TimeoutSeconds = 600)]
        public async Task LoadStripped(PickleContext ctx, string name)
        {
            ctx.Require(name == MasterMap.Name, $"the one master test save is \"{MasterMap.Name}\"");
            Env env = await OnMain(() => Locate(ctx));
            string saveName = MasterMap.ScenarioSavePrefix + "stripped-" + Guid.NewGuid().ToString("N");
            string path = await OnMain(() => GenFilePaths.FilePathForSavedGame(saveName));
            Strip(ctx, env.Rws, path);
            try
            {
                await LoadAndCheck(ctx, saveName);
            }
            finally
            {
                File.Delete(path);
            }
        }

        private static void Strip(PickleContext ctx, string source, string target)
        {
            XDocument doc = XDocument.Load(source);

            List<XElement> components = doc.Descendants("li")
                .Where(e => ((string)e.Attribute("Class"))?.StartsWith("AethericWonders.", StringComparison.Ordinal) == true)
                .ToList();
            ctx.Require(components.Count > 0, "the save holds no game component of this mod");
            components.ForEach(e => e.Remove());

            XElement meta = doc.Root.Element("meta");
            List<XElement> ids = meta.Element("modIds").Elements("li").ToList();
            int index = ids.FindIndex(e => string.Equals(e.Value, MasterMap.PackageId, StringComparison.OrdinalIgnoreCase));
            ctx.Require(index >= 0, "the save's mod list does not hold this mod");
            foreach (string list in new[] { "modIds", "modSteamIds", "modNames" })
            {
                meta.Element(list).Elements("li").ElementAt(index).Remove();
            }

            doc.Descendants("li").Where(e => !e.HasElements && e.Value.StartsWith("AW_", StringComparison.Ordinal))
                .ToList().ForEach(e => e.Remove());

            string text = doc.ToString();
            foreach (string trace in new[] { "AethericWonders", "aethericwonders", "AW_" })
            {
                ctx.Require(!text.Contains(trace), $"the stripped save still holds \"{trace}\"");
            }
            doc.Save(target);
        }

        private static async Task LoadAndCheck(PickleContext ctx, string saveName)
        {
            await OnMain(LogCapture.Start);
            string problem;
            List<string> failing;
            try
            {
                problem = await Load(ctx, saveName);
            }
            finally
            {
                failing = await OnMain(LogCapture.Stop);
            }
            ctx.Require(problem == null, problem);
            ctx.Assert(failing.Count == 0, "the load logged:\n" + string.Join("\n", failing.Take(20)));
            await OnMain(MasterBuild.QuietTheGame);
        }

        /// <summary>Loads a save from the game's save list. Null when it is playing.</summary>
        private static async Task<string> Load(PickleContext ctx, string saveName)
        {
            Game before = await OnMain(() =>
            {
                Game game = Current.Game;
                LetGoOfTheMap();
                GameDataSaveLoader.LoadGame(saveName);
                return game;
            });
            bool settled = await PollUntil(ctx, () => !LongEventHandler.AnyEventNowOrWaiting
                && ((Current.ProgramState == ProgramState.Entry && Current.Game == null)
                    || (Current.ProgramState == ProgramState.Playing && Current.Game != null
                        && !ReferenceEquals(Current.Game, before) && Find.CurrentMap != null)), 300, 10);
            if (!settled || !await OnMain(() => Current.ProgramState == ProgramState.Playing))
            {
                return $"the save \"{saveName}\" did not load";
            }
            await ctx.WaitFrames(10);
            return null;
        }

        private static string RebuildReason(Env env)
        {
            if (!File.Exists(env.Rws) || !File.Exists(env.Stamp))
            {
                return "the master save or its stamp is missing";
            }
            MasterStamp stamp = MasterStamp.Read(env.Stamp);
            if (stamp.Fingerprint != MasterMap.Fingerprint)
            {
                return "the definition changed";
            }
            if (stamp.RwsSha256 != MasterMap.FileSha256(env.Rws))
            {
                return "the master was changed after it was built";
            }
            if (stamp.GameVersion != env.GameVersion)
            {
                return "the game version changed";
            }
            return string.Equals(stamp.Mods, env.Mods, StringComparison.OrdinalIgnoreCase) ? null : "the mod list changed";
        }

        private static async Task Build(PickleContext ctx, Env env, string reason)
        {
            Directory.CreateDirectory(env.FixturesDir);
            // No valid stamp while a build is under way: a build that dies half-way is redone.
            File.Delete(env.Stamp);
            await OnMain(() => Log.Message($"[Aetheric Wonders tests] building the master test save: {reason}"));
            await MasterBuild.Build(ctx);

            string buildName = MasterMap.BuildSaveName + "-" + Guid.NewGuid().ToString("N");
            string path = await OnMain(() => GenFilePaths.FilePathForSavedGame(buildName));
            await OnMain(() => GameDataSaveLoader.SaveGame(buildName));
            await FinishLongEvents(ctx);
            ctx.Require(File.Exists(path), "building the master: the game did not write " + path);
            File.Copy(path, env.Rws, true);
            File.Delete(path);

            new MasterStamp
            {
                Fingerprint = MasterMap.Fingerprint,
                RwsSha256 = MasterMap.FileSha256(env.Rws),
                GameVersion = env.GameVersion,
                Mods = env.Mods,
            }.Write(env.Stamp);
            ctx.Attach("master-build", $"reason: {reason}\nsaved to {env.Rws}");
        }

        /// <summary>Loads a copy the way Pickle loads a fixture, and returns what is wrong.</summary>
        private static async Task<List<string>> TrialLoad(PickleContext ctx, Env env)
        {
            string path = await OnMain(() => GenFilePaths.FilePathForSavedGame(MasterMap.TrialSaveName));
            File.Copy(env.Rws, path, true);
            var problems = new List<string>();
            try
            {
                await OnMain(LogCapture.Start);
                string problem;
                try
                {
                    problem = await Load(ctx, MasterMap.TrialSaveName);
                }
                finally
                {
                    problems.AddRange(await OnMain(LogCapture.Stop));
                }
                if (problem != null)
                {
                    problems.Add(problem);
                }
                else
                {
                    problems.AddRange(await OnMain(() =>
                    {
                        MasterBuild.QuietTheGame();
                        return MasterBuild.CheckMap(Find.CurrentMap);
                    }));
                }
            }
            finally
            {
                File.Delete(path);
            }
            return problems;
        }

        private static Env Locate(PickleContext ctx)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
                string.Equals(m.PackageId, MasterMap.PackageId, StringComparison.OrdinalIgnoreCase));
            ctx.Require(mod != null, $"the mod {MasterMap.PackageId} is not running");
            string dir = Path.Combine(mod.RootDir, "Pickle", "Fixtures");
            return new Env
            {
                FixturesDir = dir,
                Rws = Path.Combine(dir, MasterMap.Name + ".rws"),
                Stamp = Path.Combine(dir, MasterMap.Name + ".fingerprint.txt"),
                GameVersion = VersionControl.CurrentVersionStringWithRev,
                Mods = string.Join(";", LoadedModManager.RunningModsListForReading.Select(m => m.PackageId)),
            };
        }
    }
}
