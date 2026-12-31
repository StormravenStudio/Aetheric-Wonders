using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Creatures tethered to the portal (C13): what is left of the newcomers once it has
    /// closed, what the player is told, and an elemental that did not come through.</summary>
    [PickleSteps]
    public class TetherSteps
    {
        private const float LeftBehindCells = 10f;

        private sealed class State
        {
            /// <summary>By newcomer: the map and cell it was on when noted.</summary>
            public Dictionary<int, (int map, IntVec3 cell)> Spots;

            /// <summary>Every item, corpse, building and pawn there was then.</summary>
            public readonly HashSet<int> Noted = new HashSet<int>();

            /// <summary>The bodies of the newcomers that were killed.</summary>
            public readonly List<Corpse> Bodies = new List<Corpse>();

            public readonly Dictionary<string, Pawn> Others = new Dictionary<string, Pawn>(StringComparer.OrdinalIgnoreCase);

            public HostilePawnsProperties Changed;
            public bool WasTethered;
        }

        private static readonly ConditionalWeakTable<PickleContext, State> States =
            new ConditionalWeakTable<PickleContext, State>();

        private static State Of(PickleContext ctx) => States.GetValue(ctx, _ => new State());

        [AfterScenario]
        public void RestoreTether(PickleContext ctx)
        {
            State state = Of(ctx);
            if (state.Changed != null)
            {
                state.Changed.tethered = state.WasTethered;
                state.Changed = null;
            }
        }

        private static HostilePawnsProperties Elementals(PickleContext ctx) =>
            (HostilePawnsProperties)EncounterSteps.Def(ctx, "elementals").workerProperties;

        /// <summary>Every item, corpse, building and pawn on every map, carried and held ones
        /// too.</summary>
        private static List<Thing> Everything()
        {
            var all = new List<Thing>();
            foreach (Map map in Find.Maps)
            {
                var here = new List<Thing>();
                ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.Everything), here);
                all.AddRange(here);
            }
            return all.Where(t => t.def.category == ThingCategory.Item || t.def.category == ThingCategory.Building
                || t.def.category == ThingCategory.Pawn).Distinct().ToList();
        }

        [When("I note what lies by the newcomers")]
        public Task Note(PickleContext ctx)
        {
            return OnMain(() =>
            {
                State state = Of(ctx);
                state.Spots = new Dictionary<int, (int, IntVec3)>();
                foreach (Pawn pawn in EncounterSteps.Newcomers(ctx))
                {
                    ctx.Require(pawn.MapHeld != null, pawn.LabelShort + " is on no map");
                    state.Spots[pawn.thingIDNumber] = (pawn.MapHeld.uniqueID, pawn.PositionHeld);
                }
                state.Noted.Clear();
                state.Noted.UnionWith(Everything().Select(t => t.thingIDNumber));
            });
        }

        [Then("the newcomers have vanished and left nothing behind")]
        public Task Vanished(PickleContext ctx)
        {
            return OnMain(() =>
            {
                State state = Of(ctx);
                ctx.Require(state.Spots != null, "what lies by the newcomers was not noted");
                List<Thing> all = Everything();
                var problems = new List<string>();
                foreach (Pawn pawn in EncounterSteps.Newcomers(ctx))
                {
                    int id = pawn.thingIDNumber;
                    if (all.Any(t => t is Pawn && t.thingIDNumber == id))
                    {
                        problems.Add(pawn.LabelShort + " is still on a map");
                    }
                    if (pawn.Dead)
                    {
                        problems.Add(pawn.LabelShort + " is dead");
                    }
                    if (all.Any(t => t is Corpse corpse && corpse.InnerPawn?.thingIDNumber == id))
                    {
                        problems.Add("there is a body of " + pawn.LabelShort);
                    }
                }
                foreach (Thing thing in all.Where(t => !(t is Pawn) && !state.Noted.Contains(t.thingIDNumber)))
                {
                    if (thing.MapHeld != null && state.Spots.Values.Any(s => s.map == thing.MapHeld.uniqueID
                        && s.cell.DistanceTo(thing.PositionHeld) <= LeftBehindCells))
                    {
                        problems.Add($"{thing.LabelShort} ({thing.def.defName}) lies at {thing.PositionHeld}");
                    }
                }
                ctx.Assert(problems.Count == 0, string.Join("; ", problems.Take(10)));
            });
        }

        // --- what the player is told -----------------------------------------------------------------

        private static string ClosingText(PickleContext ctx)
        {
            string label = "AW_PortalClosedLabel".Translate();
            ChoiceLetter letter = Find.Archive.ArchivablesListForReading.OfType<ChoiceLetter>()
                .LastOrDefault(l => l.Label.Resolve() == label);
            ctx.Assert(letter != null, "there is no message that the portal closed");
            return letter.Text.Resolve();
        }

        private static bool Says(string text, string word) => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;

        [Then("the message that the portal closed says that the elementals vanished with it")]
        public Task SaysVanished(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string text = ClosingText(ctx);
                ctx.Assert(Says(text, "vanish"), "the message says: " + text);
            });
        }

        [Then("the message that the portal closed says nothing about anything vanishing")]
        public Task SaysNothing(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string text = ClosingText(ctx);
                ctx.Assert(!Says(text, "vanish"), "the message says: " + text);
            });
        }

        [Then("the alert about the newcomers says that they are tethered to the portal and vanish when it closes")]
        public Task AlertSays(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<Pawn> pawns = EncounterSteps.Newcomers(ctx);
                List<ChoiceLetter> letters = Find.LetterStack.LettersListForReading.OfType<ChoiceLetter>()
                    .Where(l => l.lookTargets?.targets != null
                        && pawns.All(p => l.lookTargets.targets.Any(t => t.Thing == p)))
                    .ToList();
                ctx.Assert(letters.Count > 0, "no letter points at the newcomers");
                ctx.Assert(letters.Any(l => new[] { "tether", "vanish", "close" }.All(w => Says(l.Text.Resolve(), w))),
                    "the alert says: " + string.Join(" / ", letters.Select(l => l.Text.Resolve())));
            });
        }

        // --- down, dead, loaded ----------------------------------------------------------------------

        [When("the newcomers are knocked down")]
        public Task KnockDown(PickleContext ctx)
        {
            return OnMain(() =>
            {
                foreach (Pawn pawn in EncounterSteps.Newcomers(ctx))
                {
                    pawn.health.AddHediff(HediffDefOf.Anesthetic);
                    // Not every kind of creature can be put to sleep.
                    if (!pawn.Downed && !pawn.Dead)
                    {
                        HealthUtility.DamageUntilDowned(pawn, allowBleedingWounds: false);
                    }
                    ctx.Require(pawn.Downed && !pawn.Dead, pawn.LabelShort + " could not be knocked down");
                }
            });
        }

        [When("the newcomers are killed")]
        public Task KillThem(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<Corpse> bodies = Of(ctx).Bodies;
                bodies.Clear();
                foreach (Pawn pawn in EncounterSteps.Newcomers(ctx))
                {
                    pawn.Kill(null);
                    ctx.Require(pawn.Corpse != null && pawn.Corpse.Spawned,
                        $"the base mod's elementals leave no body when killed: {pawn.kindDef.defName} left no corpse");
                    bodies.Add(pawn.Corpse);
                }
            });
        }

        [Then("the bodies of the newcomers are still there")]
        public Task BodiesThere(PickleContext ctx)
        {
            return OnMain(() =>
            {
                List<Corpse> bodies = Of(ctx).Bodies;
                ctx.Require(bodies.Count > 0, "no newcomer was killed");
                ctx.Assert(bodies.All(b => b.Spawned), "a body is gone");
            });
        }

        [When("each of the newcomers is given {int} {string} to carry in its {word}")]
        public Task GiveToCarry(PickleContext ctx, int count, string defName, string where)
        {
            return OnMain(() =>
            {
                ctx.Require(where == "hands" || where == "pack", "hands or pack, not " + where);
                ThingDef def = DefDatabase<ThingDef>.GetNamed(defName);
                foreach (Pawn pawn in EncounterSteps.Newcomers(ctx))
                {
                    ThingOwner owner = where == "hands"
                        ? pawn.carryTracker?.innerContainer
                        : pawn.inventory?.innerContainer;
                    ctx.Require(owner != null, $"{pawn.LabelShort} has no {where} to carry in");
                    Thing thing = ThingMaker.MakeThing(def);
                    thing.stackCount = count;
                    ctx.Require(owner.TryAdd(thing) && owner.TotalStackCountOfDef(def) == count,
                        $"{pawn.LabelShort} did not take the {defName}");
                }
                TestState.Of(ctx).PlacedDefs.Add(def);
            });
        }

        [Then("{int} {string} lie on the ground at home, free to use")]
        public Task OnTheGround(PickleContext ctx, int count, string defName)
        {
            return OnMain(() =>
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamed(defName);
                int free = TestState.Of(ctx).Home(ctx).listerThings.ThingsOfDef(def)
                    .Where(t => !t.IsForbidden(Faction.OfPlayer)).Sum(t => t.stackCount);
                ctx.Assert(free == count, $"{free} {defName} lie there, free to use");
            });
        }

        // --- tethering switched off, and one from elsewhere ------------------------------------------

        [Given("the elementals are set not to be tethered to the portal")]
        public Task Untether(PickleContext ctx)
        {
            return OnMain(() =>
            {
                State state = Of(ctx);
                HostilePawnsProperties properties = Elementals(ctx);
                if (state.Changed == null)
                {
                    state.WasTethered = properties.tethered;
                    state.Changed = properties;
                }
                properties.tethered = false;
            });
        }

        [Given(@"an elemental {string} that did not come through the portal stands at \({int}, {int}\)")]
        public Task Other(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                HostilePawnsProperties properties = Elementals(ctx);
                PawnKindDef kind = properties.options
                    .Where(o => o.kind.StartsWith("TM_Lesser", StringComparison.Ordinal))
                    .Select(o => DefDatabase<PawnKindDef>.GetNamedSilentFail(o.kind))
                    .FirstOrDefault(k => k != null);
                ctx.Require(kind != null, "there is no lesser elemental");
                FactionDef factionDef = DefDatabase<FactionDef>.GetNamedSilentFail(properties.faction);
                Faction faction = factionDef == null ? null : Find.FactionManager.FirstFactionOfDef(factionDef);
                ctx.Require(faction != null, "there is no elemental faction");
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction, forceGenerateNewPawn: true));
                GenSpawn.Spawn(pawn, new IntVec3(x, 0, z), TestState.Of(ctx).Home(ctx));
                if (properties.summonedByBaseMod)
                {
                    BaseMod.Bridge.PrepareSummoned(pawn);
                }
                Of(ctx).Others[name] = pawn;
            });
        }

        [Then("the elemental {string} is still there")]
        public Task OtherThere(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                ctx.Require(Of(ctx).Others.TryGetValue(name, out Pawn pawn), $"no elemental called \"{name}\"");
                Map home = TestState.Of(ctx).Home(ctx);
                ctx.Assert((pawn.Spawned && pawn.Map == home) || (pawn.Dead && pawn.Corpse?.Map == home),
                    $"the elemental {name} is gone");
            });
        }
    }
}
