using System;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorks.Pickle.Runtime;
using Verse;

namespace AethericWonders.Steps
{
    /// <summary>
    /// The one logged error the tests ignore: a race inside RimWorld 1.7 itself, where the job
    /// Verse.PathGridDoorsBlockedJob now and then throws a NullReferenceException.
    /// Every other error still fails a test.
    /// </summary>
    internal static class KnownEngineRace
    {
        /// <summary>The job fault, that exception type, and that method as the top frame. The job
        /// number, the Ref code and the offsets vary.</summary>
        private static readonly Regex Pattern = new Regex(
            @"\AJob \d+ faulted with exception: System\.NullReferenceException: "
            + @"Object reference not set to an instance of an object\.\r?\n"
            + @"(?:\[Ref [0-9A-F]+\]\r?\n)?"
            + @"[ \t]*at Verse\.PathGridDoorsBlockedJob\.Execute\(\) ",
            RegexOptions.CultureInvariant);

        /// <summary>A trace naming the mod anywhere (a frame, or a patch listed under one) is
        /// never ignored.</summary>
        private static readonly string[] OwnMarkers =
        {
            "AethericWonders", "Aetheric Wonders", "stormravenstudio", "AW_"
        };

        public static bool Matches(string message, string separateStack = null)
        {
            return message != null
                && Pattern.IsMatch(message)
                && !OwnMarkers.Any(m => message.IndexOf(m, StringComparison.Ordinal) >= 0
                    || (separateStack != null && separateStack.IndexOf(m, StringComparison.Ordinal) >= 0));
        }

        /// <summary>Writes the line that makes an ignored error visible. Safe from any thread: it
        /// is queued, so nothing is logged from inside the logging of the error itself.</summary>
        public static void Report(string message, string ignoredBy)
        {
            string firstLine = message.Split('\n')[0].TrimEnd('\r');
            PickleDriver.Post(() => Log.Message("[test steps] Ignored a known RimWorld 1.7 race ("
                + ignoredBy + "): " + firstLine));
        }
    }

    /// <summary>
    /// Keeps the known race out of Pickle's record of logged errors, which both its fail-on-error
    /// gate and its "no errors were logged" step read. Pickle offers no way to expect an error, so
    /// this patches the one method that records them. If that method is not there as expected,
    /// nothing is patched and nothing is ignored.
    /// </summary>
    [PickleSteps]
    public class ExpectedErrorHooks
    {
        private const string HarmonyId = "stormravenstudio.aethericwonders.steps.expectederrors";

        private static bool tried;

        [BeforeScenario]
        public void IgnoreKnownEngineRace(PickleContext ctx)
        {
            if (tried)
            {
                return;
            }
            tried = true;

            var record = AccessTools.Method("RimWorks.Pickle.LogWatch:RecordError", new[] { typeof(string) });
            if (record == null || record.ReturnType != typeof(void))
            {
                Log.Message("[test steps] Pickle's LogWatch.RecordError(string) was not found; no logged error is ignored.");
                return;
            }
            new Harmony(HarmonyId).Patch(record,
                prefix: new HarmonyMethod(typeof(ExpectedErrorHooks), nameof(RecordErrorPrefix)));
            Log.Message("[test steps] The known RimWorld 1.7 path grid race will not fail scenarios.");
        }

        /// <summary>False skips Pickle's recording of this error.</summary>
        private static bool RecordErrorPrefix(string __0)
        {
            if (!KnownEngineRace.Matches(__0))
            {
                return true;
            }
            KnownEngineRace.Report(__0, "Pickle's error gate");
            return false;
        }
    }
}
