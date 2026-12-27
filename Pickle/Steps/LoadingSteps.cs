using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using Verse;

namespace AethericWonders.Steps
{
    /// <summary>Steps of loads-cleanly.feature. They need no save.</summary>
    [PickleSteps]
    public class LoadingSteps
    {
        private static readonly string[] BaseModPackageIds =
        {
            "Torann.ARimworldOfMagic", "zal.jecsliterwom", "huginn.rwom.core"
        };

        [Then("no Harmony patch of Aetheric Wonders is on a method of the base mod or the mods it needs")]
        public Task NoPatchOnTheBaseMod(PickleContext ctx)
        {
            return Harness.OnMain(() =>
            {
                var theirs = new HashSet<Assembly>();
                foreach (string packageId in BaseModPackageIds)
                {
                    ModContentPack mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
                        string.Equals(m.PackageIdPlayerFacing, packageId, StringComparison.OrdinalIgnoreCase));
                    ctx.Require(mod != null && mod.assemblies.loadedAssemblies.Count > 0,
                        $"mod {packageId} is not running or has no assembly");
                    theirs.UnionWith(mod.assemblies.loadedAssemblies);
                }

                var found = new List<string>();
                foreach (MethodBase method in Harmony.GetAllPatchedMethods())
                {
                    Type type = method.DeclaringType;
                    if (type == null || !theirs.Contains(type.Assembly))
                    {
                        continue;
                    }
                    Patches info = Harmony.GetPatchInfo(method);
                    if (info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers).Any(IsOurs))
                    {
                        found.Add(type.FullName + "." + method.Name);
                    }
                }
                ctx.Assert(found.Count == 0, "patched by Aetheric Wonders: " + string.Join(", ", found));
            });
        }

        /// <summary>The base mod's own errors about its two speech sounds, logged without Ideology.</summary>
        private static readonly string[] AllowedWithoutIdeology =
        {
            "TM_Speech_Ideoligious_Male SubSound TM_Speech_Ideoligious_Male_0 has no resolvedGrains.",
            "TM_Speech_Ideoligious_Female SubSound TM_Speech_Ideoligious_Female_0 has no resolvedGrains."
        };

        /// <summary>The base mod's own config error on one of its Defs, logged with or without Ideology.</summary>
        private const string ConduitConfigError =
            "Config error in TM_AetherConduit_Neolithic_Hidden: madeFromStuff but has a defined constructEffect (which will always be overridden by stuff's construct animation).";

        [Then("no errors were logged while the game started, except the base mod's known ones")]
        public Task NoStartupErrorsButTheKnownOnes(PickleContext ctx)
        {
            return Harness.OnMain(() =>
            {
                if (!TryReadBootErrors(out List<string> errors, out int total, out string problem))
                {
                    ctx.Assert(false, "cannot read Pickle's startup errors: " + problem);
                    return;
                }

                // Listed twice: at most two copies are allowed.
                var allowed = new List<string> { ConduitConfigError, ConduitConfigError };
                if (!ModsConfig.IdeologyActive)
                {
                    allowed.AddRange(AllowedWithoutIdeology);
                }

                // Remove takes one entry per error, so a copy beyond those listed is disallowed.
                List<string> disallowed = errors.Where(e => !allowed.Remove(e)).ToList();

                // A total above the number held means there are errors nobody can check.
                ctx.Assert(disallowed.Count == 0 && total <= errors.Count,
                    $"startup errors: {total} in total, {errors.Count} held, {disallowed.Count} not allowed: "
                    + string.Join(" | ", disallowed));
            });
        }

        /// <summary>
        /// The data behind Pickle's own startup-error step, LogWatch.BootErrors and BootErrorTotal,
        /// read by reflection. False when any of it is missing or has an unexpected shape.
        /// </summary>
        private static bool TryReadBootErrors(out List<string> errors, out int total, out string problem)
        {
            errors = new List<string>();
            total = 0;
            Type logWatch = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("RimWorks.Pickle", StringComparison.Ordinal))
                .SelectMany(a => AccessTools.GetTypesFromAssembly(a))
                .FirstOrDefault(t => t.Name == "LogWatch");
            if (logWatch == null)
            {
                problem = "no LogWatch type in Pickle's assemblies";
                return false;
            }
            if (!(ReadStatic(logWatch, "BootErrors") is IEnumerable held) || held is string)
            {
                problem = logWatch.FullName + ".BootErrors is not a readable static collection";
                return false;
            }
            if (!(ReadStatic(logWatch, "BootErrorTotal") is int count))
            {
                problem = logWatch.FullName + ".BootErrorTotal is not a readable static int";
                return false;
            }
            total = count;

            foreach (object entry in held)
            {
                string text = entry as string;
                int times = 1;
                if (entry is LogMessage message)
                {
                    text = message.text;
                    times = message.repeats;
                }
                else if (text == null && entry != null)
                {
                    text = (ReadMember(entry.GetType(), entry, "text")
                        ?? ReadMember(entry.GetType(), entry, "Text")) as string;
                }
                if (text == null)
                {
                    problem = "no message text in a BootErrors entry of type " + (entry?.GetType().FullName ?? "null");
                    return false;
                }
                errors.AddRange(Enumerable.Repeat(text, times));
            }
            problem = null;
            return true;
        }

        private static object ReadStatic(Type type, string name)
        {
            return ReadMember(type, null, name);
        }

        /// <summary>A field or property of any visibility; null when there is none to read.</summary>
        private static object ReadMember(Type type, object instance, string name)
        {
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags flags = Any | (instance == null ? BindingFlags.Static : BindingFlags.Instance);
            FieldInfo field = type.GetField(name, flags);
            if (field != null)
            {
                return field.GetValue(instance);
            }
            return type.GetProperty(name, flags)?.GetValue(instance);
        }

        /// <summary>By the Harmony id, or by the assembly the patch comes from.</summary>
        private static bool IsOurs(Patch patch)
        {
            if (patch.owner == AethericWondersMod.HarmonyId)
            {
                return true;
            }
            string assembly = patch.PatchMethod?.DeclaringType?.Assembly.GetName().Name;
            return assembly == "AethericWonders" || assembly == "AethericWonders.Bridge";
        }
    }
}
