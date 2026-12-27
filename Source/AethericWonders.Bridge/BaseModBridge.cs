using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using TorannMagic;
using TorannMagic.AetherFlow;
using Verse;

namespace AethericWonders.Bridge
{
    /// <summary>
    /// The only code that uses the base mod's types (specs/001-aether-portal/contracts/bridge.md).
    /// No game logic, nothing saved, no patches.
    ///
    /// A member the base mod has renamed only shows up when the method that uses it is compiled.
    /// So every use sits in its own small method that is never inlined, and is called inside a
    /// try. No field or method signature here names a base mod type.
    /// </summary>
    public sealed class BaseModBridge : IBaseModBridge
    {
        private const BindingFlags Public =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

        private readonly HashSet<BridgeArea> lost = new HashSet<BridgeArea>();

        /// <summary>The defs whose things can suppress aether. Worked out on first use.</summary>
        private List<ThingDef> suppressorDefs;

        public BaseModBridge()
        {
            Check(BridgeArea.Aether, CheckAether);
            Check(BridgeArea.Mana, CheckMana);
            Check(BridgeArea.Suppressors, CheckSuppressors);
            Check(BridgeArea.Elementals, CheckElementals);
            Check(BridgeArea.PumpReadout, CheckPumpReadout);
            // The bridge is made once, when the Defs are loaded and before any altar exists.
            Check(BridgeArea.Aether, AddIntake);
        }

        public bool Available(BridgeArea area) => !lost.Contains(area);

        public bool AetherEnabled
        {
            get
            {
                if (!Available(BridgeArea.Aether))
                {
                    return true;
                }
                try
                {
                    return ReadAetherEnabled();
                }
                catch (Exception ex)
                {
                    Lose(BridgeArea.Aether, ex);
                    return true;
                }
            }
        }

        public bool HasMana(Pawn pawn)
        {
            if (!Available(BridgeArea.Mana))
            {
                return false;
            }
            try
            {
                return ReadHasMana(pawn);
            }
            catch (Exception ex)
            {
                Lose(BridgeArea.Mana, ex);
                return false;
            }
        }

        public float ManaLevel(Pawn pawn)
        {
            if (!Available(BridgeArea.Mana))
            {
                return 0f;
            }
            try
            {
                return ReadManaLevel(pawn);
            }
            catch (Exception ex)
            {
                Lose(BridgeArea.Mana, ex);
                return 0f;
            }
        }

        public float ManaMax(Pawn pawn)
        {
            if (!Available(BridgeArea.Mana))
            {
                return 0f;
            }
            try
            {
                return ReadManaMax(pawn);
            }
            catch (Exception ex)
            {
                Lose(BridgeArea.Mana, ex);
                return 0f;
            }
        }

        public bool TrySpendMana(Pawn pawn, float amount)
        {
            if (!Available(BridgeArea.Mana))
            {
                return false;
            }
            try
            {
                return SpendMana(pawn, amount);
            }
            catch (Exception ex)
            {
                Lose(BridgeArea.Mana, ex);
                return false;
            }
        }

