using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace AethericWonders.Steps
{
    /// <summary>Writes down, as it happens, what ghosts do and what is done to them: shots,
    /// attacks, where loot was dropped, who left through the portal, and which colonists stood next
    /// to a ghost and when. Patches the game and our own mod only, never the base mod.</summary>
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

        /// <summary>By ghost: the tick its cloak broke.</summary>
        public static readonly Dictionary<int, int> BreakTicks = new Dictionary<int, int>();

        /// <summary>By ghost: the cell it was on when its cloak broke.</summary>
        public static readonly Dictionary<int, IntVec3> BreakCells = new Dictionary<int, IntVec3>();

        /// <summary>By ghost: the first time since its cloak broke that it moved more than one cell
        /// in a tick.</summary>
        public static readonly Dictionary<int, string> Jumps = new Dictionary<int, string>();

        /// <summary>By ghost with a broken cloak: where it was after the last tick.</summary>
        private static readonly Dictionary<int, IntVec3> LastCells = new Dictionary<int, IntVec3>();

        /// <summary>Ghost and colonist who were touching when the cloak broke.</summary>
        public static readonly HashSet<(int, int)> TouchingAtBreak = new HashSet<(int, int)>();

        /// <summary>By ghost and colonist: the first tick after which they were touching.</summary>
        public static readonly Dictionary<(int, int), int> FirstTouch = new Dictionary<(int, int), int>();

        /// <summary>By ghost: every cell it was on after a tick.</summary>
        public static readonly Dictionary<int, HashSet<IntVec3>> Cells = new Dictionary<int, HashSet<IntVec3>>();

        /// <summary>By ghost: the first time it was inside something solid with its cloak
        /// broken.</summary>
        public static readonly Dictionary<int, string> InSolid = new Dictionary<int, string>();

        /// <summary>Where a door was open after a tick.</summary>
        public static readonly HashSet<IntVec3> OpenedDoors = new HashSet<IntVec3>();

        /// <summary>Ghosts whose cloak a grenade or suppressor broke, which may happen between two
        /// of their own ticks.</summary>
        private static readonly HashSet<int> Silenced = new HashSet<int>();

        /// <summary>By ghost: what happened when its cloak broke, in one line.</summary>
        private static readonly Dictionary<int, string> BreakStories = new Dictionary<int, string>();

        /// <summary>By ghost: the latest changes of its cell, the door there and its stun, and
        /// the doors opened on it.</summary>
        private static readonly Dictionary<int, List<string>> Changes = new Dictionary<int, List<string>>();

        /// <summary>By ghost: its cell, door and stun after the last tick.</summary>
        private static readonly Dictionary<int, string> LastStates = new Dictionary<int, string>();

        private const int MostChanges = 12;

        private static int silencing;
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
            // The ways a grenade or suppressor breaks a cloak. An aether wall is none of them.
            foreach (MethodBase way in new MethodBase[]
            {
                AccessTools.Method(typeof(CloakBreaking), nameof(CloakBreaking.FromExplosion)),
                AccessTools.Method(typeof(CloakBreaking), nameof(CloakBreaking.CheckSuppressors)),
                AccessTools.Method(typeof(CompGhostThief), nameof(CompGhostThief.PostPreApplyDamage))
            })
            {
                harmony.Patch(way, prefix: Method(nameof(Silencing)), finalizer: Method(nameof(SilencingDone)));
            }
            // Only for the diagnosis, so it may be missing.
            MethodInfo opening = AccessTools.Method(typeof(Building_Door), "DoorOpen");
            if (opening != null)
            {
                harmony.Patch(opening, prefix: Method(nameof(Opening)));
            }
            patched = true;
        }

        public static void Clear()
        {
            Shots.Clear();
            GhostAttacks.Clear();
            Drops.Clear();
            Left.Clear();
            BreakTicks.Clear();
            BreakCells.Clear();
            Jumps.Clear();
            LastCells.Clear();
            TouchingAtBreak.Clear();
            FirstTouch.Clear();
            Cells.Clear();
            InSolid.Clear();
            OpenedDoors.Clear();
            Silenced.Clear();
            BreakStories.Clear();
            Changes.Clear();
            LastStates.Clear();
        }

        /// <summary>For a failure message: how the ghost's cloak broke and what changed about
        /// it.</summary>
        public static string Story(int ghost)
        {
            BreakStories.TryGetValue(ghost, out string broke);
            Changes.TryGetValue(ghost, out List<string> changes);
            return (broke ?? "The break was not seen.") + " Changes: "
                + (changes == null ? "none seen." : string.Join(" | ", changes));
        }

        private static void Note(int ghost, string what)
        {
            if (!Changes.TryGetValue(ghost, out List<string> changes))
            {
                Changes[ghost] = changes = new List<string>();
            }
            changes.Add($"t{Find.TickManager.TicksGame} {what}");
            if (changes.Count > MostChanges)
            {
                changes.RemoveAt(0);
            }
        }

        private static void NoteChanges(Map map, Pawn_GhostThief ghost)
        {
            int id = ghost.thingIDNumber;
            Building_Door door = ghost.Position.GetDoor(map);
            string state = $"at {ghost.Position}, {DoorState(door)}, "
                + (ghost.stances.stunner.Stunned ? "stunned" : "not stunned");
            if (LastStates.TryGetValue(id, out string last) && last == state)
            {
                return;
            }
            LastStates[id] = state;
            Note(id, $"{state}; near: {Near(ghost, 1)}");
        }

        private static string DoorState(Building_Door door) =>
            door == null ? "no door" : door.Open ? "door open" : "door closed";

        /// <summary>The other pawns within so many cells of the ghost.</summary>
        private static string Near(Pawn_GhostThief ghost, int cells)
        {
            var found = new List<string>();
            foreach (Pawn pawn in ghost.Map.mapPawns.AllPawnsSpawned)
            {
                if (pawn != ghost && Math.Abs(pawn.Position.x - ghost.Position.x) <= cells
                    && Math.Abs(pawn.Position.z - ghost.Position.z) <= cells)
                {
                    found.Add($"{pawn.LabelShort}{(pawn.IsColonist ? " (colonist)" : "")} {pawn.Position} "
                        + $"{pawn.CurJobDef?.defName ?? "no job"}{(pawn.pather?.Moving == true ? " moving" : "")}");
                }
            }
            return found.Count == 0 ? "nobody" : string.Join(", ", found);
        }

        /// <summary>The nearest callers, without their parameters.</summary>
        private static string Callers()
        {
            var names = new List<string>();
            foreach (string line in new StackTrace(2, false).ToString().Split('\n'))
            {
                string name = line.Trim();
                int end = name.IndexOf('(');
                if (end > 0)
                {
                    name = name.Substring(0, end).Trim();
                }
                if (name.StartsWith("at ", StringComparison.Ordinal))
                {
                    name = name.Substring(3);
                }
                if (name.Length > 0)
                {
                    names.Add(name);
                }
                if (names.Count == 10)
                {
                    break;
                }
            }
            return string.Join(" < ", names);
        }

        private static string Way(string callers) =>
            callers.Contains("JobDriver_BreakCloak") ? "a mage's touch"
            : callers.Contains("FromExplosion") ? "an explosion"
            : callers.Contains("CheckSuppressors") ? "a suppressor"
            : callers.Contains("PostPreApplyDamage") ? "damage"
            : callers.Contains("GhostGlide") ? "a breaker on its line"
            : "something else";

        private static void Opening(Building_Door __instance)
        {
            if (__instance.Open || !__instance.Spawned)
            {
                return;
            }
            foreach (Pawn_GhostThief ghost in GhostThieves.On(__instance.Map))
            {
                if (ghost.Position == __instance.Position)
                {
                    Note(ghost.thingIDNumber,
                        $"the door on it is being opened; near: {Near(ghost, 2)}; by {Callers()}");
                }
            }
        }

        private static void StoreBreak(Pawn_GhostThief ghost)
        {
            Map map = ghost.Map;
            Building_Door door = ghost.Position.GetDoor(map);
            StunHandler stun = ghost.stances.stunner;
            string callers = Callers();
            string story = $"Broken by {Way(callers)} at tick {Find.TickManager.TicksGame} on {ghost.Position}: "
                + $"{DoorState(door)}, {(ghost.Position.Walkable(map) ? "walkable" : "not walkable")}, "
                + $"{(stun.Stunned ? $"stunned for {stun.StunTicksLeft} more ticks" : "not stunned")}, "
                + $"job {ghost.CurJobDef?.defName ?? "none"}, pather {(ghost.pather.Moving ? "moving" : "still")}; "
                + $"near: {Near(ghost, 1)}; callers: {callers}.";
            BreakStories[ghost.thingIDNumber] = story;
            Log.Message($"[AethericWonders tests] cloak of {ghost.LabelShort}. {story}");
        }

        private static void Silencing() => silencing++;

        private static void SilencingDone() => silencing--;

        private static void NoteCell(Map map, Pawn_GhostThief ghost, int now)
        {
            int id = ghost.thingIDNumber;
            if (!Cells.TryGetValue(id, out HashSet<IntVec3> cells))
            {
                Cells[id] = cells = new HashSet<IntVec3>();
            }
            cells.Add(ghost.Position);
            if (ghost.Cloaked || InSolid.ContainsKey(id))
            {
                return;
            }
            // A closed door the ghost is walking through is not solid.
            Building_Door door = ghost.Position.GetDoor(map);
            bool solid = !ghost.Position.Walkable(map) || (door != null && !door.Open && !ghost.pather.Moving);
            // The tick of the break only: it comes out in its own next one.
            if (solid && !(Silenced.Contains(id) && BreakTicks.TryGetValue(id, out int broke) && broke == now))
            {
                InSolid[id] = $"at tick {now} it was inside something solid at {ghost.Position}";
            }
        }

        /// <summary>Next to each other, diagonally too, with the ghost not inside something solid.
        /// The spec's rule, not the mod's own method.</summary>
        private static bool Touching(Pawn pawn, Pawn_GhostThief ghost) =>
            Math.Abs(pawn.Position.x - ghost.Position.x) <= 1 && Math.Abs(pawn.Position.z - ghost.Position.z) <= 1
            && ghost.Position.Walkable(ghost.Map);

        /// <summary>Called after every tick of the tests.</summary>
        public static void AfterTick()
        {
            // Nothing to note until a ghost has been made.
            if (!patched)
            {
                return;
            }
            int now = Find.TickManager.TicksGame;
            foreach (Map map in Find.Maps)
            {
                foreach (Building building in map.listerBuildings.allBuildingsColonist)
                {
                    if (building is Building_Door door && door.Open)
                    {
                        OpenedDoors.Add(door.Position);
                    }
                }
                foreach (Pawn_GhostThief ghost in GhostThieves.On(map))
                {
                    NoteCell(map, ghost, now);
                    NoteChanges(map, ghost);
                    int id = ghost.thingIDNumber;
                    if (LastCells.TryGetValue(id, out IntVec3 last))
                    {
                        IntVec3 at = ghost.Position;
                        if ((Math.Abs(at.x - last.x) > 1 || Math.Abs(at.z - last.z) > 1) && !Jumps.ContainsKey(id))
                        {
                            Jumps[id] = $"at tick {now} it went from {last} to {at}";
                        }
                        LastCells[id] = at;
                    }
                    // A touch counts up to and in the tick of the break.
                    if (!ghost.Cloaked && !(BreakTicks.TryGetValue(id, out int broke) && broke == now))
                    {
                        continue;
                    }
                    foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                    {
                        if (!FirstTouch.ContainsKey((id, pawn.thingIDNumber)) && Touching(pawn, ghost))
                        {
                            FirstTouch[(id, pawn.thingIDNumber)] = now;
                        }
                    }
                }
            }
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
            StoreBreak(__instance);
            BreakTicks[__instance.thingIDNumber] = Find.TickManager.TicksGame;
            BreakCells[__instance.thingIDNumber] = __instance.Position;
            LastCells[__instance.thingIDNumber] = __instance.Position;
            if (silencing > 0)
            {
                Silenced.Add(__instance.thingIDNumber);
            }
            foreach (Pawn pawn in __instance.Map.mapPawns.FreeColonistsSpawned)
            {
                if (Touching(pawn, __instance))
                {
                    TouchingAtBreak.Add((__instance.thingIDNumber, pawn.thingIDNumber));
                }
            }
        }
    }
}
