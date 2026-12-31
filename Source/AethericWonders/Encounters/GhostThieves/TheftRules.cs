using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>What ghosts steal. Names, not references, so that something the base mod renames is
    /// left out instead of being an XML error.</summary>
    public class TheftList
    {
        public List<string> things;
        public List<string> categories;

        /// <summary>Also every raw resource that mineable rock yields, from any mod.</summary>
        public bool anyOre;
    }

    /// <summary>What ghosts never steal, whatever the list of what they do says.</summary>
    public class TheftExclusions
    {
        public List<string> categories;
        public bool weapons;
        public bool apparel;
        public bool books;
    }

    /// <summary>Which things a ghost may take, and which stack it goes for
    /// (specs/001-aether-portal/research.md, R7). The lists are in the ghost's Def. Only things
    /// lying or stored on the map count: nothing worn, held or carried.</summary>
    public static class TheftRules
    {
        private static HashSet<ThingDef> stealable;

        /// <summary>Every kind of thing on the list, less the exclusions. Worked out on first
        /// use, when all Defs are loaded.</summary>
        public static HashSet<ThingDef> Stealable => stealable ?? (stealable = Build());

        public static bool Allows(ThingDef def) => def != null && Stealable.Contains(def);

        /// <summary>Whether anything a ghost would take is on the map, within reach or not.</summary>
        public static bool AnyOn(Map map) => Candidates(map).Any();

        /// <summary>Whether this ghost has a way to the thing. A cloaked one glides there through
        /// anything; one whose cloak is broken walks.</summary>
        public static bool CanGetTo(Pawn_GhostThief ghost, Thing thing) =>
            ghost.Cloaked || ghost.CanReach(thing, PathEndMode.ClosestTouch, Danger.Deadly);

        /// <summary>A stack for this ghost to head for, picked at random among those it can get to
        /// that hold more than the ghosts already heading for them will take. Null if there is
        /// none. Moves and reserves nothing.</summary>
        public static Thing ChooseTarget(Pawn_GhostThief ghost)
        {
            var claimed = new Dictionary<Thing, int>();
            foreach (Pawn_GhostThief other in GhostThieves.On(ghost.Map))
            {
                Thing target = other.Comp.target;
                if (other != ghost && target != null && !target.Destroyed)
                {
                    claimed.TryGetValue(target, out int sum);
                    claimed[target] = sum + CountToTake(target, other.Comp.LootValue);
                }
            }
            List<Thing> candidates = Candidates(ghost.Map)
                .Where(t => !claimed.TryGetValue(t, out int sum) || t.stackCount > sum)
                .ToList();
            while (candidates.Count > 0)
            {
                int index = Rand.Range(0, candidates.Count);
                Thing thing = candidates[index];
                if (CanGetTo(ghost, thing))
                {
                    return thing;
                }
                candidates[index] = candidates[candidates.Count - 1];
                candidates.RemoveAt(candidates.Count - 1);
            }
            return null;
        }

        /// <summary>Whether a ghost could still take this very stack.</summary>
        public static bool StillThere(Thing thing, Map map) =>
            thing != null && thing.Spawned && thing.Map == map && Allows(thing.def) && !thing.Fogged();

        /// <summary>How much of a stack a ghost takes: whole items worth no more than its value,
        /// but at least one.</summary>
        public static int CountToTake(Thing thing, int value)
        {
            float each = thing.MarketValue;
            if (each <= 0f)
            {
                return thing.stackCount;
            }
            float count = value / each;
            return count >= thing.stackCount ? thing.stackCount : System.Math.Max(1, (int)count);
        }

        private static IEnumerable<Thing> Candidates(Map map) =>
            map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).Where(t => StillThere(t, map));

        private static HashSet<ThingDef> Build()
        {
            CompProperties_GhostThief properties = CompGhostThief.Numbers;
            TheftList steals = properties.steals ?? new TheftList();
            TheftExclusions never = properties.neverSteals ?? new TheftExclusions();
            List<ThingCategoryDef> wanted = Categories(steals.categories);
            List<ThingCategoryDef> unwanted = Categories(never.categories);
            var listed = new HashSet<ThingDef>();
            foreach (string name in steals.things ?? new List<string>())
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (def != null)
                {
                    listed.Add(def);
                }
            }
            listed.AddRange(DefDatabase<ThingDef>.AllDefsListForReading.Where(d => In(d, wanted)));
            if (steals.anyOre)
            {
                foreach (ThingDef rock in DefDatabase<ThingDef>.AllDefsListForReading)
                {
                    ThingDef ore = rock.mineable ? rock.building?.mineableThing : null;
                    if (ore != null && In(ore, new List<ThingCategoryDef> { ThingCategoryDefOf.ResourcesRaw }))
                    {
                        listed.Add(ore);
                    }
                }
            }
            // Buildings, packed up or not, are not items and never get in.
            listed.RemoveWhere(d => d.category != ThingCategory.Item
                || typeof(MinifiedThing).IsAssignableFrom(d.thingClass)
                || In(d, unwanted)
                || (never.weapons && d.IsWeapon)
                || (never.apparel && d.IsApparel)
                || (never.books && typeof(Book).IsAssignableFrom(d.thingClass)));
            return listed;
        }

        private static List<ThingCategoryDef> Categories(List<string> names) =>
            (names ?? new List<string>())
                .Select(DefDatabase<ThingCategoryDef>.GetNamedSilentFail)
                .Where(c => c != null)
                .ToList();

        /// <summary>In one of these categories, or in one below them.</summary>
        private static bool In(ThingDef def, List<ThingCategoryDef> categories)
        {
            if (def.thingCategories == null)
            {
                return false;
            }
            foreach (ThingCategoryDef own in def.thingCategories)
            {
                for (ThingCategoryDef category = own; category != null; category = category.parent)
                {
                    if (categories.Contains(category))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