        public bool InActiveSuppressor(Map map, IntVec3 cell)
        {
            if (map == null || !Available(BridgeArea.Suppressors))
            {
                return false;
            }
            try
            {
                if (suppressorDefs == null)
                {
                    suppressorDefs = FindSuppressorDefs();
                }
                foreach (ThingDef def in suppressorDefs)
                {
                    foreach (Thing thing in map.listerThings.ThingsOfDef(def))
                    {
                        if (Suppresses(thing, cell))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Lose(BridgeArea.Suppressors, ex);
                return false;
            }
        }

        public void ReadPumpSteps(Thing altar, Action<ThingDef, float, bool, float> record)
        {
            if (altar?.Map == null || !Available(BridgeArea.PumpReadout))
            {
                return;
            }
            try
            {
                ReadPumps(altar, record);
            }
            catch (Exception ex)
            {
                Lose(BridgeArea.PumpReadout, ex);
            }
        }

        public void PrepareSummoned(Pawn pawn)
        {
            if (!Available(BridgeArea.Elementals))
            {
                return;
            }
            try
            {
                KeepSummoned(pawn);
            }
            catch (Exception ex)
            {
                Lose(BridgeArea.Elementals, ex);
            }
        }

        /// <summary>Lets the altar take aether from the pipes.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddIntake()
        {
            ThingDef altar = DefDatabase<ThingDef>.GetNamed("AW_PortalAltar");
            if (!altar.HasComp(typeof(CompAetherIntake)))
            {
                altar.comps.Add(new CompProperties(typeof(CompAetherIntake)));
            }
        }

        // Calls into the base mod.

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool ReadAetherEnabled() => AetherFlowToggleUtility.IsEnabled;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool ReadHasMana(Pawn pawn)
        {
            CompAbilityUserMagic comp = pawn.GetCompAbilityUserMagic();
            return comp != null && comp.IsMagicUser && comp.Mana != null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float ReadManaLevel(Pawn pawn) =>
            ReadHasMana(pawn) ? pawn.GetCompAbilityUserMagic().Mana.CurLevel : 0f;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float ReadManaMax(Pawn pawn) =>
            ReadHasMana(pawn) ? pawn.GetCompAbilityUserMagic().Mana.MaxLevel : 0f;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool SpendMana(Pawn pawn, float amount)
        {
            if (amount < 0f || !ReadHasMana(pawn))
            {
                return false;
            }
            Need_Mana mana = pawn.GetCompAbilityUserMagic().Mana;
            if (mana.CurLevel < amount)
            {
                return false;
            }
            mana.CurLevel -= amount;
            return true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static List<ThingDef> FindSuppressorDefs() =>
            DefDatabase<ThingDef>.AllDefsListForReading.FindAll(d => d.HasComp(typeof(CompAetherFieldSuppressor)));

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool Suppresses(Thing thing, IntVec3 cell)
        {
            CompAetherFieldSuppressor comp = thing.TryGetComp<CompAetherFieldSuppressor>();
            if (comp == null || !comp.IsActive)
            {
                return false;
            }
            float radius = comp.EffectiveRadius;
            return thing.Position.DistanceToSquared(cell) <= radius * radius;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ReadPumps(Thing altar, Action<ThingDef, float, bool, float> record)
        {
            MapComponent_AetherFlow flow = altar.Map.GetComponent<MapComponent_AetherFlow>();
            if (flow?.Solver == null)
            {
                return;
            }
            AetherPipeNetwork network = flow.GetPipeNetworkFor(altar);
            if (network == null)
            {
                return;
            }
            for (int i = 0; i < network.Pumps.Count; i++)
            {
                CompAetherPump pump = network.Pumps[i];
                // With nothing to take it, a pump vents into the open air instead, at another rate.
                if (pump?.parent != null && network.HasDownstreamConsumers(pump.parent))
                {
                    record(pump.parent.def, pump.LastStepTransferred, pump.IsActive,
                        pump.SampleLocalIntakeDensity(flow.Solver));
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void KeepSummoned(Pawn pawn)
        {
            if (pawn is TMPawnSummoned summoned)
            {
                summoned.validSummoning = true;
                summoned.Temporary = false;
            }
        }

        // Startup checks, one per area: a change in the base mod shows up in the log when the game
        // starts, not in the middle of a trip.

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CheckAether() =>
            RequireProperty(typeof(AetherFlowToggleUtility), "IsEnabled", typeof(bool));

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CheckMana()
        {
            MethodInfo getComp = typeof(TM_Calc).GetMethod("GetCompAbilityUserMagic", Public, null,
                new[] { typeof(ThingWithComps) }, null);
            if (getComp == null || getComp.ReturnType != typeof(CompAbilityUserMagic))
            {
                throw new MissingMethodException(typeof(TM_Calc).FullName, "GetCompAbilityUserMagic");
            }
            RequireProperty(typeof(CompAbilityUserMagic), "IsMagicUser", typeof(bool));
            RequireProperty(typeof(CompAbilityUserMagic), "Mana", typeof(Need_Mana));
            RequireProperty(typeof(Need_Mana), "CurLevel", typeof(float), writable: true);
            RequireProperty(typeof(Need_Mana), "MaxLevel", typeof(float));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CheckSuppressors()
        {
            RequireProperty(typeof(CompAetherFieldSuppressor), "IsActive", typeof(bool));
            RequireProperty(typeof(CompAetherFieldSuppressor), "EffectiveRadius", typeof(float));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CheckElementals()
        {
            FieldInfo valid = typeof(TMPawnSummoned).GetField("validSummoning", Public);
            if (valid == null || valid.FieldType != typeof(bool))
            {
                throw new MissingFieldException(typeof(TMPawnSummoned).FullName, "validSummoning");
            }
            RequireProperty(typeof(TMPawnSummoned), "Temporary", typeof(bool), writable: true);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CheckPumpReadout()
        {
            RequireProperty(typeof(CompAetherPump), "LastStepTransferred", typeof(float));
            RequireProperty(typeof(CompAetherPump), "IsActive", typeof(bool));
            RequireMember(typeof(CompAetherPump), "SampleLocalIntakeDensity");
            RequireMember(typeof(MapComponent_AetherFlow), "Solver");
            RequireMember(typeof(MapComponent_AetherFlow), "GetPipeNetworkFor");
            RequireMember(typeof(AetherPipeNetwork), "Pumps");
            RequireMember(typeof(AetherPipeNetwork), "HasDownstreamConsumers");
        }

        /// <summary>For a member that is only asked to be there under its name.</summary>
        private static void RequireMember(Type type, string name)
        {
            if (type.GetMember(name, Public).Length == 0)
            {
                throw new MissingMemberException(type.FullName, name);
            }
        }

        private static void RequireProperty(Type type, string name, Type propertyType, bool writable = false)
        {
            PropertyInfo property = type.GetProperty(name, Public);
            if (property == null || property.PropertyType != propertyType || property.GetGetMethod() == null
                || (writable && property.GetSetMethod() == null))
            {
                throw new MissingMemberException(type.FullName, name);
            }
        }

        private void Check(BridgeArea area, Action check)
        {
            try
            {
                check();
            }
            catch (Exception ex)
            {
                Lose(area, ex);
            }
        }

        private void Lose(BridgeArea area, Exception ex)
        {
            lost.Add(area);
            LogOnce.Error("bridge:" + area, $"This version of A RimWorld of Magic ({BaseMod.Version}) doesn't fit "
                + $"what the aether portal expects for {area}. That part is off until the game restarts: {ex}");
        }
    }
}
