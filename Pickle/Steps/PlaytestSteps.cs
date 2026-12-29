using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>From the first playtest: the build card, a drafted creature of another mod, the
    /// opening message's line, and closing leaving the altar allowed.</summary>
    [PickleSteps]
    public class PlaytestSteps
    {
        private static readonly ConditionalWeakTable<PickleContext, Dictionary<string, bool>> Toggles =
            new ConditionalWeakTable<PickleContext, Dictionary<string, bool>>();

        [Then("the portal altar's build card shows {int} work when built of granite")]
        public Task BuildCard(PickleContext ctx, int shown)
        {
            return OnMain(() =>
            {
                float work = ColonySteps.AltarDef.GetStatValueAbstract(StatDefOf.WorkToBuild, ColonySteps.AltarStuff);
                string card = StatDefOf.WorkToBuild.ValueToString(work);
                ctx.Assert(card == shown.ToString(), $"the card shows {card}");
            });
        }

        // --- a drafted creature like another mod's ----------------------------------------------------

        [Given("a drafted creature {string} like another mod's stands at \\({int}, {int}\\)")]
        public Task DraftedCreature(PickleContext ctx, string name, int x, int z)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Pawn pawn = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Monkey"), Faction.OfPlayer);
                TestPawns.FillNeeds(pawn);
                GenSpawn.Spawn(pawn, new IntVec3(x, 0, z), state.Home(ctx));
                DraftableCreatures.Add(pawn);
                pawn.drafter.Drafted = true;
                state.Pawns[name] = pawn.thingIDNumber;
            });
        }

        /// <summary>A right-click on the rim of the drawn puddle, beyond the cells it stands on,
        /// which is where a creature standing on it leaves the player to click.</summary>
        [When("{string} takes the portal back's enter option")]
        public Task TakeEnterBack(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                Building_PortalBack portalBack = state.PortalBack(ctx);
                Current.Game.CurrentMap = portalBack.Map;
                Vector3 rim = portalBack.DrawPos + new Vector3(portalBack.def.graphicData.drawSize.x / 2f - 0.2f, 0f, 0f);
                ctx.Require(!portalBack.OccupiedRect().Contains(rim.ToIntVec3()), "the click is on the puddle's own cells");
                List<FloatMenuOption> options = FloatMenuMakerMap.GetOptions(state.PawnList(ctx, names), rim, out _);
                List<FloatMenuOption> enter = options.Where(o => !o.Disabled
                    && o.Label.StartsWith(portalBack.EnterString, StringComparison.Ordinal)).ToList();
                ctx.Assert(enter.Count == 1,
                    $"{enter.Count} options to enter: " + string.Join("; ", options.Select(o => o.Label)));
                enter[0].action();
            });
        }

        // --- the opening message's line ---------------------------------------------------------------

        [Then("the opening message carries one of the far side lines that fit its land and temperature")]
        public Task CarriesLine(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string label = "AW_PortalOpenedLabel".Translate();
                ChoiceLetter letter = Find.LetterStack.LettersListForReading.OfType<ChoiceLetter>()
                    .LastOrDefault(l => l.Label.Resolve() == label);
                ctx.Assert(letter != null, "there is no opening message");
                string text = letter.Text.Resolve();
                Map far = TestState.Of(ctx).Far(ctx);
                ctx.Assert(FarSideLineDef.Fitting(far.Biome, far.mapTemperature.OutdoorTemp)
                    .Any(line => text.Contains(line.description)), "no fitting line in: " + text);
            });
        }

        [Then("every land the portal can open onto has a far side line at {int} degrees")]
        public Task EveryLand(PickleContext ctx, int degrees)
        {
            return OnMain(() =>
            {
                List<string> without = Lands().Where(b => !FarSideLineDef.Fitting(b, degrees).Any())
                    .Select(b => b.defName).ToList();
                ctx.Assert(without.Count == 0, "no line for: " + string.Join(", ", without));
            });
        }

        [Then("no far side line at {int} degrees uses the words {string}")]
        public Task NoWordsAt(PickleContext ctx, int degrees, string words)
        {
            return OnMain(() => RequireNone(ctx, Lands().SelectMany(b => FarSideLineDef.Fitting(b, degrees)), words));
        }

        [Then("no far side line for {string} at any temperature uses the words {string}")]
        public Task NoWordsFor(PickleContext ctx, string land, string words)
        {
            return OnMain(() =>
            {
                BiomeDef biome = DefDatabase<BiomeDef>.GetNamed(land);
                RequireNone(ctx, DefDatabase<FarSideLineDef>.AllDefsListForReading.Where(l => l.FitsLand(biome)), words);
            });
        }

        private static IEnumerable<BiomeDef> Lands()
        {
            return DefDatabase<BiomeDef>.AllDefsListForReading.Where(b => b.implemented && b.canBuildBase);
        }

        /// <summary>The words are matched from the start of a word.</summary>
        private static void RequireNone(PickleContext ctx, IEnumerable<FarSideLineDef> lines, string words)
        {
            Regex untrue = new Regex("\\b(" + string.Join("|", words.Split(',').Select(w => Regex.Escape(w.Trim()))) + ")",
                RegexOptions.IgnoreCase);
            List<FarSideLineDef> checkedLines = lines.Distinct().ToList();
            ctx.Require(checkedLines.Count > 0, "there is no line to check");
            List<string> bad = checkedLines.Where(l => untrue.IsMatch(l.description))
                .Select(l => l.description).ToList();
            ctx.Assert(bad.Count == 0, "untrue there: " + string.Join(" | ", bad));
        }

        // --- the way home's button ---------------------------------------------------------------------

        [Then("the portal back has the button {string}")]
        public Task HasButton(PickleContext ctx, string label)
        {
            return OnMain(() => { PortalBackButton(ctx, label); });
        }

        [When("I press the portal back's button {string}")]
        public async Task PressButton(PickleContext ctx, string label)
        {
            await OnMain(() => PortalBackButton(ctx, label).action());
            await ctx.WaitFrames(5);
        }

        [Then("the view is on the altar with the altar selected")]
        public Task ViewOnAltar(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                ctx.Assert(Find.CurrentMap == altar.Map, "the view is not on the home side");
                ctx.Assert(Find.Selector.SingleSelectedThing == altar, "the altar is not selected");
                IntVec3 at = Find.CameraDriver.MapPosition;
                ctx.Assert((at - altar.Position).LengthHorizontal <= 4f, $"the camera is at {at}, the altar at {altar.Position}");
            });
        }

        private static Command_Action PortalBackButton(PickleContext ctx, string label)
        {
            List<Command_Action> buttons = TestState.Of(ctx).PortalBack(ctx).GetGizmos().OfType<Command_Action>().ToList();
            Command_Action button = buttons.FirstOrDefault(b => b.defaultLabel == label);
            ctx.Assert(button != null, "its buttons are: " + string.Join(", ", buttons.Select(b => b.defaultLabel)));
            return button;
        }

        // --- the light ---------------------------------------------------------------------------------

        [Then("the altar casts no light")]
        public async Task NoLight(PickleContext ctx)
        {
            await ctx.WaitFrames(3);
            await OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                ctx.Assert(!altar.GetComp<CompGlower>().Glows, "its light is on");
                List<IntVec3> lit = Around(altar).Where(c => LampGlow(altar.Map, c) > 0f).ToList();
                ctx.Assert(lit.Count == 0, $"there is light on {lit.Count} cells around it");
            });
        }

        [Then("the altar casts a faint golden light, too weak for crops")]
        public async Task AltarLight(PickleContext ctx)
        {
            await ctx.WaitFrames(3);
            await OnMain(() => RequireFaintGold(ctx, TestState.Of(ctx).Altar(ctx)));
        }

        [Then("the portal back casts a faint golden light, too weak for crops")]
        public async Task PortalBackLight(PickleContext ctx)
        {
            await ctx.WaitFrames(3);
            await OnMain(() => RequireFaintGold(ctx, TestState.Of(ctx).PortalBack(ctx)));
        }

        /// <summary>The light without the sky.</summary>
        private static float LampGlow(Map map, IntVec3 cell) => map.glowGrid.GroundGlowAt(cell, ignoreSky: true);

        private static IEnumerable<IntVec3> Around(Thing thing)
        {
            return thing.OccupiedRect().ExpandedBy(2).ClipInsideMap(thing.Map).Cells;
        }

        private static void RequireFaintGold(PickleContext ctx, Thing thing)
        {
            Map map = thing.Map;
            ctx.Assert(thing.TryGetComp<CompGlower>().Glows, "its light is off");
            Color32 colour = map.glowGrid.VisualGlowAt(thing.Position);
            ctx.Assert(colour.r > colour.g && colour.g > colour.b, $"the light there is {colour.r}, {colour.g}, {colour.b}");
            float brightest = Around(thing).Max(c => LampGlow(map, c));
            float cropsNeed = new PlantProperties().growMinGlow;
            ctx.Assert(brightest > 0f && brightest < cropsNeed,
                $"the brightest cell has {brightest}, crops need {cropsNeed}");
        }

        // --- the altar's buttons ----------------------------------------------------------------------

        [Given("I note the altar's on-off buttons")]
        public Task NoteToggles(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Dictionary<string, bool> noted = ReadToggles(ctx);
                ctx.Require(noted.Count > 0, "the altar has no on-off button");
                Toggles.AddOrUpdate(ctx, noted);
            });
        }

        [Then("the altar's on-off buttons are as noted")]
        public Task TogglesAsNoted(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(Toggles.TryGetValue(ctx, out Dictionary<string, bool> noted), "nothing was noted");
                Dictionary<string, bool> now = ReadToggles(ctx);
                ctx.Assert(now.Count == noted.Count && noted.All(n => now.TryGetValue(n.Key, out bool on) && on == n.Value),
                    "they are now: " + string.Join(", ", now.Select(n => n.Key + (n.Value ? " on" : " off"))));
            });
        }

        [Then("the altar is not forbidden")]
        public Task NotForbidden(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!TestState.Of(ctx).Altar(ctx).IsForbidden(Faction.OfPlayer),
                "the altar is forbidden"));
        }

        private static Dictionary<string, bool> ReadToggles(PickleContext ctx)
        {
            return TestState.Of(ctx).Altar(ctx).GetGizmos().OfType<Command_Toggle>()
                .ToDictionary(t => t.defaultLabel, t => t.isActive());
        }
    }

    /// <summary>Stands in for another mod that lets a creature be drafted and ordered about.</summary>
    internal static class DraftableCreatures
    {
        private static readonly ConditionalWeakTable<Pawn, object> Creatures = new ConditionalWeakTable<Pawn, object>();
        private static bool patched;

        public static void Add(Pawn pawn)
        {
            if (!patched)
            {
                var harmony = new Harmony("AethericWonders.Steps.DraftableCreatures");
                harmony.Patch(
                    AccessTools.PropertyGetter(typeof(Pawn), nameof(Pawn.CanTakeOrder)),
                    postfix: new HarmonyMethod(typeof(DraftableCreatures), nameof(CanTakeOrder)));
                // The game drops an animal's drafter when it despawns (as it does on a trip
                // through the portal) and only gives it back to people and colony mechs.
                harmony.Patch(
                    AccessTools.Method(typeof(PawnComponentsUtility), nameof(PawnComponentsUtility.AddComponentsForSpawn)),
                    postfix: new HarmonyMethod(typeof(DraftableCreatures), nameof(GiveDrafter)));
                patched = true;
            }
            pawn.drafter ??= new Pawn_DraftController(pawn);
            Creatures.AddOrUpdate(pawn, null);
        }

        private static void GiveDrafter(Pawn pawn)
        {
            if (Creatures.TryGetValue(pawn, out _))
            {
                pawn.drafter ??= new Pawn_DraftController(pawn);
            }
        }

        private static void CanTakeOrder(Pawn __instance, ref bool __result)
        {
            __result |= Creatures.TryGetValue(__instance, out _);
        }
    }
}
