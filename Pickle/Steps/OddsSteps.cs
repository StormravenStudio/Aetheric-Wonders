using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The odds on the open altar's card (FR-036), and the portal back's missing
    /// Deconstruct button (T080).</summary>
    [PickleSteps]
    public class OddsSteps
    {
        private const int Seed = 4171;

        /// <summary>What "under 1%" counts as when two figures are compared.</summary>
        private const float UnderOne = 0.5f;

        private static readonly ConditionalWeakTable<PickleContext, Dictionary<string, Dictionary<EncounterDef, float>>> Noted =
            new ConditionalWeakTable<PickleContext, Dictionary<string, Dictionary<EncounterDef, float>>>();

        [When("the portal has been open {float} days")]
        public Task OpenFor(PickleContext ctx, float days)
        {
            return OnMain(() =>
            {
                TestState.Of(ctx).Trip(ctx).openedTick = Find.TickManager.TicksGame
                    - (int)Math.Round(days * GenDate.TicksPerDay);
            });
        }

        [Then("the altar's card shows odds for {string}")]
        public Task Shows(PickleContext ctx, string label)
        {
            return OnMain(() => { Figure(ctx, EncounterSteps.Def(ctx, label)); });
        }

        [Then("the altar's card shows no odds for {string}")]
        public Task ShowsNot(PickleContext ctx, string label)
        {
            return OnMain(() =>
            {
                EncounterDef def = EncounterSteps.Def(ctx, label);
                string card = Card(ctx);
                ctx.Assert(!Figures(card).ContainsKey(def), "the card says: " + card);
            });
        }

        [Then("the altar's card has no odds line")]
        public Task NoLine(PickleContext ctx)
        {
            return OnMain(() => RequireNoOdds(ctx, Card(ctx)));
        }

        [Then("the portal back's card shows no odds")]
        public Task PortalBackNone(PickleContext ctx)
        {
            return OnMain(() => RequireNoOdds(ctx, TestState.Of(ctx).PortalBack(ctx).GetInspectString()));
        }

        [When("I note the odds on the altar's card as {string}")]
        public Task Note(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                string card = Card(ctx);
                Dictionary<EncounterDef, float> figures = Figures(card);
                ctx.Require(figures.Count > 0, "the card has no odds: " + card);
                Noted.GetValue(ctx, _ => new Dictionary<string, Dictionary<EncounterDef, float>>())[name] = figures;
            });
        }

        [Then("the odds of {string} noted as {string} are higher than noted as {string}")]
        public Task Higher(PickleContext ctx, string label, string higher, string lower)
        {
            return OnMain(() =>
            {
                EncounterDef def = EncounterSteps.Def(ctx, label);
                float high = NotedFigure(ctx, def, higher);
                float low = NotedFigure(ctx, def, lower);
                ctx.Assert(high > low, $"the figures are {high} and {low}");
            });
        }

        [Then("the altar's card says under 1% for {string}")]
        public Task SaysUnderOne(PickleContext ctx, string label)
        {
            return OnMain(() =>
            {
                float figure = Figure(ctx, EncounterSteps.Def(ctx, label));
                ctx.Assert(figure == UnderOne, "the card says: " + Card(ctx));
            });
        }

        /// <summary>Plays the coming hours over and over with the rolls the game itself makes,
        /// and asks nothing of whatever works out the figure that is shown.</summary>
        [Then("the altar's card odds of {string} match {int} simulated days of hourly rolls, within {float} points",
            TimeoutSeconds = 600)]
        public Task MatchRolls(PickleContext ctx, string label, int days, float points)
        {
            return OnMain(() =>
            {
                EncounterDef def = EncounterSteps.Def(ctx, label);
                float figure = Figure(ctx, def);
                PortalTrip trip = TestState.Of(ctx).Trip(ctx);
                int hoursPast = (Find.TickManager.TicksGame - trip.openedTick) / GenDate.TicksPerHour;
                // The portal closes before the roll that falls on its closing tick.
                int hours = Math.Min(24, (trip.TicksLeft - 1) / GenDate.TicksPerHour);
                int step = EncounterScheduler.StepFor(trip);
                int withStart = 0;
                Rand.PushState(Seed);
                try
                {
                    for (int day = 0; day < days; day++)
                    {
                        for (int hour = 1; hour <= hours; hour++)
                        {
                            float age = (hoursPast + hour) * GenDate.TicksPerHour / (float)GenDate.TicksPerDay;
                            if (EncounterScheduler.Roll(def, trip, age, step, out _))
                            {
                                withStart++;
                                break;
                            }
                        }
                    }
                }
                finally
                {
                    Rand.PopState();
                }
                float share = withStart * 100f / days;
                bool matches = figure == UnderOne ? share <= 1f + points : Math.Abs(share - figure) <= points;
                ctx.Assert(matches, $"the card says {(figure == UnderOne ? "under 1" : figure.ToString("F0"))}%, "
                    + $"{share:F2}% of {days} days had a start in {hours} hours");
            });
        }

        /// <summary>How often visitors come (C12): whole trips, rolled hour by hour as the game
        /// rolls them, at upgrade step 0.</summary>
        [Then("the {string} encounter over {int} simulated three-day trips of hourly rolls starts on {float} to {float} percent of days, rising from day to day, and in {float} to {float} percent of trips",
            TimeoutSeconds = 600)]
        public Task TripOdds(PickleContext ctx, string label, int trips, float dayLow, float dayHigh,
            float tripLow, float tripHigh)
        {
            return OnMain(() =>
            {
                EncounterDef def = EncounterSteps.Def(ctx, label);
                PortalTrip trip = TestState.Of(ctx).Trip(ctx);
                // The portal closes before the roll on its closing tick, hour 72.
                const int LastHour = 71;
                var days = new int[3];
                int any = 0;
                Rand.PushState(Seed);
                try
                {
                    for (int i = 0; i < trips; i++)
                    {
                        bool started = false;
                        for (int day = 0; day < days.Length; day++)
                        {
                            int end = Math.Min((day + 1) * 24, LastHour);
                            for (int hour = day * 24 + 1; hour <= end; hour++)
                            {
                                if (EncounterScheduler.Roll(def, trip, hour / 24f, 0, out _))
                                {
                                    days[day]++;
                                    started = true;
                                    break;
                                }
                            }
                        }
                        if (started)
                        {
                            any++;
                        }
                    }
                }
                finally
                {
                    Rand.PopState();
                }
                float[] shares = days.Select(d => d * 100f / trips).ToArray();
                float mean = shares.Average();
                float share = any * 100f / trips;
                ctx.Assert(mean >= dayLow && mean <= dayHigh && shares[1] > shares[0] && shares[2] > shares[1]
                        && share >= tripLow && share <= tripHigh,
                    $"starts on {shares[0]:F2}%, {shares[1]:F2}% and {shares[2]:F2}% of days 1 to 3, "
                        + $"and in {share:F2}% of trips");
            });
        }

        [Then("reading the altar's card {int} times leaves the game's random state unchanged")]
        public Task ReadingIsQuiet(PickleContext ctx, int times)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                float untouched = NextAfter(() => { });
                float read = NextAfter(() =>
                {
                    for (int i = 0; i < times; i++)
                    {
                        altar.ForgetOdds();
                        altar.GetInspectString();
                    }
                });
                ctx.Assert(read == untouched, $"the next random number is {read} after reading, {untouched} without");
            });
        }

        /// <summary>Walls all round the portal back, so that nothing has a cell to arrive on
        /// there.</summary>
        [When("the portal back is walled in")]
        public Task WallIn(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
                Map map = portalBack.Map;
                CellRect footprint = portalBack.OccupiedRect();
                foreach (IntVec3 cell in footprint.ExpandedBy(1).Cells.Where(c => !footprint.Contains(c) && c.InBounds(map)))
                {
                    GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.Steel), cell, map);
                }
            });
        }

        // --- no Deconstruct button -----------------------------------------------------------------------

        [Then("the portal back offers no Deconstruct button")]
        public Task NoDeconstructButton(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = PortalBackInView(ctx);
                string label = "DesignatorDeconstruct".Translate();
                List<Command> buttons = portalBack.GetGizmos().OfType<Command>().ToList();
                foreach (Designator designator in Find.ReverseDesignatorDatabase.AllDesignators)
                {
                    Command_Action button = designator.CreateReverseDesignationGizmo(portalBack);
                    if (button == null)
                    {
                        continue;
                    }
                    ctx.Assert(!(designator is Designator_Deconstruct), "there is a Deconstruct button: " + button.defaultDesc);
                    buttons.Add(button);
                }
                ctx.Assert(buttons.All(b => b.defaultLabel == null
                        || b.defaultLabel.IndexOf(label, StringComparison.OrdinalIgnoreCase) < 0),
                    "its buttons are: " + string.Join(", ", buttons.Select(b => b.defaultLabel)));
            });
        }

        [Then("a deconstruct designation on the portal back is refused")]
        public Task DesignationRefused(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalBack portalBack = PortalBackInView(ctx);
                var designator = new Designator_Deconstruct();
                ctx.Assert(!designator.CanDesignateThing(portalBack).Accepted, "the game would designate it");
                ctx.Assert(portalBack.OccupiedRect().Cells.All(c => !designator.CanDesignateCell(c).Accepted),
                    "one of its cells can be designated");
            });
        }

        private static Building_PortalBack PortalBackInView(PickleContext ctx)
        {
            ctx.Require(!DebugSettings.godMode, "god mode is on");
            Building_PortalBack portalBack = TestState.Of(ctx).PortalBack(ctx);
            Current.Game.CurrentMap = portalBack.Map;
            return portalBack;
        }

        // --- reading the card ----------------------------------------------------------------------------

        private static float NextAfter(Action work)
        {
            Rand.PushState(Seed);
            try
            {
                work();
                return Rand.Value;
            }
            finally
            {
                Rand.PopState();
            }
        }

        private static string Card(PickleContext ctx) => TestState.Of(ctx).Altar(ctx).GetInspectString();

        /// <summary>The fixed text that each form of the odds line starts with.</summary>
        private static IEnumerable<string> Starts()
        {
            yield return "AW_AltarOdds".Translate(string.Empty).Resolve().Trim();
            yield return "AW_AltarOddsClosing".Translate(string.Empty).Resolve().Trim();
        }

        /// <summary>The figures in percent on the card's odds line; empty without one.</summary>
        private static Dictionary<EncounterDef, float> Figures(string card)
        {
            var figures = new Dictionary<EncounterDef, float>();
            foreach (string line in card.Split('\n').Select(l => l.Trim()))
            {
                string start = Starts().FirstOrDefault(s => line.StartsWith(s, StringComparison.OrdinalIgnoreCase));
                if (start == null)
                {
                    continue;
                }
                foreach (string entry in line.Substring(start.Length).Split(',').Select(e => e.Trim()))
                {
                    foreach (EncounterDef def in DefDatabase<EncounterDef>.AllDefsListForReading)
                    {
                        // The game may capitalise the first name after the colon.
                        if (!entry.StartsWith(def.label + " ", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        string figure = entry.Substring(def.label.Length + 1);
                        figures[def] = string.Equals(figure, "AW_AltarOddsUnderOne".Translate().Resolve(),
                                StringComparison.OrdinalIgnoreCase)
                            ? UnderOne
                            : float.Parse(figure.TrimEnd('%'), CultureInfo.InvariantCulture);
                    }
                }
            }
            return figures;
        }

        private static float Figure(PickleContext ctx, EncounterDef def)
        {
            string card = Card(ctx);
            ctx.Assert(Figures(card).TryGetValue(def, out float figure), $"no odds for {def.label} on the card: {card}");
            return figure;
        }

        private static float NotedFigure(PickleContext ctx, EncounterDef def, string name)
        {
            float figure = 0f;
            ctx.Require(Noted.TryGetValue(ctx, out Dictionary<string, Dictionary<EncounterDef, float>> notes)
                    && notes.TryGetValue(name, out Dictionary<EncounterDef, float> figures)
                    && figures.TryGetValue(def, out figure),
                $"no odds of {def.label} were noted as \"{name}\"");
            return figure;
        }

        private static void RequireNoOdds(PickleContext ctx, string card)
        {
            card = card ?? string.Empty;
            bool none = Starts().All(s => card.IndexOf(s, StringComparison.OrdinalIgnoreCase) < 0)
                && DefDatabase<EncounterDef>.AllDefsListForReading.All(
                    d => card.IndexOf(d.label + " ", StringComparison.OrdinalIgnoreCase) < 0);
            ctx.Assert(none, "the card says: " + card);
        }
    }
}
