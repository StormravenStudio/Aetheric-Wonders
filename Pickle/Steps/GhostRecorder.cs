using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace AethericWonders.Steps
{
    /// <summary>Writes down, as it happens, what ghosts do and what is done to them: shots,
    /// attacks, where loot was dropped, who left through the portal, and how far the colonists were
    /// when a cloak broke. Patches the game and our own mod only, never the base mod.</summary>
    internal static class GhostRecorder
    {
        private const string HarmonyId = "stormravenstudio.aethericwonders.steps.ghosts";

        internal struct Drop
        {
            public IntVec3 Cell;
            public ThingDef Def;
            public int Count;
        }

        /// <summary>Shooter and target, by ID.</summary>
        public static readonly HashSet<(int, int)> Shots = new HashSet<(int, int)>();

        public static readonly List<string> GhostAttacks = new List<string>();

        public static readonly Dictionary<int, Drop> Drops = new Dictionary<int, Drop>();

        public static readonly HashSet<int> Left = new HashSet<int>();

        /// <summary>By ghost and colonist: the distance when the cloak broke.</summary>
        public static readonly Dictionary<(int, int), float> BreakDistances = new Dictionary<(int, int), float>();

        private static bool patched;

        public static void Start()
        {
            if (patched)
            {
                return;
            }
            var harmony = new Harmony(HarmonyId);
            harmony.Patch(AccessTools.Method(typeof(Verb), "TryCastNextBurstShot"),
                prefix: Method(nameof(Shot)));
            harmony.Patch(AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage)),
                prefix: Method(nameof(Damaged)));
            harmony.Patch(AccessTools.Method(typeof(Pawn_GhostThief), nameof(Pawn_GhostThief.DropLoot)),
                prefix: Method(nameof(Dropping)));
            harmony.Patch(AccessTools.Method(typeof(Pawn_GhostThief), nameof(Pawn_GhostThief.LeaveThroughPortal)),
                prefix: Method(nameof(Leaving)));
            harmony.Patch(AccessTools.Method(typeof(Pawn_GhostThief), nameof(Pawn_GhostThief.BreakCloak)),
                prefix: Method(nameof(Breaking)));
            patched = true;
        }

        public static void Clear()
        {
            Shots.Clear();
            GhostAttacks.Clear();
            Drops.Clear();
            Left.Clear();
            BreakDistances.Clear();
        }

        private static HarmonyMethod Method(string name) => new HarmonyMethod(typeof(GhostRecorder), name);

        private static void Shot(Verb __instance)
        {
            Thing caster = __instance.caster;
            Thing target = __instance.CurrentTarget.Thing;
            if (caster == null)
            {
                return;
            }
            if (caster is Pawn_GhostThief)
            {
                GhostAttacks.Add($"{caster.LabelShort} used {__instance} on {target?.LabelShort}");
            }
            if (target != null)
            {
                Shots.Add((caster.thingIDNumber, target.thingIDNumber));
            }
        }

        private static void Damaged(Thing __instance, DamageInfo dinfo)
        {
            if (dinfo.Instigator is Pawn_GhostThief ghost && __instance != ghost)
            {
                GhostAttacks.Add($"{ghost.LabelShort} damaged {__instance.LabelShort}");
            }
        }

        private static void Dropping(Pawn_GhostThief __instance)
        {
            Thing loot = __instance.Loot;
            if (__instance.Spawned && loot != null)
            {
                Drops[__instance.thingIDNumber] = new Drop
                {
                    Cell = __instance.Position,
                    Def = loot.def,
                    Count = loot.stackCount
                };
            }
        }

        private static void Leaving(Pawn_GhostThief __instance) => Left.Add(__instance.thingIDNumber);

        private static void Breaking(Pawn_GhostThief __instance)
        {
            if (!__instance.Cloaked || !__instance.Spawned)
            {
                return;
            }
            foreach (Pawn pawn in __instance.Map.mapPawns.FreeColonistsSpawned)
            {
                BreakDistances[(__instance.thingIDNumber, pawn.thingIDNumber)] =
                    pawn.Position.DistanceTo(__instance.Position);
            }
        }
    }
}
