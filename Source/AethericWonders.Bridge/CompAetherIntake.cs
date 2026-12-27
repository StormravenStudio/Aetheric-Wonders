using TorannMagic.AetherFlow;
using Verse;

namespace AethericWonders.Bridge
{
    /// <summary>
    /// The altar's end of the base mod's pipes (specs/001-aether-portal/research.md, R4 and R5).
    /// The base mod's aether system finds it by its interface, joins it to the network of the
    /// conduits and reservoirs that touch the altar, and offers it aether on the main thread. It
    /// holds nothing: everything goes to the altar. Added to the altar's Def in code, so that no
    /// XML names a class of this assembly.
    /// </summary>
    public sealed class CompAetherIntake : ThingComp, IAetherPipeConsumer
    {
        public bool CanAcceptFromPipe => parent is Building_PortalAltar altar && altar.Spawned
            && BaseMod.Bridge.Available(BridgeArea.Aether) && altar.WantsAether;

        /// <summary>Every kind counts the same: slot -1 is pure mana, 0 to 3 are the others.
        /// Returns how much was taken.</summary>
        public float AcceptFluidFromPipe(int impuritySlot, float offeredPipeUnits) =>
            CanAcceptFromPipe
                ? ((Building_PortalAltar)parent).AddCharge(offeredPipeUnits, ChargeSource.Pipes)
                : 0f;
    }
}
