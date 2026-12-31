using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Ghost thieves: what they may steal, placing them, breaking their cloaks, hurting
    /// them and what becomes of their loot.</summary>
    [PickleSteps]
    public class GhostSteps
    {
        private const int HitDamage = 10;
        private const int MostHits = 500;

        /// <summary>A ghost held where it is, and the way it is made to face.</summary>
        private sealed class Held
        {
            public Pawn_GhostThief ghost;
            public Rot4? facing;
        }

        private sealed class State
        {
            /// <summary>Ghosts by name. They are not among the colony's pawns, which the census
            /// counts.</summary>
            public readonly Dictionary<string, Pawn_GhostThief> Ghosts =
                new Dictionary<string, Pawn_GhostThief>(StringComparer.OrdinalIgnoreCase);

            public readonly List<(Thing thing, IntVec3 cell)> Forbidden = new List<(Thing, IntVec3)>();
            public readonly List<Thing> Approved = new List<Thing>();
            public readonly HashSet<ThingDef> Chosen = new HashSet<ThingDef>();
            public readonly List<Thing> Suppressor = new List<Thing>();
            public float Speed;
            public int Value;
            public string Drawn;
            public Thing Turret;
        }

        private static readonly ConditionalWeakTable<PickleContext, State> States =
            new ConditionalWeakTable<PickleContext, State>();

        private static readonly Dictionary<int, Held> HeldGhosts = new Dictionary<int, Held>();

        private static State Of(PickleContext ctx) => States.GetValue(ctx, _ => new State());

        [AfterScenario]
        public void Forget(PickleContext ctx)
        {
            HeldGhosts.Clear();
            GhostRecorder.Clear();
        }

        // --- the list of loot, as the spec has it, not as the mod works it out -----------------------

        private static readonly string[] ApprovedNames =
        {
            "Gold", "Silver", "Jade", "RawMagicyte", "TM_ManaCrystal_Pure", "TM_ManaCrystal_Necrotic",
            "TM_ManaCrystal_Wild", "TM_ManaCrystal_Anima", "TM_ManaCrystal_Void", "TM_Syrrium",
            "Steel", "Plasteel", "Uranium", "Leather_Plain", "Cloth"
        };

        private static readonly string[] ApprovedCategories = { "Leathers", "Textiles", "TM_Magicyte" };

        private static bool IsApproved(ThingDef def)
        {
            if (ApprovedNames.Contains(def.defName))
            {
                return true;
            }
            for (int i = 0; i < (def.thingCategories?.Count ?? 0); i++)
            {
                for (ThingCategoryDef category = def.thingCategories[i]; category != null; category = category.parent)
                {
                    if (ApprovedCategories.Contains(category.defName))
                    {
                        return true;
                    }
                }
            }
            return def.thingCategories != null && def.thingCategories.Contains(ThingCategoryDefOf.ResourcesRaw)
                && DefDatabase<ThingDef>.AllDefsListForReading.Any(r => r.mineable && r.building?.mineableThing == def);
        }

        private static ThingDef Named(PickleContext ctx, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, "there is no thing called " + defName);
            return def;
        }

        private static ThingDef FirstIn(PickleContext ctx, string category, string except = null)
        {
            ThingCategoryDef def = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(category);
            ThingDef found = def?.DescendantThingDefs
                .FirstOrDefault(d => d.category == ThingCategory.Item && d.defName != except);
            ctx.Require(found != null, "there is nothing in the category " + category);
            return found;
        }

        private static Thing Make(ThingDef def, int count = 1)
        {
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            thing.stackCount = Math.Max(1, Math.Min(count, def.stackLimit));
            return thing;
        }

        /// <summary>One thing to a cell, outwards from the middle.</summary>
        private static void Lay(PickleContext ctx, Map map, IntVec3 middle, IEnumerable<Thing> things)
        {
            var cells = new Queue<IntVec3>(GenRadial.RadialCellsAround(middle, 6f, true)
                .Where(c => c.InBounds(map) && c.Standable(map) && c.GetFirstItem(map) == null
                    && c.GetFirstBuilding(map) == null));
            foreach (Thing thing in things)
            {
                ctx.Require(cells.Count > 0, "no room for everything");
                GenSpawn.Spawn(thing, cells.Dequeue(), map);
            }
        }

        [Given("there is nothing on the home side that ghosts may steal")]
        public Task RemoveLoot(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                foreach (Thing thing in home.listerThings.AllThings
                    .Where(t => t.def.category == ThingCategory.Item && IsApproved(t.def)).ToList())
                {
                    thing.Destroy();
                }
            });
        }

        [Given(@"one of everything ghosts may steal lies around \({int}, {int}\)")]
        public Task LayApproved(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                List<ThingDef> defs = ApprovedNames.Select(n => Named(ctx, n)).ToList();
                defs.Add(FirstIn(ctx, "TM_Magicyte", except: "RawMagicyte"));
                List<Thing> things = defs.Select(d => Make(d, 10)).ToList();
                Of(ctx).Approved.AddRange(things);
                Lay(ctx, TestState.Of(ctx).Home(ctx), new IntVec3(x, 0, z), things);
            });
        }

        [Given(@"one of everything ghosts may never take lies around \({int}, {int}\)")]
        public Task LayForbidden(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                List<ThingDef> defs = new[]
                {
                    "ComponentIndustrial", "ComponentSpacer", "Gun_BoltActionRifle", "MeleeWeapon_Knife",
                    "Apparel_BasicShirt", "TextBook"
                }.Select(n => Named(ctx, n)).ToList();
                defs.AddRange(new[]
                {
                    "TM_Scrolls", "TM_SkillBooks", "TM_MagicEquipment", "TM_MagicWeapons", "TM_MagicImplants"
                }.Select(c => FirstIn(ctx, c)));
                List<Thing> things = defs.Select(d => Make(d)).ToList();
                // A building, packed up.
                things.Add(MinifyUtility.MakeMinified(Make(Named(ctx, "Stool"))));
                Lay(ctx, TestState.Of(ctx).Home(ctx), new IntVec3(x, 0, z), things);
                Of(ctx).Forbidden.AddRange(things.Select(t => (t, t.Position)));
            });
        }

        [Then("nothing of what ghosts may never take has been moved")]
        public Task Untouched(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Forbidden.Count > 0, "nothing forbidden was laid out");
                foreach (var (thing, cell) in Of(ctx).Forbidden)
                {
                    ctx.Assert(thing.Spawned && thing.Position == cell, thing.LabelShort + " was moved");
                }
            });
        }

        [Given(@"{int} {string} are stored at \({int}, {int}\)")]
        public Task Stored(PickleContext ctx, int count, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                ThingDef def = Named(ctx, defName);
                Map home = TestState.Of(ctx).Home(ctx);
                IntVec3 cell = new IntVec3(x, 0, z);
                for (int left = count; left > 0; left -= def.stackLimit)
                {
                    Thing thing = ThingMaker.MakeThing(def);
                    thing.stackCount = Math.Min(left, def.stackLimit);
                    ctx.Require(GenPlace.TryPlaceThing(thing, cell, home, ThingPlaceMode.Near), "no room for the " + defName);
                }
                TestState.Of(ctx).PlacedDefs.Add(def);
            });
        }

        [Then("{int} choices of loot by ghosts are all from the approved list")]
        public Task Choices(PickleContext ctx, int times)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                Pawn_GhostThief ghost = Spawn(ctx, new IntVec3(108, 0, 100));
                try
                {
                    for (int i = 0; i < times; i++)
                    {
                        Thing choice = TheftRules.ChooseTarget(ghost);
                        ctx.Assert(choice != null, "a ghost found nothing to take");
                        ctx.Assert(choice.Spawned && choice.Map == home && IsApproved(choice.def),
                            "a ghost chose " + choice.def.defName);
                        Of(ctx).Chosen.Add(choice.def);
                    }
                }
                finally
                {
                    ghost.Destroy();
                }
            });
        }

        [Then("every kind of thing on the approved list was chosen at least once")]
        public Task AllChosen(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<string> never = Of(ctx).Approved.Select(t => t.def)
                    .Where(d => !Of(ctx).Chosen.Contains(d)).Select(d => d.defName).ToList();
                ctx.Require(Of(ctx).Approved.Count > 0, "nothing approved was laid out");
                ctx.Assert(never.Count == 0, "never chosen: " + string.Join(", ", never));
            });
        }

        // --- the ghosts ------------------------------------------------------------------------------

        private static Pawn_GhostThief Spawn(PickleContext ctx, IntVec3 cell)
        {
            GhostRecorder.Start();
            TestState state = TestState.Of(ctx);
            return GhostThieves.Spawn(AethericWondersDefOf.AW_GhostThief, cell, state.Home(ctx), state.Altar(ctx));
        }

        /// <summary>The ghost as it is now; a load makes new objects. One that has gone is the one
        /// last seen.</summary>
        private static Pawn_GhostThief Ghost(PickleContext ctx, string name)
        {
            ctx.Require(Of(ctx).Ghosts.TryGetValue(name, out Pawn_GhostThief ghost), $"no ghost called \"{name}\"");
            Pawn_GhostThief now = Find.Maps.SelectMany(GhostThieves.On)
                .FirstOrDefault(g => g.thingIDNumber == ghost.thingIDNumber);
            if (now != null && now != ghost)
            {
                Of(ctx).Ghosts[name] = ghost = now;
            }
            return ghost;
        }

        private static Pawn_GhostThief Present(PickleContext ctx, string name)
        {
            Pawn_GhostThief ghost = Ghost(ctx, name);
            ctx.Require(ghost.Spawned, $"the ghost \"{name}\" is not on a map");
            return ghost;
        }

        [Given(@"a ghost thief {string} stands at \({int}, {int}\)")]
        public Task Stands(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Spawn(ctx, new IntVec3(x, 0, z));
                ghost.Name = new NameSingle(name);
                Of(ctx).Ghosts[name] = ghost;
            });
        }

        [Then("the newcomers are cloaked ghost thieves")]
        public Task NewGhosts(PickleContext ctx)
        {
            return OnMain(() =>
            {
                foreach (Pawn pawn in EncounterSteps.Newcomers(ctx))
                {
                    ctx.Assert(pawn is Pawn_GhostThief ghost && ghost.Spawned && ghost.Cloaked,
                        pawn.LabelShort + " is not a cloaked ghost thief");
                }
            });
        }

        [Then("each of the newcomers is heading for something ghosts may steal")]
        public Task Heading(PickleContext ctx)
        {
            return OnMain(() =>
            {
                foreach (Pawn_GhostThief ghost in EncounterSteps.Newcomers(ctx).Cast<Pawn_GhostThief>())
                {
                    Thing goal = ghost.Loot
                        ?? (ghost.CurJobDef == AethericWondersDefOf.AW_GhostSteal ? ghost.CurJob.targetA.Thing : null);
                    ctx.Assert(goal != null && IsApproved(goal.def),
                        $"a ghost does {ghost.CurJobDef?.defName} and heads for {goal?.def.defName}");
                }
            });
        }

        [Then("no ghost thieves are on the map")]
        public Task NoGhosts(PickleContext ctx)
        {
            return OnMain(() =>
            {
                int count = Find.Maps.Sum(m => GhostThieves.On(m).Count());
                ctx.Assert(count == 0, $"{count} ghost thieves are still about");
            });
        }

        [Then("the {string} encounter cannot happen at the far end")]
        public Task NotFar(PickleContext ctx, string label)
        {
            return OnMain(() =>
            {
                EncounterDef def = EncounterSteps.Def(ctx, label);
                EncounterContext context = EncounterContext.For(TestState.Of(ctx).Trip(ctx), EncounterEnd.Away, 0);
                ctx.Require(context != null, "there is no far end");
                ctx.Assert(!def.Worker.CanHappen(context) && EncounterScheduler.Force(def, EncounterEnd.Away) == null,
                    "it can happen at the far end");
            });
        }

        // --- stealing --------------------------------------------------------------------------------

        [Given("I note the speed of the ghost {string}")]
        public Task NoteSpeed(PickleContext ctx, string name)
        {
            return OnMain(() => { Of(ctx).Speed = Present(ctx, name).GetStatValue(StatDefOf.MoveSpeed); });
        }

        [Then("the ghost {string} moves at most {float} times as fast as noted")]
        public Task Slower(PickleContext ctx, string name, float factor)
        {
            return OnMain(() =>
            {
                float now = Present(ctx, name).GetStatValue(StatDefOf.MoveSpeed);
                ctx.Require(Of(ctx).Speed > 0f, "no speed was noted");
                ctx.Assert(now <= Of(ctx).Speed * factor + 0.001f, $"its speed is {now}, noted {Of(ctx).Speed}");
            });
        }

        [When("the game runs until the ghost {string} carries loot, at most {int} ticks", TimeoutSeconds = 400)]
        public async Task UntilLoot(PickleContext ctx, string name, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => Ghost(ctx, name).Loot != null);
            await OnMain(() => ctx.Assert(done, $"the ghost {name} took nothing"));
        }

        [Then("the ghost {string} carries loot")]
        public Task Carries(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(Present(ctx, name).Loot != null, $"the ghost {name} carries nothing"));
        }

        [Then("the ghost {string} is heading for the altar")]
        public async Task ForAltar(PickleContext ctx, string name)
        {
            // After a job that succeeds, the game makes a standing pawn hold its posture for a few
            // ticks before it thinks again.
            await TickUntil(ctx, 30, () => Present(ctx, name).CurJobDef == AethericWondersDefOf.AW_GhostLeave);
            await OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                ctx.Assert(ghost.CurJobDef == AethericWondersDefOf.AW_GhostLeave
                    && ghost.CurJob.targetA.Thing == TestState.Of(ctx).Altar(ctx), $"it does {ghost.CurJobDef?.defName}");
            });
        }

        [Given("the ghost {string} is given {int} {string} as loot")]
        public Task GiveLoot(PickleContext ctx, string name, int count, string defName)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                Thing thing = Make(Named(ctx, defName), count);
                GenSpawn.Spawn(thing, ghost.Position, ghost.Map);
                ctx.Require(ghost.TakeLoot(thing, thing.stackCount), "the ghost could not take it");
                TestState.Of(ctx).PlacedDefs.Add(thing.def);
            });
        }

        [When("the game runs until the ghost {string} has left, at most {int} ticks", TimeoutSeconds = 400)]
        public async Task UntilLeft(PickleContext ctx, string name, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => Ghost(ctx, name).Destroyed);
            await OnMain(() => ctx.Assert(done && GhostRecorder.Left.Contains(Ghost(ctx, name).thingIDNumber),
                $"the ghost {name} did not leave through the portal"));
        }

        private static int CountOnHome(PickleContext ctx, ThingDef def)
        {
            var things = new List<Thing>();
            ThingOwnerUtility.GetAllThingsRecursively(TestState.Of(ctx).Home(ctx), ThingRequest.ForDef(def), things);
            return things.Distinct().Sum(t => t.stackCount);
        }

        [Then("the home side has no {string}")]
        public Task HasNone(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                int count = CountOnHome(ctx, Named(ctx, defName));
                ctx.Assert(count == 0, $"there are {count} {defName}");
            });
        }

        [Then("the home side still has its {int} {string}")]
        public Task StillHas(PickleContext ctx, int expected, string defName)
        {
            return OnMain(() =>
            {
                int count = CountOnHome(ctx, Named(ctx, defName));
                ctx.Assert(count == expected, $"there are {count} {defName}");
            });
        }

        [Then("the player was told that ghosts took {string}")]
        public Task Told(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                string label = Named(ctx, defName).label;
                string start = "AW_GhostTook".Translate(string.Empty);
                ctx.Assert(Find.Archive.ArchivablesListForReading.OfType<Message>().Any(m =>
                    m.text.StartsWith(start, StringComparison.Ordinal)
                    && m.text.IndexOf(label, StringComparison.OrdinalIgnoreCase) >= 0),
                    "there is no message about the " + label);
            });
        }

        // --- how much (C11) --------------------------------------------------------------------------

        /// <summary>Spawned small and then filled up, far above the normal limit, which the game
        /// would cut off at spawning. Forbidden, so that no colonist carries it about; ghosts don't
        /// care.</summary>
        [Given(@"a single stack of {int} {string} lies at \({int}, {int}\)")]
        public Task SingleStack(PickleContext ctx, int count, string defName, int x, int z)
        {
            return OnMain(() =>
            {
                ThingDef def = Named(ctx, defName);
                Map home = TestState.Of(ctx).Home(ctx);
                Thing thing = GenSpawn.Spawn(Make(def), new IntVec3(x, 0, z), home);
                thing.stackCount = count;
                thing.SetForbidden(true, warnOnFail: false);
                TestState.Of(ctx).PlacedDefs.Add(def);
            });
        }

        [Then("the value the ghost {string} takes is between {int} and {int} silver")]
        public Task ValueBetween(PickleContext ctx, string name, int low, int high)
        {
            return OnMain(() =>
            {
                // The field, not the property: the value has to be there already.
                int value = Present(ctx, name).Comp.lootValue;
                ctx.Assert(value >= low && value <= high, $"the ghost {name} takes {value} silver");
            });
        }

        [Given("the value the ghost {string} takes is set to {int} silver")]
        public Task SetValue(PickleContext ctx, string name, int value)
        {
            return OnMain(() => { Present(ctx, name).Comp.lootValue = value; });
        }

        [Then("{int} ghosts arriving pick values between {int} and {int} silver, not all the same")]
        public Task ManyValues(PickleContext ctx, int count, int low, int high)
        {
            return OnMain(() =>
            {
                var values = new List<int>();
                for (int i = 0; i < count; i++)
                {
                    Pawn_GhostThief ghost = Spawn(ctx, new IntVec3(108, 0, 100));
                    values.Add(ghost.Comp.lootValue);
                    ghost.Destroy();
                }
                ctx.Assert(values.All(v => v >= low && v <= high), "picked: " + string.Join(", ", values));
                ctx.Assert(values.Distinct().Count() > 1, "all picked " + values[0]);
            });
        }

        [Given("I note the value the ghost {string} takes")]
        public Task NoteValue(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                int value = Present(ctx, name).Comp.lootValue;
                ctx.Require(value > 0, "no value was picked");
                Of(ctx).Value = value;
            });
        }

        [Then("the value the ghost {string} takes is the noted one")]
        public Task SameValue(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Value > 0, "no value was noted");
                int value = Present(ctx, name).Comp.lootValue;
                ctx.Assert(value == Of(ctx).Value, $"it takes {value}, noted {Of(ctx).Value}");
            });
        }

        private static Thing LootOf(PickleContext ctx, string name)
        {
            Thing loot = Present(ctx, name).Loot;
            ctx.Assert(loot != null, $"the ghost {name} carries nothing");
            return loot;
        }

        [Then("the loot of the ghost {string} is worth at most {int} silver and at least {int} silver less one item")]
        public Task Worth(PickleContext ctx, string name, int most, int least)
        {
            return OnMain(() =>
            {
                Thing loot = LootOf(ctx, name);
                float worth = loot.stackCount * loot.MarketValue;
                ctx.Assert(worth <= most + 0.01f && worth >= least - loot.MarketValue - 0.01f,
                    $"{loot.stackCount} {loot.def.defName} are worth {worth} silver");
            });
        }

        [Then("the ghost {string} carries {int} {string}")]
        public Task CarriesCount(PickleContext ctx, string name, int count, string defName)
        {
            return OnMain(() =>
            {
                Thing loot = LootOf(ctx, name);
                ctx.Assert(loot.def == Named(ctx, defName) && loot.stackCount == count,
                    $"the ghost {name} carries {loot.stackCount} {loot.def.defName}");
            });
        }

        [Then(@"the stack at \({int}, {int}) holds {int} {string} less what the ghost {string} carries")]
        public Task Rest(PickleContext ctx, int x, int z, int count, string defName, string name)
        {
            return OnMain(() =>
            {
                Thing loot = LootOf(ctx, name);
                ThingDef def = Named(ctx, defName);
                int there = new IntVec3(x, 0, z).GetThingList(TestState.Of(ctx).Home(ctx))
                    .Where(t => t.def == def).Sum(t => t.stackCount);
                ctx.Assert(there == count - loot.stackCount, $"{there} lie there, {loot.stackCount} are carried");
            });
        }

        [Then(@"the ghost {string} is heading for the stack at \({int}, {int}\)")]
        public Task ForStack(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                ctx.Assert(ghost.CurJobDef == AethericWondersDefOf.AW_GhostSteal
                    && ghost.CurJob.targetA.Thing.Position == new IntVec3(x, 0, z), $"it does {ghost.CurJob}");
            });
        }

        [Then("the ghosts together carry at most {int} {string}")]
        public Task Together(PickleContext ctx, int most, string defName)
        {
            return OnMain(() =>
            {
                ThingDef def = Named(ctx, defName);
                ctx.Require(Of(ctx).Ghosts.Count > 0, "there are no ghosts");
                int carried = Of(ctx).Ghosts.Keys.ToList()
                    .Select(n => Ghost(ctx, n).Loot)
                    .Where(loot => loot != null && loot.def == def)
                    .Sum(loot => loot.stackCount);
                ctx.Assert(carried <= most, $"they carry {carried} {defName}");
            });
        }

        // --- holding, facing, looks ------------------------------------------------------------------

        /// <summary>Called after every tick of the tests: a held ghost waits where it is, whatever
        /// gave it another job, and stays a normal target.</summary>
        internal static void KeepHeld()
        {
            foreach (Held held in HeldGhosts.Values)
            {
                Keep(held);
            }
        }

        private static void Keep(Held held)
        {
            Pawn_GhostThief ghost = held.ghost;
            if (ghost.Destroyed || !ghost.Spawned)
            {
                return;
            }
            if (ghost.CurJobDef != AethericWondersDefOf.AW_GhostWait || ghost.CurJob.expiryInterval > 0)
            {
                ghost.jobs.StartJob(JobMaker.MakeJob(AethericWondersDefOf.AW_GhostWait), JobCondition.InterruptForced);
            }
            if (held.facing.HasValue)
            {
                ghost.Rotation = held.facing.Value;
            }
        }

        [Given("the ghost {string} is held where it is")]
        public Task Hold(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                var held = new Held { ghost = ghost };
                HeldGhosts[ghost.thingIDNumber] = held;
                Keep(held);
            });
        }

        [When("the ghost {string} faces {word}")]
        public Task Face(PickleContext ctx, string name, string direction)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                Rot4 facing = direction switch
                {
                    "north" => Rot4.North,
                    "east" => Rot4.East,
                    "south" => Rot4.South,
                    "west" => Rot4.West,
                    _ => throw new ArgumentException("unknown direction: " + direction)
                };
                ctx.Require(HeldGhosts.TryGetValue(ghost.thingIDNumber, out Held held), "the ghost is not held");
                held.facing = facing;
                Keep(held);
            });
        }

        [Then("the ghost {string} shows {string} floating in front of it")]
        public Task Shows(PickleContext ctx, string name, string defName)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                Vector3 at = ghost.DrawPos;
                ctx.Assert(GhostLootDrawing.TryGet(ghost, at, out Thing loot, out Vector3 position)
                    && loot.def == Named(ctx, defName), "it does not show " + defName);
                Vector3 offset = position - at;
                Vector3 forward = ghost.Rotation.FacingCell.ToVector3();
                ctx.Assert(Vector3.Dot(offset, forward) > 0.1f, $"the loot is at {offset}, not towards {forward}");
            });
        }

        [Then("the ghost {string} shows no loot")]
        public Task ShowsNothing(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                ctx.Assert(!GhostLootDrawing.TryGet(ghost, ghost.DrawPos, out _, out _), "it shows loot");
            });
        }

        private static string Drawn(Pawn_GhostThief ghost)
        {
            PawnRenderer renderer = ghost.Drawer.renderer;
            renderer.EnsureGraphicsInitialized();
            Graphic graphic = renderer.BodyGraphic;
            return $"{graphic.path} {graphic.color} {graphic.Shader?.name}";
        }

        [Given("I note how the ghost {string} is drawn")]
        public Task NoteDrawn(PickleContext ctx, string name)
        {
            return OnMain(() => { Of(ctx).Drawn = Drawn(Present(ctx, name)); });
        }

        [Then("the ghost {string} is drawn differently from what was noted")]
        public Task DrawnDifferently(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Drawn != null, "nothing was noted");
                string now = Drawn(Present(ctx, name));
                ctx.Assert(now != Of(ctx).Drawn, "it is still drawn as " + now);
            });
        }

        [When("I select the ghost {string}")]
        public Task Select(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                Current.Game.CurrentMap = ghost.Map;
                Find.Selector.ClearSelection();
                Find.Selector.Select(ghost, playSound: false);
            });
        }

        // --- the cloak -------------------------------------------------------------------------------

        [When("the cloak of {string} is broken")]
        public Task Break(PickleContext ctx, string name)
        {
            return OnMain(() => Present(ctx, name).BreakCloak());
        }

        [When("the cloak of {string} is left whole")]
        public Task LeftWhole(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Require(Present(ctx, name).Cloaked, "the cloak is broken already"));
        }

        [Then("the ghost {string} still has its cloak")]
        public Task HasCloak(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(Ghost(ctx, name).Cloaked, $"the ghost {name} has lost its cloak"));
        }

        [Then("the ghost {string} has lost its cloak")]
        public Task LostCloak(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(!Ghost(ctx, name).Cloaked, $"the ghost {name} still has its cloak"));
        }

        [When("the game runs until the ghost {string} has lost its cloak, at most {int} ticks", TimeoutSeconds = 400)]
        public async Task UntilUncloaked(PickleContext ctx, string name, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => !Ghost(ctx, name).Cloaked);
            await OnMain(() => ctx.Assert(done, $"the ghost {name} still has its cloak"));
        }

        private static Task Grenade(PickleContext ctx, string kind, string name, IntVec3 offset)
        {
            Projectile projectile = null;
            return Run();

            async Task Run()
            {
                await OnMain(() =>
                {
                    ctx.Require(kind == "necrotic" || kind == "void", "unknown grenade: " + kind);
                    Pawn_GhostThief ghost = Present(ctx, name);
                    Map map = ghost.Map;
                    IntVec3 cell = ghost.Position + offset;
                    ThingDef def = Named(ctx, kind == "void" ? "TM_Proj_GrenadeVoidMute" : "TM_Proj_GrenadeNecroMute");
                    projectile = (Projectile)GenSpawn.Spawn(def, cell, map);
                    Pawn thrower = map.mapPawns.FreeColonistsSpawned.First();
                    projectile.Launch(thrower, cell.ToVector3Shifted(), cell, cell, ProjectileHitFlags.None);
                });
                bool gone = await TickUntil(ctx, 600, () => projectile.Destroyed);
                await OnMain(() => ctx.Require(gone, "the grenade did not go off"));
                await TickUntil(ctx, 30, () => false);
            }
        }

        [When("a {word} aether silence grenade goes off beside the ghost {string}")]
        public Task GrenadeBeside(PickleContext ctx, string kind, string name)
        {
            return Grenade(ctx, kind, name, IntVec3.East);
        }

        [When("a {word} aether silence grenade goes off {int} cells from the ghost {string}")]
        public Task GrenadeAway(PickleContext ctx, string kind, int cells, string name)
        {
            return Grenade(ctx, kind, name, IntVec3.North * cells);
        }

        /// <summary>A charged battery, which powers what stands a few cells from it.</summary>
        private static Thing Battery(Map map, IntVec3 cell)
        {
            var battery = (ThingWithComps)Make(DefDatabase<ThingDef>.GetNamed("Battery"));
            battery.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(battery, cell, map);
            battery.GetComp<CompPowerBattery>().SetStoredEnergyPct(1f);
            return battery;
        }

        private static Thing Build(PickleContext ctx, Map map, string defName, IntVec3 cell)
        {
            Thing thing = Make(Named(ctx, defName));
            thing.SetFaction(Faction.OfPlayer);
            return GenSpawn.Spawn(thing, cell, map);
        }

        /// <summary>Conduits eastwards from a cell, so that what stands there is on the battery's
        /// net.</summary>
        private static void Conduits(PickleContext ctx, Map map, IntVec3 from, int length)
        {
            for (int i = 0; i < length; i++)
            {
                IntVec3 cell = from + IntVec3.East * i;
                if (cell.GetTransmitter(map) == null)
                {
                    Build(ctx, map, "PowerConduit", cell);
                }
            }
        }

        /// <summary>Switches a device on once its net holds power. By itself the net does that only
        /// every few hundred ticks.</summary>
        private static async Task SwitchOn(PickleContext ctx, Thing device)
        {
            CompPowerTrader power = null;
            bool fed = await TickUntil(ctx, 60, () =>
            {
                power = ((ThingWithComps)device).GetComp<CompPowerTrader>();
                return power == null || (power.PowerNet != null && power.PowerNet.CurrentStoredEnergy() > 0f);
            });
            await OnMain(() =>
            {
                ctx.Require(fed, device.def.defName + " has no power");
                if (power != null)
                {
                    power.PowerOn = true;
                }
            });
        }

        private static async Task PutSuppressor(PickleContext ctx, string name, bool powered)
        {
            Thing suppressor = null;
            await OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                Map map = ghost.Map;
                IntVec3 cell = ghost.Position + IntVec3.East * 2;
                List<Thing> placed = Of(ctx).Suppressor;
                suppressor = Build(ctx, map, "TM_AetherFieldSuppressor", cell);
                placed.Add(suppressor);
                if (powered)
                {
                    placed.Add(Battery(map, cell + IntVec3.East * 2));
                    Conduits(ctx, map, cell, 3);
                }
            });
            if (powered)
            {
                await SwitchOn(ctx, suppressor);
            }
        }

        [When("a working aether field suppressor is put up beside the ghost {string}")]
        public Task WorkingSuppressor(PickleContext ctx, string name) => PutSuppressor(ctx, name, true);

        [When("an unpowered aether field suppressor is put up beside the ghost {string}")]
        public Task UnpoweredSuppressor(PickleContext ctx, string name) => PutSuppressor(ctx, name, false);

        [When("the field suppressor is removed")]
        public Task RemoveSuppressor(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Suppressor.Count > 0, "there is no suppressor");
                foreach (Thing thing in Of(ctx).Suppressor.Where(t => !t.Destroyed))
                {
                    thing.Destroy();
                }
            });
        }

        private static Command_Action CloakButton(Pawn pawn)
        {
            string label = "AW_BreakCloak".Translate();
            return pawn.GetGizmos().OfType<Command_Action>().FirstOrDefault(c => c.defaultLabel == label);
        }

        /// <summary>The menu the player gets by right-clicking the ghost with that pawn
        /// selected.</summary>
        private static List<FloatMenuOption> GhostMenu(PickleContext ctx, Pawn pawn, Pawn_GhostThief ghost)
        {
            Current.Game.CurrentMap = ghost.Map;
            return FloatMenuMakerMap.GetOptions(new List<Pawn> { pawn }, ghost.DrawPos, out _);
        }

        private static List<FloatMenuOption> BreakLines(List<FloatMenuOption> options)
        {
            string label = "AW_BreakCloak".Translate();
            return options.Where(o => o.Label.Contains(label)).ToList();
        }

        private static string Labels(List<FloatMenuOption> options) =>
            string.Join("; ", options.Select(o => o.Label + (o.Disabled ? " (greyed out)" : "")));

        [When("I order {string} to break the cloak of {string}")]
        public Task OrderBreak(PickleContext ctx, string name, string ghostName)
        {
            return OnMain(() =>
            {
                List<FloatMenuOption> options = GhostMenu(ctx, TestState.Of(ctx).Pawn(ctx, name), Present(ctx, ghostName));
                FloatMenuOption line = BreakLines(options).FirstOrDefault(o => !o.Disabled);
                ctx.Assert(line != null, $"{name} has no usable Break cloak line: {Labels(options)}");
                line.action();
            });
        }

        [When("I press the Break cloak button of the ghost {string}")]
        public Task PressBreak(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Command_Action button = CloakButton(Present(ctx, name));
                ctx.Assert(button != null, $"the ghost {name} has no Break cloak button");
                ctx.Assert(!button.Disabled, "the button is greyed out: " + button?.disabledReason);
                button.action();
            });
        }

        private static bool IsBreaking(Pawn pawn) => pawn.CurJobDef == AethericWondersDefOf.AW_BreakCloak;

        [Then("{string} is on the way to break the cloak of {string}")]
        public Task OnTheWay(PickleContext ctx, string name, string ghostName)
        {
            return OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                ctx.Assert(IsBreaking(pawn) && pawn.CurJob.targetA.Thing == Present(ctx, ghostName),
                    $"{name} is not on the way to {ghostName}, but doing {pawn.CurJob}");
            });
        }

        [Then("{string} is not breaking any cloak")]
        public Task NotBreaking(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(!IsBreaking(TestState.Of(ctx).Pawn(ctx, name)), name + " is breaking a cloak"));
        }

        [Then("the ghost {string} has a greyed out Break cloak button that says why")]
        public Task GreyedButton(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Command_Action button = CloakButton(Present(ctx, name));
                ctx.Assert(button != null, $"the ghost {name} has no Break cloak button");
                ctx.Assert(button.Disabled, "the button is not greyed out");
                ctx.Assert(!button.disabledReason.NullOrEmpty(), "the button does not say why");
            });
        }

        [Then("the ghost {string} has no Break cloak button")]
        public Task NoGhostButton(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(CloakButton(Present(ctx, name)) == null, $"the ghost {name} has the button"));
        }

        [Then("{string} has no Break cloak button of their own")]
        public Task NoOwnButton(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(CloakButton(TestState.Of(ctx).Pawn(ctx, name)) == null, name + " has the button"));
        }

        [Then("right-clicking the ghost {string} with {string} selected offers Break cloak greyed out, with a reason")]
        public Task GreyedLine(PickleContext ctx, string ghostName, string name)
        {
            return OnMain(() =>
            {
                List<FloatMenuOption> options = GhostMenu(ctx, TestState.Of(ctx).Pawn(ctx, name), Present(ctx, ghostName));
                List<FloatMenuOption> lines = BreakLines(options);
                string label = "AW_BreakCloak".Translate();
                ctx.Assert(lines.Any(o => o.Disabled && o.Label.Length > label.Length + 2) && lines.All(o => o.Disabled),
                    "no greyed out line with a reason: " + Labels(options));
            });
        }

        [Then("right-clicking the ghost {string} with {string} selected shows no Break cloak line")]
        public Task NoLine(PickleContext ctx, string ghostName, string name)
        {
            return OnMain(() =>
            {
                List<FloatMenuOption> options = GhostMenu(ctx, TestState.Of(ctx).Pawn(ctx, name), Present(ctx, ghostName));
                ctx.Assert(BreakLines(options).Count == 0, "there is a line: " + Labels(options));
            });
        }

        [When("I open the right-click menu of the ghost {string} with {string} selected")]
        public Task OpenMenu(PickleContext ctx, string ghostName, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                Pawn_GhostThief ghost = Present(ctx, ghostName);
                List<FloatMenuOption> options = GhostMenu(ctx, pawn, ghost);
                ctx.Require(options.Count > 0, "the menu is empty");
                Find.Selector.ClearSelection();
                Find.Selector.Select(pawn, playSound: false, forceDesignatorDeselect: false);
                var menu = new FloatMenu(options) { vanishIfMouseDistant = false };
                Find.WindowStack.Add(menu);
                // The game puts a menu at the mouse; this one belongs beside the ghost.
                Vector2 spot = (ghost.DrawPos + new Vector3(0.6f, 0f, 0f)).MapToUIPosition();
                menu.windowRect.x = spot.x;
                menu.windowRect.y = spot.y;
            });
        }

        [When("{string} starts {word}")]
        public Task StartsBabyState(PickleContext ctx, string name, string mood)
        {
            return OnMain(() =>
            {
                Type state = mood == "crying" ? typeof(MentalState_BabyCry)
                    : mood == "giggling" ? typeof(MentalState_BabyGiggle) : null;
                ctx.Require(state != null, "a baby starts crying or giggling, not " + mood);
                // Found by its class: Biotech's Defs are not there without it.
                MentalStateDef def = DefDatabase<MentalStateDef>.AllDefsListForReading
                    .FirstOrDefault(d => d.stateClass == state);
                ctx.Require(def != null, "there is no mental state for " + mood + "; is Biotech on?");
                StartState(ctx, name, def);
            });
        }

        [When("{string} has a mental break")]
        public Task MentalBreak(PickleContext ctx, string name)
        {
            return OnMain(() => StartState(ctx, name, MentalStateDefOf.Wander_Sad));
        }

        private static void StartState(PickleContext ctx, string name, MentalStateDef def)
        {
            Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
            pawn.mindState.mentalStateHandler.TryStartMentalState(def, forced: true, forceWake: true);
            ctx.Require(pawn.InMentalState, $"{name} did not start {def.defName}");
        }

        // --- tag -------------------------------------------------------------------------------------

        [Then("{string} was next to the ghost {string} when the cloak broke")]
        public Task WasNextTo(PickleContext ctx, string name, string ghostName)
        {
            return OnMain(() =>
            {
                int ghost = Ghost(ctx, ghostName).thingIDNumber;
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                ctx.Require(GhostRecorder.BreakTicks.ContainsKey(ghost), "no cloak was broken");
                ctx.Assert(GhostRecorder.TouchingAtBreak.Contains((ghost, pawn.thingIDNumber)),
                    $"{name} was not next to {ghostName}, or the ghost was inside something solid");
            });
        }

        [Then("the cloak of {string} broke as soon as {string} stood next to it")]
        public Task BrokeAtOnce(PickleContext ctx, string ghostName, string name)
        {
            return OnMain(() =>
            {
                int ghost = Ghost(ctx, ghostName).thingIDNumber;
                var key = (ghost, TestState.Of(ctx).Pawn(ctx, name).thingIDNumber);
                ctx.Require(GhostRecorder.BreakTicks.TryGetValue(ghost, out int broke), "no cloak was broken");
                if (!GhostRecorder.FirstTouch.TryGetValue(key, out int touched))
                {
                    // Parted again within the tick of the break.
                    ctx.Assert(GhostRecorder.TouchingAtBreak.Contains(key), $"{name} never stood next to {ghostName}");
                    return;
                }
                ctx.Assert(broke - touched >= 0 && broke - touched <= 1,
                    $"they touched at tick {touched}, the cloak broke at tick {broke}");
            });
        }

        [Then("{string} is within {int} cells of the ghost {string}")]
        public Task Within(PickleContext ctx, string name, int cells, string ghostName)
        {
            return OnMain(() =>
            {
                float distance = TestState.Of(ctx).Pawn(ctx, name).Position.DistanceTo(Present(ctx, ghostName).Position);
                ctx.Assert(distance <= cells, $"{name} is {distance} cells away");
            });
        }

        [When("the game runs until the ghost {string} is on the cell \\({int}, {int}\\), at most {int} ticks",
            TimeoutSeconds = 400)]
        public async Task UntilOnCell(PickleContext ctx, string name, int x, int z, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => Ghost(ctx, name).Position == new IntVec3(x, 0, z));
            await OnMain(() => ctx.Assert(done, $"the ghost {name} did not get there, it is at {Ghost(ctx, name).Position}"));
        }

        [When("the ghost {string} is stunned where it is")]
        public Task Stun(PickleContext ctx, string name)
        {
            return OnMain(() => Present(ctx, name).stances.stunner.StunFor(600, null, addBattleLog: false));
        }

        // --- building --------------------------------------------------------------------------------

        private static CellRect Corners(int x1, int z1, int x2, int z2) => CellRect.FromLimits(x1, z1, x2, z2);

        [Given(@"a solid block of {string} stands from \({int}, {int}) to \({int}, {int})")]
        public Task Block(PickleContext ctx, string defName, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                ThingDef def = Named(ctx, defName);
                foreach (IntVec3 cell in Corners(x1, z1, x2, z2))
                {
                    Thing thing = Make(def);
                    if (def.CanHaveFaction)
                    {
                        thing.SetFaction(Faction.OfPlayer);
                    }
                    GenSpawn.Spawn(thing, cell, home, WipeMode.Vanish);
                }
            });
        }

        [When(@"what was built from \({int}, {int}) to \({int}, {int}) is taken down")]
        public Task TakeDown(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map home = TestState.Of(ctx).Home(ctx);
                List<Thing> built = Corners(x1, z1, x2, z2).Cells
                    .SelectMany(c => c.GetThingList(home))
                    .Where(t => t.def.category == ThingCategory.Building && t.def.destroyable)
                    .Distinct().ToList();
                ctx.Require(built.Count > 0, "nothing is built there");
                foreach (Thing thing in built)
                {
                    thing.Destroy();
                }
            });
        }

        // --- hurting ---------------------------------------------------------------------------------

        private static void Hit(Thing thing, DamageDef damage)
        {
            thing.TakeDamage(new DamageInfo(damage, HitDamage));
        }

        [When("the ghost {string} is hit {int} times with {string} damage", TimeoutSeconds = 300)]
        public async Task HitTimes(PickleContext ctx, string name, int times, string damageName)
        {
            for (int i = 0; i < times; i++)
            {
                bool explosion = await OnMain(() =>
                {
                    Pawn_GhostThief ghost = Ghost(ctx, name);
                    DamageDef damage = DefDatabase<DamageDef>.GetNamedSilentFail(damageName);
                    ctx.Require(damage != null, "there is no damage called " + damageName);
                    if (ghost.Destroyed)
                    {
                        return false;
                    }
                    if (damage != DamageDefOf.Bomb)
                    {
                        Hit(ghost, damage);
                        return false;
                    }
                    GenExplosion.DoExplosion(ghost.Position, ghost.Map, 1.9f, damage, null, HitDamage);
                    return true;
                });
                if (explosion)
                {
                    await TickUntil(ctx, 15, () => false);
                }
            }
        }

        private static bool Unhurt(Pawn_GhostThief ghost) =>
            ghost.Comp.resilience >= ghost.Comp.Props.resilience
            && !ghost.health.hediffSet.hediffs.Any(h => h is Hediff_Injury || h is Hediff_MissingPart);

        [Then("the ghost {string} has taken no damage")]
        public Task NoDamage(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                ctx.Assert(Unhurt(ghost), $"the ghost {name} is hurt: {ghost.Comp.resilience} left");
            });
        }

        [Then("the ghost {string} has taken damage")]
        public Task Damage(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(!Unhurt(Ghost(ctx, name)), $"the ghost {name} is unhurt"));
        }

        [Then("the ghost {string} is still on the map and on its feet")]
        public Task OnFeet(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Ghost(ctx, name);
                ctx.Assert(ghost.Spawned && !ghost.Downed && !ghost.Dead, $"the ghost {name} is gone or down");
            });
        }

        [Then("it takes more damage to stop the ghost {string} than to kill a person")]
        public Task Tougher(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Map map = Present(ctx, name).Map;
                Pawn person = TestPawns.Person(PawnKindDefOf.Colonist, Faction.OfPlayer);
                GenSpawn.Spawn(person, new IntVec3(120, 0, 80), map);
                int forPerson = 0;
                while (!person.Dead && forPerson < MostHits)
                {
                    Hit(person, DamageDefOf.Bullet);
                    forPerson++;
                }
                Pawn_GhostThief other = Spawn(ctx, new IntVec3(125, 0, 80));
                other.BreakCloak();
                int forGhost = 0;
                while (!other.Destroyed && forGhost < MostHits)
                {
                    Hit(other, DamageDefOf.Bullet);
                    forGhost++;
                }
                ctx.Require(person.Dead && other.Destroyed, "one of the two would not die");
                ctx.Assert(forGhost > forPerson, $"{forGhost} hits stop a ghost, {forPerson} kill a person");
            });
        }

        [When("the ghost {string} is damaged until it gives up")]
        public Task UntilGivesUp(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                ctx.Require(!ghost.Cloaked, "a cloaked ghost can't be hurt");
                for (int i = 0; i < MostHits && !ghost.Destroyed; i++)
                {
                    Hit(ghost, DamageDefOf.Bullet);
                }
            });
        }

        [When("the ghost {string} is killed outright")]
        public Task KillGhost(PickleContext ctx, string name)
        {
            return OnMain(() => Present(ctx, name).Kill(null));
        }

        [When("the ghost {string} is removed from the game")]
        public Task RemoveGhost(PickleContext ctx, string name)
        {
            return OnMain(() => Present(ctx, name).Destroy());
        }

        [Then("the ghost {string} is gone")]
        public Task Gone(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Ghost(ctx, name);
                ctx.Assert(!ghost.Spawned, $"the ghost {name} is still there");
            });
        }

        [Then("the loot of {string} lies where it stood, usable")]
        public Task LootLies(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(GhostRecorder.Drops.TryGetValue(Ghost(ctx, name).thingIDNumber, out var drop),
                    $"the ghost {name} has dropped nothing");
                Map home = TestState.Of(ctx).Home(ctx);
                List<Thing> there = GenRadial.RadialCellsAround(drop.Cell, 2.5f, true)
                    .Where(c => c.InBounds(home))
                    .SelectMany(c => c.GetThingList(home))
                    .Where(t => t.def == drop.Def && !t.IsForbidden(Faction.OfPlayer)
                        && (!t.def.useHitPoints || t.HitPoints == t.MaxHitPoints))
                    .ToList();
                int count = there.Sum(t => t.stackCount);
                ctx.Assert(count >= drop.Count, $"{count} of {drop.Count} {drop.Def.defName} lie there, usable");
            });
        }

        // --- never attacking -------------------------------------------------------------------------

        private static void Wall(Map map, IEnumerable<IntVec3> cells)
        {
            foreach (IntVec3 cell in cells.Where(c => c.InBounds(map)))
            {
                foreach (Thing thing in cell.GetThingList(map).ToList())
                {
                    if (!(thing is Pawn) && !thing.Destroyed && thing.def.destroyable)
                    {
                        thing.Destroy();
                    }
                }
                Thing wall = ThingMaker.MakeThing(ThingDefOf.Wall, ColonySteps.AltarStuff);
                wall.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(wall, cell, map);
            }
        }

        [When("the ghost {string} is walled in")]
        public Task WallIn(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                Wall(ghost.Map, CellRect.CenteredOn(ghost.Position, 2).EdgeCells.ToList());
            });
        }

        [Given("the altar is sealed off by walls")]
        public Task SealAltar(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                Wall(altar.Map, altar.OccupiedRect().ExpandedBy(1).EdgeCells.ToList());
            });
        }

        [Then("no ghost has attacked anyone or damaged anything")]
        public Task Harmless(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(GhostRecorder.GhostAttacks.Count == 0,
                string.Join("; ", GhostRecorder.GhostAttacks.Take(5))));
        }

        // --- the colony shooting ---------------------------------------------------------------------

        private static Pawn Drafted(PickleContext ctx, string name)
        {
            Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
            pawn.drafter.Drafted = true;
            pawn.drafter.FireAtWill = true;
            return pawn;
        }

        [Given("{string} is drafted and free to fire")]
        public Task FreeToFire(PickleContext ctx, string name)
        {
            return OnMain(() => { Drafted(ctx, name); });
        }

        private static void Order(PickleContext ctx, Pawn pawn, JobDef def, string ghostName)
        {
            Job job = JobMaker.MakeJob(def, Present(ctx, ghostName));
            job.playerForced = true;
            ctx.Require(pawn.jobs.TryTakeOrderedJob(job, JobTag.DraftedOrder), "the order was not taken");
        }

        [When("I order {string} to shoot the ghost {string}")]
        public Task Shoot(PickleContext ctx, string name, string ghostName)
        {
            return OnMain(() => Order(ctx, Drafted(ctx, name), JobDefOf.AttackStatic, ghostName));
        }

        [When("{string} is ordered to attack the ghost {string} with fists")]
        public Task Punch(PickleContext ctx, string name, string ghostName)
        {
            return OnMain(() =>
            {
                Pawn pawn = Drafted(ctx, name);
                pawn.equipment.DestroyAllEquipment();
                Order(ctx, pawn, JobDefOf.AttackMelee, ghostName);
            });
        }

        [Given(@"a powered turret stands at \({int}, {int}\)")]
        public async Task Turret(PickleContext ctx, int x, int z)
        {
            await OnMain(() =>
            {
                GhostRecorder.Start();
                Map home = TestState.Of(ctx).Home(ctx);
                var turret = (ThingWithComps)Build(ctx, home, "Turret_MiniTurret", new IntVec3(x, 0, z));
                Battery(home, new IntVec3(x + 2, 0, z));
                Conduits(ctx, home, new IntVec3(x, 0, z), 3);
                CompRefuelable barrel = turret.GetComp<CompRefuelable>();
                barrel?.Refuel(barrel.Props.fuelCapacity);
                Of(ctx).Turret = turret;
                LoadTurret(turret);
            });
            await SwitchOn(ctx, Of(ctx).Turret);
        }

        /// <summary>With Combat Extended a turret's gun needs rounds.</summary>
        private static void LoadTurret(Thing turret)
        {
            Thing gun = Traverse.Create(turret).Field("gun").GetValue<Thing>()
                ?? Traverse.Create(turret).Property("Gun").GetValue<Thing>();
            ThingComp user = gun == null ? null : TestPawns.CompNamed(gun, "CompAmmoUser");
            if (user == null)
            {
                return;
            }
            Traverse comp = Traverse.Create(user);
            object properties = comp.Property("Props").GetValue();
            comp.Property("CurMagCount").SetValue(Traverse.Create(properties).Field("magazineSize").GetValue<int>());
        }

        private static bool HasShot(int shooter, Pawn_GhostThief ghost) =>
            GhostRecorder.Shots.Contains((shooter, ghost.thingIDNumber));

        [Then("nobody has shot at the ghost {string}")]
        public Task NobodyShot(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                int id = Ghost(ctx, name).thingIDNumber;
                ctx.Assert(!GhostRecorder.Shots.Any(s => s.Item2 == id), "somebody has shot at " + name);
            });
        }

        [Then("{string} has shot at the ghost {string}")]
        public Task PawnShot(PickleContext ctx, string name, string ghostName)
        {
            return OnMain(() => ctx.Assert(HasShot(TestState.Of(ctx).Pawn(ctx, name).thingIDNumber,
                Ghost(ctx, ghostName)), $"{name} has not shot at {ghostName}"));
        }

        [Then("the turret has shot at the ghost {string}")]
        public Task TurretShot(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Turret != null, "there is no turret");
                ctx.Assert(HasShot(Of(ctx).Turret.thingIDNumber, Ghost(ctx, name)), "the turret has not shot at " + name);
            });
        }
    }
}
