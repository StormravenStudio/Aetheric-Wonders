using System.Threading.Tasks;
using RimWorks.Pickle;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>Samples handed straight to the pump meter, in place of a day of pumping.</summary>
    [PickleSteps]
    public class PumpMeterSteps
    {
        [Given("the pump meter records {int} samples of {float} from {string}")]
        public Task Records(PickleContext ctx, int count, float step, string pump)
        {
            return Record(ctx, count, step, pump, true, 1f);
        }

        [Given("the pump meter records {int} samples of {float} from {string} in air of density {float}")]
        public Task RecordsInAir(PickleContext ctx, int count, float step, string pump, float density)
        {
            return Record(ctx, count, step, pump, true, density);
        }

        [Given("the pump meter records {int} samples of {float} from {string} while it is switched off")]
        public Task RecordsSwitchedOff(PickleContext ctx, int count, float step, string pump)
        {
            return Record(ctx, count, step, pump, false, 1f);
        }

        private static Task Record(PickleContext ctx, int count, float step, string pump, bool active, float density)
        {
            return OnMain(() =>
            {
                GameComponent_PumpMeter meter = GameComponent_PumpMeter.Instance;
                ctx.Require(meter != null, "no game is loaded");
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(pump);
                ctx.Require(def != null, "there is no pump def " + pump);
                for (int i = 0; i < count; i++)
                {
                    meter.Record(def, step, active, density);
                }
            });
        }
    }
}
