using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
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
            public readonly Dictionary<string, int> Estimates = new Dictionary<string, int>();
            public float LastFillDays = -1f;
            public readonly Dictionary<string, float> Fills = new Dictionary<string, float>();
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
            bool held = false;
            bool isNew = await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                if (BaseMod.Bridge.HasMana(pawn))
                {
                    return false;
                }
                // Becoming a mage takes hundreds of ticks. Drafted, they stay on their cell
                // meanwhile and don't wander off, through a door among other places.
                if (pawn.Spawned && pawn.drafter != null && !pawn.Downed && !pawn.Drafted)
                {
                    pawn.drafter.Drafted = true;
                    held = true;
                }
                // So that they don't start on the altar while being set up.
                if (pawn.workSettings.EverWork)
                {
                    magicPriority = pawn.workSettings.GetPriority(MagicWork);
                    pawn.workSettings.SetPriority(MagicWork, 0);
                }
                pawn.story.traits.GainTrait(new Trait(DefDatabase<TraitDef>.GetNamed("InnerFire")));
                // The base mod remembers its first answer to "is this a mage", and only works out
                // whether to run the mage's magic when told to.
                ThingComp magic = MagicComp(ctx, pawn);
                Traverse.Create(magic).Field("initializedIsMagicUser").SetValue(false);
                AccessTools.Method(AccessTools.TypeByName("TorannMagic.Utils.TM_PawnTracker"), "ResolveMagicComp")
                    .Invoke(null, new object[] { magic });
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
                // The game is paused between steps, so they can't move before the next one.
                if (held && pawn.drafter != null)
                {
                    pawn.drafter.Drafted = false;
                }
                TestPawns.FillNeeds(pawn);
                Need mana = ManaNeed(ctx, pawn);
                mana.CurLevel = mana.MaxLevel;
                ctx.Require(JobDriver_ChannelMana.HasFullMana(pawn), name + " does not have full mana");
                TestState.Of(ctx).Chargers.Add(pawn.thingIDNumber);
            });
        }

        /// <summary>The experienced mage that was measured (research.md): 3.00 max mana and a
        /// recovery rate of 1.25.</summary>
        [Given("{string} is an experienced mage with full mana", TimeoutSeconds = 400)]
        public async Task ExperiencedMage(PickleContext ctx, string name)
        {
            await Mage(ctx, name);
            int magicPriority = 0;
            await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                if (pawn.workSettings.EverWork)
                {
                    magicPriority = pawn.workSettings.GetPriority(MagicWork);
                    pawn.workSettings.SetPriority(MagicWork, 0);
                }
                Traverse comp = Traverse.Create(MagicComp(ctx, pawn));
                comp.Property("MagicUserLevel").SetValue(60);
                Traverse data = comp.Property("MagicData");
                foreach (string skill in new[] { "regen", "spirit", "eff" })
                {
                    var list = data.Property("MagicPowerSkill_global_" + skill).GetValue() as IEnumerable;
                    ctx.Require(list != null, "the mage has no global skill " + skill);
                    foreach (object entry in list)
                    {
                        Traverse power = Traverse.Create(entry);
                        power.Field("level").SetValue(power.Field("levelMax").GetValue<int>());
                    }
                }
            });
            // The base mod works out mana and recovery from the skills every so often.
            await TickUntil(ctx, 1200, () => false);
            await OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                if (pawn.workSettings.EverWork)
                {
                    pawn.workSettings.SetPriority(MagicWork, magicPriority);
                }
                TestPawns.FillNeeds(pawn);
                Need mana = ManaNeed(ctx, pawn);
                mana.CurLevel = mana.MaxLevel;
                float recovery = Traverse.Create(MagicComp(ctx, pawn)).Field("mpRegenRate").GetValue<float>();
                ctx.Require(Math.Abs(mana.MaxLevel - 3f) < 0.05f && Math.Abs(recovery - 1.25f) < 0.05f,
                    $"{name} has {mana.MaxLevel} max mana and recovery {recovery}, not 3.00 and 1.25");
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
        public async Task PsycasterWithoutFocus(PickleContext ctx, string name)
        {
            await OnMain(() =>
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
            await NextTick(ctx);
        }

        [Given("{string} is a psycaster with the usual meditation focus")]
        public async Task Psycaster(PickleContext ctx, string name)
        {
            await OnMain(() =>
            {
                Pawn pawn = MakePsycaster(ctx, name);
                ctx.Require(MeditationUtility.FocusTypesAvailableForPawn(pawn).Any(), name + " has no focus type");
            });
            await NextTick(ctx);
        }

        /// <summary>The game remembers, for the rest of a tick, whether a pawn has a psylink. One
        /// that was asked before it got the psylink would still be told no.</summary>
        private static Task NextTick(PickleContext ctx) => TickUntil(ctx, 1, () => false);

        private static Pawn MakePsycaster(PickleContext ctx, string name)
        {
            ctx.Require(ModsConfig.RoyaltyActive, "psycasters need Royalty");
            Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
            pawn.ChangePsylinkLevel(1, sendLetter: false);
            // Not HasPsylink, which may still hold this tick's earlier answer.
            ctx.Require(pawn.GetMainPsylinkSource() != null, name + " got no psylink");
            ctx.Require(!BaseMod.Bridge.HasMana(pawn), name + " is a mage as well");
            TestPawns.FillNeeds(pawn);
            TestState.Of(ctx).Chargers.Add(pawn.thingIDNumber);
            return pawn;
        }

        /// <summary>The game's own job, as a psycaster takes it up by themselves.</summary>
        [When("{string} starts the game's own meditation {int} cells from the altar")]
        public Task GameMeditation(PickleContext ctx, string name, int cells)
        {
            return OnMain(() =>
            {
                Pawn pawn = TestState.Of(ctx).Pawn(ctx, name);
                CellRect rect = Altar(ctx).OccupiedRect();
                IntVec3 spot = new IntVec3(rect.minX - cells, 0, Altar(ctx).Position.z);
                Job job = JobMaker.MakeJob(JobDefOf.Meditate, spot);
                job.ignoreJoyTimeAssignment = true;
                pawn.drafter.Drafted = false;
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                ctx.Require(pawn.CurJobDef == JobDefOf.Meditate, name + " did not start to meditate");
            });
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

        [Given("the share that mages keep at the altar is set to {int} percent")]
        public Task SetShare(PickleContext ctx, int percent)
        {
            return OnMain(() => { Altar(ctx).ManaToKeep = percent / 100f; });
        }

        [Then("the share that mages keep at the altar is {int} percent")]
        public Task Share(PickleContext ctx, int percent)
        {
            return OnMain(() => ctx.Assert(Math.Abs(Altar(ctx).ManaToKeep * 100f - percent) < 0.5f,
                $"mages keep {Altar(ctx).ManaToKeep * 100f} percent"));
        }

        [Then("mage charging is off at the altar")]
        public Task MageChargingOff(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!Altar(ctx).MagesMayCharge, "mage charging is on"));
        }

        // --- time to full ------------------------------------------------------------------------

        [Then("the altar's inspect text shows the charge and the time left at the present flow")]
        public Task InspectCharge(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = Altar(ctx);
                int ticks = altar.TicksToFull;
                ctx.Assert(ticks >= 0, "the altar has no estimate; its state is " + altar.State);
                string text = altar.GetInspectString();
                string charge = "AW_AltarCharge".Translate(altar.BarFraction.ToStringPercent("F0"));
                string left = "AW_AltarTimeLeft".Translate(ticks.ToStringTicksToPeriod());
                ctx.Assert(text.Contains(charge) && text.Contains(left), "the altar says: " + text);
            });
        }

        [Then("the altar's inspect text names the ways to charge it")]
        public Task InspectWays(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string text = Altar(ctx).GetInspectString();
                string[] ways =
                {
                    ModsConfig.RoyaltyActive ? "AW_ChargeWay_MagesOrPsycasters" : "AW_ChargeWay_Mages",
                    "AW_ChargeWay_Pipes",
                    "AW_ChargeWay_Reservoir"
                };
                ctx.Assert(ways.All(k => text.Contains(k.Translate())), "the altar says: " + text);
            });
        }

        [Then("the altar's inspect text names what is not working")]
        public Task InspectNotWorking(PickleContext ctx)
        {
            return OnMain(() =>
            {
                string text = Altar(ctx).GetInspectString();
                // Without regard to case: the game capitalises a text put after a colon.
                string reason = "AW_CannotSwitchOn_NoLink".Translate();
                ctx.Assert(text.IndexOf(reason, StringComparison.OrdinalIgnoreCase) >= 0, "the altar says: " + text);
            });
        }

        [When("I record the altar's time-left estimate as {string}")]
        public Task RecordEstimate(PickleContext ctx, string key)
        {
            return OnMain(() =>
            {
                int ticks = Altar(ctx).TicksToFull;
                ctx.Assert(ticks >= 0, "the altar has no estimate; its state is " + Altar(ctx).State);
                NotesOf(ctx).Estimates[key] = ticks;
            });
        }

        [Then("the estimate {string} is shorter than the estimate {string}")]
        public Task Shorter(PickleContext ctx, string shorter, string longer)
        {
            return OnMain(() =>
            {
                Dictionary<string, int> estimates = NotesOf(ctx).Estimates;
                ctx.Require(estimates.ContainsKey(shorter) && estimates.ContainsKey(longer), "an estimate was not recorded");
                ctx.Assert(estimates[shorter] < estimates[longer],
                    $"\"{shorter}\" is {estimates[shorter]} ticks, \"{longer}\" {estimates[longer]}");
            });
        }

        // The limit allows twelve days at a hundred ticks a second, with a little margin.
        [When("the game runs until the altar is full, at most {int} days", TimeoutSeconds = 7500)]
        public async Task UntilFull(PickleContext ctx, int days)
        {
            int start = await OnMain(() => Find.TickManager.TicksGame);
            bool done = await TickUntil(ctx, days * GenDate.TicksPerDay, () => Altar(ctx).Full);
            await OnMain(() =>
            {
                ctx.Assert(done, $"the altar is not full after {days} days; {Progress(ctx)} percent");
                NotesOf(ctx).LastFillDays = (Find.TickManager.TicksGame - start) / (float)GenDate.TicksPerDay;
            });
        }

        [Then("filling the altar took between {int} and {int} days")]
        public Task FillTook(PickleContext ctx, int low, int high)
        {
            return OnMain(() =>
            {
                float days = NotesOf(ctx).LastFillDays;
                ctx.Require(days >= 0f, "the game has not run until the altar was full");
                ctx.Assert(days >= low && days <= high, $"filling the altar took {days} days");
            });
        }

        [When("I record how long filling the altar took as {string}")]
        public Task RecordFill(PickleContext ctx, string key)
        {
            return OnMain(() =>
            {
                ctx.Require(NotesOf(ctx).LastFillDays >= 0f, "the game has not run until the altar was full");
                NotesOf(ctx).Fills[key] = NotesOf(ctx).LastFillDays;
            });
        }

        [Then("the fill time {string} is longer than the fill time {string}")]
        public Task FillLonger(PickleContext ctx, string longer, string shorter)
        {
            return OnMain(() =>
            {
                Dictionary<string, float> fills = NotesOf(ctx).Fills;
                ctx.Require(fills.ContainsKey(longer) && fills.ContainsKey(shorter), "a fill time was not recorded");
                ctx.Assert(fills[longer] > fills[shorter],
                    $"\"{longer}\" took {fills[longer]} days, \"{shorter}\" {fills[shorter]}");
            });
        }

        // --- comparing rises ---------------------------------------------------------------------

        private static float Rise(PickleContext ctx, string key)
        {
            ctx.Require(NotesOf(ctx).Rises.TryGetValue(key, out float rise), "no rise was recorded as " + key);
            return rise;
        }

        [Then("the rise {string} is at least {float} times the rise {string}")]
        public Task AtLeastTimes(PickleContext ctx, string larger, float times, string smaller)
        {
            return OnMain(() =>
            {
                float big = Rise(ctx, larger);
                float small = Rise(ctx, smaller);
                ctx.Assert(small > 0f && big >= small * times, $"\"{larger}\" rose {big}, \"{smaller}\" {small}");
            });
        }

        [Then("the rise {string} is about {int} times the rise {string}")]
        public Task AboutTimes(PickleContext ctx, string larger, int times, string smaller)
        {
            return OnMain(() =>
            {
                float big = Rise(ctx, larger);
                float small = Rise(ctx, smaller);
                ctx.Assert(small > 0f && Math.Abs(big - small * times) <= small * times * 0.02f,
                    $"\"{larger}\" rose {big}, \"{smaller}\" {small}");
            });
        }

        [Then("the rise {string} is within {int} percent of the rise {string}")]
        public Task WithinPercent(PickleContext ctx, string one, int percent, string other)
        {
            return OnMain(() =>
            {
                float rise = Rise(ctx, one);
                float against = Rise(ctx, other);
                ctx.Assert(against > 0f && Math.Abs(rise - against) <= against * percent / 100f,
                    $"\"{one}\" rose {rise}, \"{other}\" {against}");
            });
        }

        [Then("the estimate {string} is about {float} times the estimate {string}")]
        public Task EstimateTimes(PickleContext ctx, string one, float times, string other)
        {
            return OnMain(() =>
            {
                Dictionary<string, int> estimates = NotesOf(ctx).Estimates;
                ctx.Require(estimates.ContainsKey(one) && estimates.ContainsKey(other), "an estimate was not recorded");
                float expected = estimates[other] * times;
                // What is left to fill differs a little too, not only the flow.
                ctx.Assert(expected > 0f && Math.Abs(estimates[one] - expected) <= expected * 0.05f,
                    $"\"{one}\" is {estimates[one]} ticks, \"{other}\" {estimates[other]}");
            });
        }

        [Then("the rise {string} is about the rises {string} and {string} added up")]
        public Task AddsUp(PickleContext ctx, string whole, string first, string second)
        {
            return OnMain(() =>
            {
                float sum = Rise(ctx, first) + Rise(ctx, second);
                float together = Rise(ctx, whole);
                // A pump's output changes from one stretch of time to the next.
                ctx.Assert(sum > 0f && Math.Abs(together - sum) <= sum * 0.15f,
                    $"\"{whole}\" rose {together}, \"{first}\" {Rise(ctx, first)}, \"{second}\" {Rise(ctx, second)}");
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
