using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Mages, psycasters, channelling, meditating and the altar's progress.</summary>
    [PickleSteps]
    public class ChargeSteps
    {
        /// <summary>Ticks a new mage gets for the base mod to set them up.</summary>
        private const int SettingUpTicks = 600;

        /// <summary>More than the base mod's slowest setting up step, which is every 60 ticks.</summary>
        private const int SettledTicks = 130;

        private sealed class Notes
        {
            public float Progress;
            public readonly Dictionary<string, float> Rises = new Dictionary<string, float>();
        }

        private static readonly ConditionalWeakTable<PickleContext, Notes> Noted =
            new ConditionalWeakTable<PickleContext, Notes>();

        private static Notes NotesOf(PickleContext ctx) => Noted.GetValue(ctx, _ => new Notes());

        private static Building_PortalAltar Altar(PickleContext ctx) => TestState.Of(ctx).Altar(ctx);

        private static float Progress(PickleContext ctx) => Altar(ctx).BarFraction * 100f;

        // --- who can charge ----------------------------------------------------------------------

        [Given("{string} is a mage with full mana", TimeoutSeconds = 120)]
        public async Task Mage(PickleContext ctx, string name)
        {
            int magicPriority = 0;
            bool isNew = await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                if (BaseMod.Bridge.HasMana(pawn))
                {
                    return false;
                }
                // So that they don't start on the altar while being set up.
                if (pawn.workSettings.EverWork)
                {
                    magicPriority = pawn.workSettings.GetPriority(MagicWork);
                    pawn.workSettings.SetPriority(MagicWork, 0);
                }
                pawn.story.traits.GainTrait(new Trait(DefDatabase<TraitDef>.GetNamed("InnerFire")));
                // The base mod remembers its first answer to "is this a mage".
                Traverse.Create(MagicComp(ctx, pawn)).Field("initializedIsMagicUser").SetValue(false);
                return true;
            });
            if (isNew)
            {
                bool ready = await TickUntil(ctx, SettingUpTicks, () =>
                {
                    Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                    return BaseMod.Bridge.HasMana(pawn)
                        && Traverse.Create(MagicComp(ctx, pawn)).Field("firstTick").GetValue<bool>();
                });
                await OnMain(() => ctx.Require(ready, name + " did not become a mage"));
                await TickUntil(ctx, SettledTicks, () => false);
            }
            await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                if (isNew && pawn.workSettings.EverWork)
                {
                    pawn.workSettings.SetPriority(MagicWork, magicPriority);
                }
                TestPawns.FillNeeds(pawn);
                Need mana = ManaNeed(ctx, pawn);
                mana.CurLevel = mana.MaxLevel;
                ctx.Require(JobDriver_ChannelMana.HasFullMana(pawn), name + " does not have full mana");
            });
        }

        private static WorkTypeDef MagicWork => DefDatabase<WorkTypeDef>.GetNamed("TM_Magic");

        private static ThingComp MagicComp(PickleContext ctx, Pawn pawn)
        {
            ThingComp comp = pawn.AllComps.FirstOrDefault(c => c.GetType().FullName == "TorannMagic.CompAbilityUserMagic");
            ctx.Require(comp != null, pawn.LabelShort + " has no magic comp of the base mod");
            return comp;
        }

        private static Need ManaNeed(PickleContext ctx, Pawn pawn)
        {
            Need mana = pawn.needs.AllNeeds.FirstOrDefault(n => n.def.defName == "TM_Mana");
            ctx.Require(mana != null, pawn.LabelShort + " has no mana");
            return mana;
        }

        [Given("{string} is a psycaster with no meditation focus type")]
        public Task PsycasterWithoutFocus(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = MakePsycaster(ctx, name);
                // Every backstory leaves some type open, so the game's own cache of who can use
                // what is told that this one can use none.
                var cache = AccessTools.Field(typeof(MeditationFocusTypeAvailabilityCache), "pawnCanUseMeditationTypeCached")
                    .GetValue(null) as Dictionary<Pawn, Dictionary<MeditationFocusDef, bool>>;
                ctx.Require(cache != null, "the game's cache of meditation focus types is not there");
                cache[pawn] = DefDatabase<MeditationFocusDef>.AllDefsListForReading.ToDictionary(d => d, _ => false);
                ctx.Require(!MeditationUtility.FocusTypesAvailableForPawn(pawn).Any(), name + " still has a focus type");
            });
        }

        [Given("{string} is a psycaster with the usual meditation focus")]
        public Task Psycaster(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = MakePsycaster(ctx, name);
                ctx.Require(MeditationUtility.FocusTypesAvailableForPawn(pawn).Any(), name + " has no focus type");
            });
        }

        private static Pawn MakePsycaster(PickleContext ctx, string name)
        {
            ctx.Require(ModsConfig.RoyaltyActive, "psycasters need Royalty");
            Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
            pawn.ChangePsylinkLevel(1, sendLetter: false);
            ctx.Require(pawn.HasPsylink, name + " got no psylink");
            TestPawns.FillNeeds(pawn);
            return pawn;
        }

        [When("the mana of {string} is set to {int} percent")]
        public Task SetMana(PickleContext ctx, string name, int percent)
        {
            return OnMain(() =>
            {
                Need mana = ManaNeed(ctx, TestState.Of(ctx).Pawn(ctx, name));
                mana.CurLevel = mana.MaxLevel * percent / 100f;
            });
        }

        [Then("the mana of {string} is between {int} and {int} percent")]
        public Task Mana(PickleContext ctx, string name, int low, int high)
        {
            return OnMain(() =>
            {
                Need mana = ManaNeed(ctx, TestState.Of(ctx).Pawn(ctx, name));
                float percent = mana.CurLevel / mana.MaxLevel * 100f;
                ctx.Assert(percent >= low - 0.5f && percent <= high + 0.5f, $"the mana of {name} is {percent} percent");
            });
        }

        [Given("{string} does only the work {string}")]
        public Task OnlyWork(PickleContext ctx, string name, string works)
        {
            return OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                if (!pawn.workSettings.EverWork)
                {
                    pawn.workSettings.EnableAndInitialize();
                }
                pawn.workSettings.DisableAll();
                foreach (string work in TestState.Names(works))
                {
                    WorkTypeDef def = DefDatabase<WorkTypeDef>.GetNamed(work);
                    ctx.Require(!pawn.WorkTypeIsDisabled(def), $"{name} can't do {work}");
                    pawn.workSettings.SetPriority(def, 3);
                }
                pawn.drafter.Drafted = false;
                pawn.jobs.StopAll();
            });
        }

        [Given("mage charging is switched {word} at the altar")]
        public Task SwitchMageCharging(PickleContext ctx, string word)
        {
            return OnMain(() =>
            {
                ctx.Require(word == "on" || word == "off", "on or off, not " + word);
                Altar(ctx).MagesMayCharge = word == "on";
            });
        }

        // --- orders ------------------------------------------------------------------------------

        [When("everyone in {string} is ordered to channel at the altar")]
        public Task OrderChannel(PickleContext ctx, string names)
        {
            return OnMain(() => Order(ctx, names, "AW_Channel", "AW_ChannelMana"));
        }

        [When("everyone in {string} is ordered to meditate at the altar")]
        public Task OrderMeditate(PickleContext ctx, string names)
        {
            return OnMain(() => Order(ctx, names, "AW_Meditate", "AW_MeditateAtAltar"));
        }

        private static void Order(PickleContext ctx, string names, string optionKey, string jobDefName)
        {
            Building_PortalAltar altar = Altar(ctx);
            string label = optionKey.Translate();
            foreach (Pawn pawn in TestState.Of(ctx).PawnList(ctx, names))
            {
                // Still at it from an earlier order.
                if (pawn.CurJobDef?.defName == jobDefName)
                {
                    continue;
                }
                pawn.drafter.Drafted = false;
                List<FloatMenuOption> options = altar.GetFloatMenuOptions(pawn).ToList();
                FloatMenuOption option = options.FirstOrDefault(o => !o.Disabled
                    && o.Label.StartsWith(label, StringComparison.Ordinal));
                ctx.Assert(option != null, $"{pawn.LabelShort} can't be ordered: "
                    + string.Join("; ", options.Select(o => o.Label)));
                option.action();
                ctx.Assert(pawn.CurJobDef?.defName == jobDefName, $"{pawn.LabelShort} did not take the order");
            }
        }

        [Then("the altar refuses to let {string} channel, and says why")]
        public Task RefusesToChannel(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                List<FloatMenuOption> options = Altar(ctx)
                    .GetFloatMenuOptions(TestState.Of(ctx).Pawn(ctx, name)).ToList();
                string order = "AW_Channel".Translate();
                string refusal = "AW_CannotChannel".Translate(string.Empty);
                ctx.Assert(!options.Any(o => !o.Disabled && o.Label.StartsWith(order, StringComparison.Ordinal)),
                    name + " can be ordered to channel");
                ctx.Assert(options.Any(o => o.Disabled && o.Label.Length > refusal.Length
                    && o.Label.StartsWith(refusal, StringComparison.Ordinal)), "the altar does not say why");
            });
        }

        [When("everyone in {string} is interrupted and drafted")]
        public Task Interrupt(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                foreach (Pawn pawn in TestState.Of(ctx).PawnList(ctx, names))
                {
                    pawn.jobs.StopAll();
                    pawn.drafter.Drafted = true;
                }
            });
        }

        // --- what they are doing ------------------------------------------------------------------

        private static bool Channelling(PickleContext ctx, string name)
        {
            return TestState.Of(ctx).Pawn(ctx, name).CurJobDef?.defName == "AW_ChannelMana";
        }

        [Then("{string} is channelling")]
        public Task IsChannelling(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(Channelling(ctx, name), name + " is not channelling"));
        }

        [Then("{string} is not channelling")]
        public Task IsNotChannelling(PickleContext ctx, string name)
        {
            return OnMain(() => ctx.Assert(!Channelling(ctx, name), name + " is channelling"));
        }

        [When("the game runs until {string} is channelling, at most {int} ticks", TimeoutSeconds = 400)]
        public async Task UntilChannelling(PickleContext ctx, string name, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => Channelling(ctx, name));
            await OnMain(() => ctx.Assert(done, name + " did not start channelling"));
        }

        [When("the game runs until {string} is not channelling, at most {int} ticks", TimeoutSeconds = 400)]
        public async Task UntilNotChannelling(PickleContext ctx, string name, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => !Channelling(ctx, name));
            await OnMain(() => ctx.Assert(done, name + " did not stop channelling"));
        }

        // --- progress and the opening ---------------------------------------------------------------

        [When("I note the altar's progress")]
        public Task Note(PickleContext ctx)
        {
            return OnMain(() => { NotesOf(ctx).Progress = Progress(ctx); });
        }

        [Then("the altar's progress has risen")]
        public Task Risen(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Progress(ctx) > NotesOf(ctx).Progress + 0.001f,
                $"the altar's progress is {Progress(ctx)} percent, noted {NotesOf(ctx).Progress}"));
        }

        [Then("the altar's progress is unchanged")]
        public Task Unchanged(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Math.Abs(Progress(ctx) - NotesOf(ctx).Progress) < 0.001f,
                $"the altar's progress is {Progress(ctx)} percent, noted {NotesOf(ctx).Progress}"));
        }

        [When("I record the altar's rise as {string}")]
        public Task Record(PickleContext ctx, string key)
        {
            return OnMain(() => { NotesOf(ctx).Rises[key] = Progress(ctx) - NotesOf(ctx).Progress; });
        }

        [Then("the rise {string} is larger than the rise {string}")]
        public Task Larger(PickleContext ctx, string larger, string smaller)
        {
            return OnMain(() =>
            {
                Dictionary<string, float> rises = NotesOf(ctx).Rises;
                ctx.Require(rises.ContainsKey(larger) && rises.ContainsKey(smaller), "a rise was not recorded");
                ctx.Assert(rises[larger] > rises[smaller],
                    $"\"{larger}\" rose {rises[larger]}, \"{smaller}\" {rises[smaller]}");
            });
        }

        [When("the game runs until the altar is opened, at most {int} ticks", TimeoutSeconds = 400)]
        public async Task UntilOpened(PickleContext ctx, int ticks)
        {
            bool done = await TickUntil(ctx, ticks, () => Altar(ctx).Opened);
            await OnMain(() => ctx.Assert(done, $"the altar did not open; {Progress(ctx)} percent"));
        }

        [Then("the altar is opened")]
        public Task IsOpened(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Altar(ctx).Opened, "the altar is not opened"));
        }

        [Then("the player was told that the portal has torn open")]
        public Task ToldTornOpen(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string label = "AW_TornOpenLabel".Translate();
                ctx.Assert(Find.LetterStack.LettersListForReading.Any(l => l.Label.Resolve() == label),
                    "there is no message about it");
            });
        }

        [Then("the altar's inspect text says what the first opening needs and how far along it is")]
        public Task InspectFirstOpening(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = Altar(ctx);
                string text = altar.GetInspectString();
                string progress = "AW_AltarNotOpened".Translate(altar.BarFraction.ToStringPercent("F0"));
                string needs = ModsConfig.RoyaltyActive
                    ? "AW_AltarNeedsMagesOrPsycasters".Translate()
                    : "AW_AltarNeedsMages".Translate();
                ctx.Assert(text.Contains(progress) && text.Contains(needs), "the altar says: " + text);
            });
        }
    }
}
