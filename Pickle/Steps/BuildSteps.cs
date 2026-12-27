using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Research, the Architect menu, the altar's cost and placing it.</summary>
    [PickleSteps]
    public class BuildSteps
    {
        [When("the research {string} is finished")]
        public Task FinishResearch(PickleContext ctx, string defName)
        {
            return OnMain(() => Finish(DefDatabase<ResearchProjectDef>.GetNamed(defName)));
        }

        private static void Finish(ResearchProjectDef project)
        {
            foreach (ResearchProjectDef before in (project.prerequisites ?? new List<ResearchProjectDef>())
                         .Concat(project.hiddenPrerequisites ?? new List<ResearchProjectDef>()))
            {
                Finish(before);
            }
            if (!project.IsFinished)
            {
                Find.ResearchManager.FinishProject(project, doCompletionDialog: false, researcher: null,
                    doCompletionLetter: false);
            }
        }

        [Given("the research {string} is not finished")]
        public Task NotFinished(PickleContext ctx, string defName)
        {
            return OnMain(() => ctx.Require(!DefDatabase<ResearchProjectDef>.GetNamed(defName).IsFinished,
                defName + " is finished already"));
        }

        [Then("the portal altar can be built from the Architect menu")]
        public Task CanBuild(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(!DebugSettings.godMode, "god mode shows everything");
                Designator_Build designator = Designator(ColonySteps.AltarDef);
                ctx.Assert(designator != null && designator.Visible, "the altar is not available");
            });
        }

        [Then("the portal altar cannot be built from the Architect menu")]
        public Task CannotBuild(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(!DebugSettings.godMode, "god mode shows everything");
                Designator_Build designator = Designator(ColonySteps.AltarDef);
                ctx.Assert(designator == null || !designator.Visible, "the altar is available");
            });
        }

        private static Designator_Build Designator(ThingDef def)
        {
            return def.designationCategory?.AllResolvedDesignators.OfType<Designator_Build>()
                .FirstOrDefault(d => d.PlacingDef == def);
        }

        [Then("the portal altar is listed with the base mod's buildings")]
        public Task ListedWithBaseMod(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ThingDef def = ColonySteps.AltarDef;
                ctx.Assert(def.designationCategory?.defName == "TM_RWoM" && Designator(def) != null,
                    "the altar is not in the base mod's category");
            });
        }

        [Then("the only research the portal altar asks for is {string}")]
        public Task OnlyResearch(PickleContext ctx, string defName)
        {
            return OnMain(() =>
            {
                List<string> asked = (ColonySteps.AltarDef.researchPrerequisites ?? new List<ResearchProjectDef>())
                    .Select(p => p.defName).ToList();
                ctx.Assert(asked.Count == 1 && asked[0] == defName, "it asks for: " + string.Join(", ", asked));
            });
        }

        [Then("the portal altar costs stone, at least one other material and building work")]
        public Task Costs(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ThingDef def = ColonySteps.AltarDef;
                List<ThingDef> stuffs = GenStuff.AllowedStuffsFor(def).ToList();
                ctx.Assert(def.costStuffCount > 0 && stuffs.Count > 0, "it costs no stone");
                List<string> others = stuffs.Where(s => s.defName == "RawMagicyte"
                        || !s.IsWithinCategory(ThingCategoryDefOf.StoneBlocks))
                    .Select(s => s.defName).ToList();
                ctx.Assert(others.Count == 0, "it can be built from: " + string.Join(", ", others));
                List<string> missing = DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.IsStuff && d.IsWithinCategory(ThingCategoryDefOf.StoneBlocks) && !stuffs.Contains(d))
                    .Select(d => d.defName).ToList();
                ctx.Assert(missing.Count == 0, "it cannot be built from: " + string.Join(", ", missing));
                ctx.Assert(def.costList?.Any(c => c.count > 0) == true, "it costs no other material");
                float work = def.GetStatValueAbstract(StatDefOf.WorkToBuild, ColonySteps.AltarStuff);
                ctx.Assert(work > 0f, "it takes no work");
            });
        }

        [Then("nothing in the portal altar's cost needs Industrial research or later to make")]
        public Task NothingIndustrial(PickleContext ctx)
        {
            return OnMain(() =>
            {
                IEnumerable<ThingDef> materials = ColonySteps.AltarDef.costList.Select(c => c.thingDef)
                    .Concat(DefDatabase<ThingDef>.AllDefsListForReading.Where(d =>
                        d.IsWithinCategory(ThingCategoryDefOf.StoneBlocks)));
                List<string> industrial = materials.Where(NeedsIndustry).Select(d => d.defName).ToList();
                ctx.Assert(industrial.Count == 0, "these need Industrial research: " + string.Join(", ", industrial));
            });
        }

        /// <summary>False for what can be had without a recipe: mined, grown, or only bought.</summary>
        private static bool NeedsIndustry(ThingDef def)
        {
            if (def.deepCommonality > 0f || DefDatabase<ThingDef>.AllDefsListForReading.Any(t =>
                    t.building?.mineableThing == def || t.plant?.harvestedThingDef == def))
            {
                return false;
            }
            List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading
                .Where(r => r.products.Any(p => p.thingDef == def)).ToList();
            return recipes.Count > 0 && recipes.All(r =>
                Industrial(r.researchPrerequisite)
                || r.researchPrerequisites?.Any(Industrial) == true
                || (r.AllRecipeUsers.Any() && r.AllRecipeUsers.All(u => u.researchPrerequisites?.Any(Industrial) == true)));
        }

        private static bool Industrial(ResearchProjectDef project)
        {
            return project != null && project.techLevel >= TechLevel.Industrial;
        }

        [Given(@"a new portal altar stands at \({int}, {int}\)")]
        public Task NewAltar(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                ColonySteps.PlaceAltar(ctx, TestState.Of(ctx).Home(ctx), new IntVec3(x, 0, z), opened: false);
            });
        }

        [Given(@"a portal altar is built at \({int}, {int}\)")]
        public Task Built(PickleContext ctx, int x, int z) => NewAltar(ctx, x, z);

        [Given(@"a portal altar is planned at \({int}, {int}\)")]
        public Task Planned(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                IntVec3 cell = new IntVec3(x, 0, z);
                ColonySteps.ClearForAltar(map, cell);
                GenConstruct.PlaceBlueprintForBuild(ColonySteps.AltarDef, cell, map, Rot4.North, Faction.OfPlayer,
                    ColonySteps.AltarStuff);
            });
        }

        [Given(@"a portal altar is half built at \({int}, {int}\)")]
        public Task HalfBuilt(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                IntVec3 cell = new IntVec3(x, 0, z);
                ColonySteps.ClearForAltar(map, cell);
                Thing frame = ThingMaker.MakeThing(ColonySteps.AltarDef.frameDef, ColonySteps.AltarStuff);
                frame.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(frame, cell, map, Rot4.North);
            });
        }

        [Then(@"placing a portal altar at \({int}, {int}\) is refused with a reason")]
        public Task Refused(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = TestState.Of(ctx).Home(ctx);
                IntVec3 cell = new IntVec3(x, 0, z);
                ColonySteps.ClearForAltar(map, cell);
                AcceptanceReport report = GenConstruct.CanPlaceBlueprintAt(ColonySteps.AltarDef, cell, Rot4.North,
                    map, stuffDef: ColonySteps.AltarStuff);
                string reason = "AW_OneAltarPerMap".Translate();
                ctx.Assert(!report.Accepted && report.Reason == reason,
                    report.Accepted ? "a second altar can be placed" : "refused for another reason: " + report.Reason);
            });
        }
    }
}
