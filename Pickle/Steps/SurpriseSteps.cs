using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The pictures that show in the open altar instead of the black hole.</summary>
    [PickleSteps]
    public class SurpriseSteps
    {
        private const int SampleSeed = 20261225;

        /// <summary>The chance and weights as shipped, while a scenario has changed them.</summary>
        private static float shippedChance;
        private static Dictionary<AltarSurprise, float> shippedWeights;

        private static AltarLayersExtension Layers => ColonySteps.AltarDef.GetModExtension<AltarLayersExtension>();

        /// <summary>No surprise until a step asks for one. In memory only.</summary>
        internal static void Quiet()
        {
            Keep();
            Layers.surpriseChance = 0f;
        }

        [AfterScenario]
        public void Restore(PickleContext ctx)
        {
            if (shippedWeights == null)
            {
                return;
            }
            Layers.surpriseChance = shippedChance;
            foreach (KeyValuePair<AltarSurprise, float> was in shippedWeights)
            {
                was.Key.weight = was.Value;
            }
            shippedWeights = null;
        }

        [Given("the surprise chance is set to {float} with weights {string}")]
        public Task SetChance(PickleContext ctx, float chance, string weights)
        {
            return OnMain(() =>
            {
                Keep();
                Dictionary<AltarSurprise, float> wanted = new Dictionary<AltarSurprise, float>();
                foreach (string part in TestState.Names(weights))
                {
                    string[] words = part.Split(' ');
                    ctx.Require(words.Length == 2, "a name and a weight, not: " + part);
                    wanted[Listed(ctx, words[0])] = float.Parse(words[1], CultureInfo.InvariantCulture);
                }
                Layers.surpriseChance = chance;
                foreach (AltarSurprise surprise in Layers.surprises)
                {
                    surprise.weight = wanted.TryGetValue(surprise, out float weight) ? weight : 0f;
                }
            });
        }

        [Given("the surprise list holds {string}, each with a picture")]
        public Task ListHolds(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                foreach (string name in TestState.Names(names))
                {
                    AltarSurprise surprise = Listed(ctx, name);
                    ctx.Assert(surprise.graphic != null && surprise.graphic.Graphic.MatSingle != BaseContent.BadMat,
                        "no picture for " + name);
                }
            });
        }

        [When("I sample {int} surprise picks as {string}")]
        public Task Sample(PickleContext ctx, int count, string label)
        {
            return OnMain(() =>
            {
                List<string> picks = new List<string>(count);
                Rand.PushState(SampleSeed);
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        picks.Add(Layers.PickSurprise());
                    }
                }
                finally
                {
                    Rand.PopState();
                }
                TestState.Of(ctx).SurpriseSamples[label] = picks;
            });
        }

        [Then("the surprise sample {string} has a surprise in between {float} and {float} percent of picks")]
        public Task AnySurprise(PickleContext ctx, string label, float low, float high)
        {
            return OnMain(() => Share(ctx, label, pick => pick != null, low, high));
        }

        [Then("the surprise sample {string} has {string} in between {float} and {float} percent of picks")]
        public Task OneSurprise(PickleContext ctx, string label, string name, float low, float high)
        {
            return OnMain(() => Share(ctx, label, pick => pick == name, low, high));
        }

        [Then("the altar shows the surprise {string}")]
        public Task Shows(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                AltarSurprise surprise = Listed(ctx, name);
                List<AltarLayer> layers = AltarLayers.Shown(TestState.Of(ctx).Altar(ctx)).ToList();
                List<AltarLayer> drawn = layers.Where(l => l.kind == AltarLayerKind.Surprise).ToList();
                ctx.Assert(drawn.Count == 1 && drawn[0].graphic == surprise.graphic,
                    $"the altar draws {(drawn.Count == 0 ? "no surprise" : drawn[0].graphic.texPath)}, not {name}");
                AltarLayer hole = layers.FirstOrDefault(l => l.kind == AltarLayerKind.BlackHole);
                ctx.Assert(hole != null && drawn[0].altitude.AltitudeFor() + drawn[0].nudge
                    > hole.altitude.AltitudeFor() + hole.nudge, "the surprise is not above the black hole");
                ctx.Assert(drawn[0].graphic.Graphic.MatSingle != BaseContent.BadMat, "no picture for " + name);
            });
        }

        [Then("the altar shows no surprise")]
        public Task ShowsNone(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_PortalAltar altar = TestState.Of(ctx).Altar(ctx);
                List<AltarLayer> layers = AltarLayers.Shown(altar).ToList();
                ctx.Assert(layers.All(l => l.kind != AltarLayerKind.Surprise), "the altar draws a surprise");
                if (GameComponent_Portal.Instance?.Trip?.altar == altar)
                {
                    ctx.Assert(layers.Any(l => l.kind == AltarLayerKind.BlackHole), "the altar draws no black hole");
                }
            });
        }

        [When("the open trip's saved surprise is changed to {string}")]
        public Task ChangeSaved(PickleContext ctx, string name)
        {
            return OnMain(() => { TestState.Of(ctx).Trip(ctx).surprise = name; });
        }

        [Given("the open portal is changed to the surprise {string}")]
        public Task ChangeShown(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Listed(ctx, name);
                ctx.Require(GameComponent_Portal.Instance.ShowSurprise(name), "no portal is open");
            });
        }

        private static void Keep()
        {
            if (shippedWeights == null)
            {
                shippedChance = Layers.surpriseChance;
                shippedWeights = Layers.surprises.ToDictionary(s => s, s => s.weight);
            }
        }

        private static AltarSurprise Listed(PickleContext ctx, string name)
        {
            AltarSurprise surprise = Layers.Surprise(name);
            ctx.Require(surprise != null, "no surprise in the list is called " + name);
            return surprise;
        }

        private static void Share(PickleContext ctx, string label, Func<string, bool> counts, float low, float high)
        {
            ctx.Require(TestState.Of(ctx).SurpriseSamples.TryGetValue(label, out List<string> picks),
                "no sample called " + label);
            double share = 100.0 * picks.Count(counts) / picks.Count;
            ctx.Assert(share >= low - 0.0001 && share <= high + 0.0001,
                $"{share:0.00} percent of picks, not between {low} and {high}");
        }
    }
}
