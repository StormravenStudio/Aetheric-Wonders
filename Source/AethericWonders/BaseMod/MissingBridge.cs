using System;
using Verse;

namespace AethericWonders
{
    /// <summary>Stands in when the bridge assembly isn't there or couldn't be loaded: every area
    /// is unavailable.</summary>
    public sealed class MissingBridge : IBaseModBridge
    {
        public bool Available(BridgeArea area) => false;

        public bool AetherEnabled => false;

        public bool HasMana(Pawn pawn) => false;

        public float ManaLevel(Pawn pawn) => 0f;

        public float ManaMax(Pawn pawn) => 0f;

        public bool TrySpendMana(Pawn pawn, float amount) => false;

        public bool InActiveSuppressor(Map map, IntVec3 cell) => false;

        public void ReadPumpSteps(Thing altar, Action<ThingDef, float, bool, float> record)
        {
        }

        public void PrepareSummoned(Pawn pawn)
        {
        }
    }
}
