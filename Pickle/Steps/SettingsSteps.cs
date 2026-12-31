using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The mod options. What the window shows is read from the game's own widget calls as
    /// it draws, and its button is pressed through the same calls.</summary>
    [PickleSteps]
    public class SettingsSteps
    {
        private const string HarmonyId = "stormravenstudio.aethericwonders.steps.settings";
        private const int DrawFrames = 5;

        private struct Slider
        {
            public float value;
            public float min;
            public float max;
        }

        // What the window drew, by label.
        private static readonly Dictionary<string, Slider> Sliders = new Dictionary<string, Slider>();
        private static readonly Dictionary<string, bool> Checkboxes = new Dictionary<string, bool>();
        private static readonly HashSet<string> Buttons = new HashSet<string>();
        private static readonly HashSet<string> Texts = new HashSet<string>();

        private static string buttonToPress;
        private static string sliderToMove;
        private static float sliderTarget;
        private static bool watching;

        /// <summary>The options file as it was before a scenario wrote to it; null if there was
        /// none.</summary>
        private static byte[] fileBefore;
        private static bool fileKept;

        [AfterScenario]
        public Task CloseAndRestore(PickleContext ctx)
        {
            return OnMain(() =>
            {
                buttonToPress = null;
                sliderToMove = null;
                // Closing writes the options, so it comes before the file is put back.
                Find.WindowStack?.TryRemove(typeof(Dialog_ModSettings), false);
                if (watching)
                {
                    new Harmony(HarmonyId).UnpatchAll(HarmonyId);
                    watching = false;
                }
                if (fileKept)
                {
                    if (fileBefore != null)
                    {
                        File.WriteAllBytes(SettingsFile(), fileBefore);
                    }
                    else
                    {
                        File.Delete(SettingsFile());
                    }
                    fileKept = false;
                }
            });
        }

        // --- the window --------------------------------------------------------------------------

        [When("I open the mod options")]
        public async Task Open(PickleContext ctx)
        {
            await OnMain(() =>
            {
                KeepFile();
                Watch();
                Find.WindowStack.Add(new Dialog_ModSettings(TheMod()));
            });
            await Redraw(ctx);
            await OnMain(() => ctx.Assert(Sliders.Count > 0, "the mod options window drew nothing"));
        }

        [Then("the mod options show the cooldown at {int} days")]
        public Task ShowsCooldown(PickleContext ctx, int days)
        {
            return OnMain(() => ShowsSlider(ctx, "AW_SettingCooldown".Translate(days), days));
        }

        [Then("the mod options show the time open at {int} days")]
        public Task ShowsTimeOpen(PickleContext ctx, int days)
        {
            return OnMain(() => ShowsSlider(ctx, "AW_SettingTimeOpen".Translate(days), days));
        }

        [Then("the mod options show the charge from pumps and pipes at {int} percent")]
        public Task ShowsPipeCharge(PickleContext ctx, int percent)
        {
            return OnMain(() => ShowsSlider(ctx, PipeLabel(percent), percent));
        }

        [Then("the mod options offer the charge from pumps and pipes from {int} to {int} percent")]
        public Task OffersPipeCharge(PickleContext ctx, int low, int high)
        {
            return OnMain(() =>
            {
                string label = PipeLabel(AethericWondersMod.Settings.pipeChargePercent);
                ctx.Assert(Sliders.TryGetValue(label, out Slider slider), $"no slider \"{label}\"");
                ctx.Assert(slider.min == low && slider.max == high, $"the slider goes from {slider.min} to {slider.max}");
            });
        }

        [Then("the mod options show the {string} switch {word}")]
        public Task ShowsSwitch(PickleContext ctx, string label, string word)
        {
            return OnMain(() =>
            {
                ctx.Require(word == "on" || word == "off", "on or off, not " + word);
                string shown = EncounterSteps.Def(ctx, label).LabelCap;
                ctx.Assert(Checkboxes.TryGetValue(shown, out bool on), $"no switch \"{shown}\"");
                ctx.Assert(on == (word == "on"), $"the switch \"{shown}\" is {(on ? "on" : "off")}");
            });
        }

        [Then("the mod options read {string}")]
        public Task Reads(PickleContext ctx, string text)
        {
            return OnMain(() => ctx.Assert(Texts.Any(t => t.Contains(text)),
                $"no text with \"{text}\"; drawn: {string.Join("; ", Texts)}"));
        }

        [Then("the mod options read a strength of {int} percent and suggest {int} percent")]
        public Task ReadsStrength(PickleContext ctx, int strength, int suggested)
        {
            return OnMain(() =>
            {
                string text = "AW_SettingPumpStrength".Translate(
                    (strength / 100f).ToStringPercent("F0"), (suggested / 100f).ToStringPercent("F0"));
                ctx.Assert(Texts.Contains(text), $"no text \"{text}\"; drawn: {string.Join("; ", Texts)}");
                ctx.Assert(Buttons.Contains("AW_SettingUseSuggested".Translate()), "no button to use the suggestion");
            });
        }

        [Then("the mod options suggest no setting")]
        public Task SuggestsNothing(PickleContext ctx)
        {
            return OnMain(() =>
            {
                // How the suggestion begins, before its first number.
                string start = "AW_SettingPumpStrength".Translate("|", "|").ToString().Split('|')[0];
                ctx.Require(Sliders.Count > 0, "the mod options window is not open");
                ctx.Assert(!Texts.Any(t => t.Contains(start)), "a setting is suggested");
                ctx.Assert(!Buttons.Contains("AW_SettingUseSuggested".Translate()),
                    "there is a button to use a suggestion");
            });
        }

        [When("I press the use suggested button in the mod options")]
        public Task PressUseSuggested(PickleContext ctx) => Press(ctx, "AW_SettingUseSuggested");

        [When("I press the back to defaults button in the mod options")]
        public Task PressDefaults(PickleContext ctx) => Press(ctx, "AW_SettingDefaults");

        private static async Task Press(PickleContext ctx, string key)
        {
            await OnMain(() =>
            {
                string label = key.Translate();
                ctx.Assert(Buttons.Contains(label), $"no button \"{label}\"");
                buttonToPress = label;
            });
            await Redraw(ctx);
            await OnMain(() => ctx.Assert(buttonToPress == null, "the button was not drawn again"));
        }

        // --- the options -------------------------------------------------------------------------

        [Given("the time open option is set to {int} days")]
        public Task SetTimeOpen(PickleContext ctx, int days)
        {
            return OnMain(() => { AethericWondersMod.Settings.timeOpenDays = days; });
        }

        [Given("the charge from pumps and pipes option is set to {int} percent")]
        public Task SetPipeCharge(PickleContext ctx, int percent)
        {
            return OnMain(() => { AethericWondersMod.Settings.pipeChargePercent = percent; });
        }

        [Then("the cooldown option is {int} days")]
        public Task Cooldown(PickleContext ctx, int days)
        {
            return OnMain(() => ctx.Assert(AethericWondersMod.Settings.cooldownDays == days,
                "the cooldown option is " + AethericWondersMod.Settings.cooldownDays));
        }

        [Then("the time open option is {int} days")]
        public Task TimeOpen(PickleContext ctx, int days)
        {
            return OnMain(() => ctx.Assert(AethericWondersMod.Settings.timeOpenDays == days,
                "the time open option is " + AethericWondersMod.Settings.timeOpenDays));
        }

        [Then("the charge from pumps and pipes option is {int} percent")]
        public Task PipeCharge(PickleContext ctx, int percent)
        {
            return OnMain(() => ctx.Assert(AethericWondersMod.Settings.pipeChargePercent == percent,
                "the charge from pumps and pipes option is " + AethericWondersMod.Settings.pipeChargePercent));
        }

        [Then("the {string} encounter is {word} in the options")]
        public Task EncounterSwitch(PickleContext ctx, string label, string word)
        {
            return OnMain(() =>
            {
                ctx.Require(word == "on" || word == "off", "on or off, not " + word);
                bool on = AethericWondersMod.Settings.IsEncounterOn(EncounterSteps.Def(ctx, label));
                ctx.Assert(on == (word == "on"), $"\"{label}\" is {(on ? "on" : "off")}");
            });
        }

        /// <summary>Writes the options as the game does, forgets them, and takes over what a new
        /// reading of the file holds, as a restart would.</summary>
        [When("the mod options are saved and read back from disk")]
        public Task SaveAndRead(PickleContext ctx)
        {
            return OnMain(() =>
            {
                KeepFile();
                Mod mod = TheMod();
                mod.WriteSettings();
                AethericWondersSettings settings = AethericWondersMod.Settings;
                settings.ResetToDefaults();
                AethericWondersSettings read = LoadedModManager.ReadModSettings<AethericWondersSettings>(
                    mod.Content.FolderName, mod.GetType().Name);
                settings.cooldownDays = read.cooldownDays;
                settings.timeOpenDays = read.timeOpenDays;
                settings.pipeChargePercent = read.pipeChargePercent;
                foreach (EncounterDef def in DefDatabase<EncounterDef>.AllDefsListForReading)
                {
                    settings.SetEncounterOn(def, read.IsEncounterOn(def));
                }
                settings.CopyGhostOptions(read);
            });
        }

        // --- the ghosts' options (C11) -----------------------------------------------------------

        private static GhostThievesProperties GhostNumbers(PickleContext ctx) =>
            (GhostThievesProperties)EncounterSteps.Def(ctx, "ghost thieves").workerProperties;

        private static GhostCountStep Step(PickleContext ctx, int wealth)
        {
            GhostCountStep step = GhostNumbers(ctx).countByWealth.FirstOrDefault(s => s.wealth == wealth);
            ctx.Require(step != null, "there is no step at a wealth of " + wealth);
            return step;
        }

        private static IntRange Loot =>
            AethericWondersMod.Settings.GhostLoot(CompGhostThief.Numbers.lootValue);

        private static string CountLabel(int wealth, int count) =>
            "AW_SettingGhostCount".Translate(wealth.ToString("N0"), count);

        private static string LowestLabel(int value) => "AW_SettingGhostLootLowest".Translate(value);

        private static string HighestLabel(int value) => "AW_SettingGhostLootHighest".Translate(value);

        private static Slider Drawn(PickleContext ctx, string label)
        {
            ctx.Assert(Sliders.TryGetValue(label, out Slider slider),
                $"no slider \"{label}\"; shown: {string.Join("; ", Sliders.Keys)}");
            return slider;
        }

        [Then("the mod options show {int} ghosts from a colony wealth of {int}")]
        public Task ShowsGhostCount(PickleContext ctx, int count, int wealth)
        {
            return OnMain(() => ShowsSlider(ctx, CountLabel(wealth, count), count));
        }

        [Then("the mod options show what one ghost takes as {int} to {int} silver")]
        public Task ShowsGhostLoot(PickleContext ctx, int low, int high)
        {
            return OnMain(() =>
            {
                ShowsSlider(ctx, LowestLabel(low), low);
                ShowsSlider(ctx, HighestLabel(high), high);
            });
        }

        [Then("the mod options offer each number of ghosts from {int} to {int}")]
        public Task OffersGhostCounts(PickleContext ctx, int low, int high)
        {
            return OnMain(() =>
            {
                foreach (GhostCountStep step in GhostNumbers(ctx).countByWealth)
                {
                    int count = AethericWondersMod.Settings.GhostCount(step.wealth, step.count);
                    Slider slider = Drawn(ctx, CountLabel(step.wealth, count));
                    ctx.Assert(slider.min == low && slider.max == high,
                        $"a number of ghosts goes from {slider.min} to {slider.max}");
                }
            });
        }

        [Then("the mod options offer what one ghost takes from {int} to {int} silver")]
        public Task OffersGhostLoot(PickleContext ctx, int low, int high)
        {
            return OnMain(() =>
            {
                foreach (string label in new[] { LowestLabel(Loot.min), HighestLabel(Loot.max) })
                {
                    Slider slider = Drawn(ctx, label);
                    ctx.Assert(slider.min == low && slider.max == high,
                        $"\"{label}\" goes from {slider.min} to {slider.max}");
                }
            });
        }

        [Then("the mod options show no ghost numbers and no loot range")]
        public Task ShowsNoGhostOptions(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(Sliders.Count > 0, "the mod options window is not open");
                // How each label begins, before its first number.
                var starts = new[] { "AW_SettingGhostCount", "AW_SettingGhostLootLowest", "AW_SettingGhostLootHighest" }
                    .Select(k => k.Translate("|", "|").ToString().Split('|')[0]).ToList();
                List<string> shown = Sliders.Keys
                    .Where(l => starts.Any(s => l.StartsWith(s, StringComparison.Ordinal))).ToList();
                ctx.Assert(shown.Count == 0, "shown: " + string.Join("; ", shown));
            });
        }

        [When("I set the lowest value one ghost takes to {int} silver in the mod options")]
        public async Task MoveLowest(PickleContext ctx, int value)
        {
            await OnMain(() =>
            {
                string label = LowestLabel(Loot.min);
                Drawn(ctx, label);
                sliderToMove = label;
                sliderTarget = value;
            });
            await Redraw(ctx);
            await OnMain(() => ctx.Assert(sliderToMove == null, "the slider was not drawn again"));
            // Once more, so that what is shown is what came of it.
            await Redraw(ctx);
        }

        [Then("the lowest value one ghost takes is not above the highest")]
        public Task LowestBelow(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Slider lowest = Drawn(ctx, LowestLabel(Loot.min));
                Slider highest = Drawn(ctx, HighestLabel(Loot.max));
                ctx.Assert(Loot.min <= Loot.max && lowest.value <= highest.value,
                    $"the lowest is {lowest.value}, the highest {highest.value}");
            });
        }

        [Given("the number of ghosts from a colony wealth of {int} is set to {int}")]
        public Task SetGhostCount(PickleContext ctx, int wealth, int count)
        {
            return OnMain(() =>
                AethericWondersMod.Settings.SetGhostCount(wealth, count, Step(ctx, wealth).count));
        }

        [Then("the number of ghosts from a colony wealth of {int} is {int}")]
        public Task GhostCount(PickleContext ctx, int wealth, int count)
        {
            return OnMain(() =>
            {
                int now = AethericWondersMod.Settings.GhostCount(wealth, Step(ctx, wealth).count);
                ctx.Assert(now == count, $"the number at {wealth} is {now}");
            });
        }

        [Given("the option for what one ghost takes is set to {int} to {int} silver")]
        public Task SetGhostLoot(PickleContext ctx, int low, int high)
        {
            return OnMain(() => AethericWondersMod.Settings.SetGhostLoot(
                new IntRange(low, high), CompGhostThief.Numbers.lootValue));
        }

        [Then("what one ghost takes is {int} to {int} silver in the options")]
        public Task GhostLoot(PickleContext ctx, int low, int high)
        {
            return OnMain(() => ctx.Assert(Loot.min == low && Loot.max == high,
                $"one ghost takes {Loot.min} to {Loot.max} silver"));
        }

        /// <summary>To the end, where they are; the game holds the position to what there
        /// is.</summary>
        [When("I scroll the mod options to the ghosts' options")]
        public async Task ScrollToGhosts(PickleContext ctx)
        {
            await OnMain(() => { AethericWondersMod.Settings.scroll.y = 100000f; });
            await Redraw(ctx);
        }

        // --- comparing ---------------------------------------------------------------------------

        private static Mod TheMod() => LoadedModManager.GetMod<AethericWondersMod>();

        private static string PipeLabel(int percent) =>
            "AW_SettingPipeCharge".Translate((percent / 100f).ToStringPercent("F0"));

        private static void ShowsSlider(PickleContext ctx, string label, int value)
        {
            ctx.Assert(Sliders.TryGetValue(label, out Slider slider),
                $"no slider \"{label}\"; shown: {string.Join("; ", Sliders.Keys)}");
            ctx.Assert(slider.value == value, $"the slider \"{label}\" is at {slider.value}");
        }

        private static string SettingsFile()
        {
            Mod mod = TheMod();
            return (string)AccessTools.Method(typeof(LoadedModManager), "GetSettingsFilename")
                .Invoke(null, new object[] { mod.Content.FolderName, mod.GetType().Name });
        }

        /// <summary>The options file is the player's own, so it is put back after the scenario.</summary>
        private static void KeepFile()
        {
            if (fileKept)
            {
                return;
            }
            string path = SettingsFile();
            fileBefore = File.Exists(path) ? File.ReadAllBytes(path) : null;
            fileKept = true;
        }

        // --- watching the window draw ------------------------------------------------------------

        private static async Task Redraw(PickleContext ctx)
        {
            await OnMain(() =>
            {
                Sliders.Clear();
                Checkboxes.Clear();
                Buttons.Clear();
                Texts.Clear();
            });
            await ctx.WaitFrames(DrawFrames);
        }

        private static void Watch()
        {
            if (watching)
            {
                return;
            }
            var harmony = new Harmony(HarmonyId);
            bool flag = false;
            harmony.Patch(Called(l => l.SliderLabeled("", 0f, 0f, 0f, 0.5f, null)),
                prefix: Own(nameof(SliderDrawn)), postfix: Own(nameof(SliderMoved)));
            harmony.Patch(Called(l => l.CheckboxLabeled("", ref flag, null, 0f, 1f)),
                prefix: Own(nameof(CheckboxDrawn)));
            harmony.Patch(Called(l => l.ButtonText("", null, 1f)), postfix: Own(nameof(ButtonDrawn)));
            harmony.Patch(AccessTools.Method(typeof(Widgets), nameof(Widgets.Label),
                new[] { typeof(UnityEngine.Rect), typeof(string) }), prefix: Own(nameof(TextDrawn)));
            watching = true;
        }

        private static MethodInfo Called(Expression<Action<Listing_Standard>> call) =>
            ((MethodCallExpression)call.Body).Method;

        private static HarmonyMethod Own(string name) => new HarmonyMethod(typeof(SettingsSteps), name);

        private static void SliderDrawn(object[] __args)
        {
            Sliders[(string)__args[0]] = new Slider
            {
                value = (float)__args[1],
                min = (float)__args[2],
                max = (float)__args[3]
            };
        }

        private static void SliderMoved(object[] __args, ref float __result)
        {
            if ((string)__args[0] == sliderToMove)
            {
                sliderToMove = null;
                __result = sliderTarget;
            }
        }

        private static void CheckboxDrawn(object[] __args)
        {
            Checkboxes[(string)__args[0]] = (bool)__args[1];
        }

        private static void TextDrawn(object[] __args)
        {
            if (__args[1] is string text)
            {
                Texts.Add(text);
            }
        }

        private static void ButtonDrawn(object[] __args, ref bool __result)
        {
            string label = (string)__args[0];
            Buttons.Add(label);
            if (label == buttonToPress)
            {
                buttonToPress = null;
                __result = true;
            }
        }
    }
}
