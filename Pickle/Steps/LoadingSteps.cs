using System;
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
