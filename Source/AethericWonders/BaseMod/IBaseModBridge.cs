using System;
using Verse;

namespace AethericWonders
{
    /// <summary>A part of the base mod we use. Each one can be lost by itself.</summary>
    public enum BridgeArea
    {
        Aether,
        Mana,
        Suppressors,
        Elementals,
        PumpReadout
    }

    /// <summary>Everything this mod asks of the base mod (specs/001-aether-portal/contracts/bridge.md).
    /// No call throws. In an area that isn't available, calls answer "no" or zero and change
    /// nothing, except <see cref="AetherEnabled"/>.</summary>
    public interface IBaseModBridge
    {
        bool Available(BridgeArea area);

        /// <summary>Whether the base mod's aether system is switched on. True if only the aether
        /// area is lost, so that mages and psycasters can still work.</summary>
        bool AetherEnabled { get; }

        bool HasMana(Pawn pawn);

        float ManaLevel(Pawn pawn);

        float ManaMax(Pawn pawn);

        /// <summary>Spends the whole amount, or nothing if the pawn hasn't that much.</summary>
        bool TrySpendMana(Pawn pawn, float amount);

        bool InActiveSuppressor(Map map, IntVec3 cell);

        /// <summary>Hands over the last step of every pump that is feeding the altar's pipes: the
        /// pump's def, what it moved, whether it is on, and the air's density where it takes from.</summary>
        void ReadPumpSteps(Thing altar, Action<ThingDef, float, bool, float> record);

        /// <summary>Makes a freshly generated creature of the base mod stay, as its own rift does.</summary>
        void PrepareSummoned(Pawn pawn);
    }
}
