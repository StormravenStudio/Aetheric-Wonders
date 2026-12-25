using System;
using Verse;

namespace AethericWonders
{
    /// <summary>The way to the base mod. The bridge is a second assembly that this one doesn't
    /// reference, so it is found by name once the game has loaded: if the game had to drop it, the
    /// rest of the mod carries on with <see cref="MissingBridge"/>.</summary>
    [StaticConstructorOnStartup]
    public static class BaseMod
    {
        public const string PackageId = "Torann.ARimworldOfMagic";

        private const string BridgeTypeName = "AethericWonders.Bridge.BaseModBridge";

        private static IBaseModBridge bridge = new MissingBridge();

        static BaseMod()
        {
            Bridge = Load();
        }

        /// <summary>Never null. The tests replace it to act out a broken link.</summary>
        public static IBaseModBridge Bridge
        {
            get => bridge;
            set => bridge = value ?? new MissingBridge();
        }

        /// <summary>False if the whole bridge is missing, whatever its single areas say.</summary>
        public static bool Linked => !(bridge is MissingBridge);

        /// <summary>The installed version of the base mod, for log messages.</summary>
        public static string Version
        {
            get
            {
                string version = ModLister.GetActiveModWithIdentifier(PackageId, ignorePostfix: true)?.ModVersion;
                return string.IsNullOrEmpty(version) ? "unknown" : version;
            }
        }

        private static IBaseModBridge Load()
        {
            try
            {
                Type type = GenTypes.GetTypeInAnyAssembly(BridgeTypeName);
                if (type != null)
                {
                    return (IBaseModBridge)Activator.CreateInstance(type);
                }
                LogOnce.Warning("bridge", $"The link to A RimWorld of Magic (version {Version}) is missing. "
                    + "The aether portal can't be charged or opened.");
            }
            catch (Exception ex)
            {
                LogOnce.Error("bridge", $"Could not link to A RimWorld of Magic (version {Version}). "
                    + $"The aether portal can't be charged or opened: {ex}");
            }
            return new MissingBridge();
        }
    }
}
