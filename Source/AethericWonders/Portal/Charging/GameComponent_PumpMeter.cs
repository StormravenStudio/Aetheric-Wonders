using System;
using System.Collections.Generic;
using Verse;

namespace AethericWonders
{
    /// <summary>
    /// How strong the player's aether pumps are against what the altar was balanced for
    /// (specs/001-aether-portal/data-model.md, Mod settings). Measured from the pumps' own steps,
    /// before the pipe charge option touches anything. Belongs to the loaded game and is not saved.
    /// </summary>
    public class GameComponent_PumpMeter : GameComponent
    {
        private const int SampleInterval = 15;

        /// <summary>The newest samples kept of each pump def, about a day of them.</summary>
        private const int SamplesKept = 4000;

        /// <summary>A pump def counts from this many samples.</summary>
        private const int SamplesNeeded = 3000;

        /// <summary>In thinner air than this a pump may take less than it can.</summary>
        private const float LeastDensity = 0.3f;

        private sealed class Samples
        {
            public float baseline;
            public readonly float[] steps = new float[SamplesKept];
            public int count;
            public int next;
        }

        private readonly Dictionary<ThingDef, Samples> byPump = new Dictionary<ThingDef, Samples>();
        private readonly Action<ThingDef, float, bool, float> record;

        private float[] sorted;
        private float strength;
        private bool stale;

        public GameComponent_PumpMeter(Game game)
        {
            record = Record;
        }

        /// <summary>Null with no game loaded.</summary>
        public static GameComponent_PumpMeter Instance => Current.Game?.GetComponent<GameComponent_PumpMeter>();

        public override void GameComponentTick()
        {
            // While the aether system is off, the pumps keep reporting their last step.
            if (Find.TickManager.TicksGame % SampleInterval != 0
                || !BaseMod.Bridge.Available(BridgeArea.PumpReadout) || !BaseMod.Bridge.AetherEnabled)
            {
                return;
            }
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                List<Thing> altars = maps[i].listerThings.ThingsOfDef(AethericWondersDefOf.AW_PortalAltar);
                for (int j = 0; j < altars.Count; j++)
                {
                    BaseMod.Bridge.ReadPumpSteps(altars[j], record);
                }
            }
        }

        /// <summary>Takes one step of one pump. Steps that say nothing about its strength are
        /// dropped: it was off, moved nothing or stood in thin air, or its def has no baseline.</summary>
        public void Record(ThingDef pump, float transferred, bool active, float density)
        {
            if (!active || transferred <= 0f || density < LeastDensity)
            {
                return;
            }
            if (!byPump.TryGetValue(pump, out Samples samples))
            {
                float baseline = Baseline(pump);
                if (baseline <= 0f)
                {
                    return;
                }
                byPump[pump] = samples = new Samples { baseline = baseline };
            }
            samples.steps[samples.next] = transferred;
            samples.next = (samples.next + 1) % SamplesKept;
            samples.count = Math.Min(samples.count + 1, SamplesKept);
            stale = true;
        }

        /// <summary>The average, over the measured pump defs, of each one's median step against
        /// its baseline: 1 is what the altar was balanced for. False while none is measured.</summary>
        public bool TryGetStrength(out float result)
        {
            if (stale)
            {
                strength = Measure();
                stale = false;
            }
            result = strength;
            return result > 0f;
        }

        private float Measure()
        {
            float sum = 0f;
            int measured = 0;
            foreach (Samples samples in byPump.Values)
            {
                if (samples.count < SamplesNeeded)
                {
                    continue;
                }
                sorted = sorted ?? new float[SamplesKept];
                Array.Copy(samples.steps, sorted, samples.count);
                Array.Sort(sorted, 0, samples.count);
                sum += sorted[samples.count / 2] / samples.baseline;
                measured++;
            }
            return measured > 0 ? sum / measured : 0f;
        }

        private static float Baseline(ThingDef pump)
        {
            List<PumpBaseline> baselines =
                AethericWondersDefOf.AW_PortalAltar.GetModExtension<PortalAltarExtension>().pumpBaselines;
            for (int i = 0; i < baselines.Count; i++)
            {
                if (baselines[i].pump == pump.defName)
                {
                    return baselines[i].perStep;
                }
            }
            return 0f;
        }
    }
}
