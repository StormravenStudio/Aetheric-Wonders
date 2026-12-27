using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace AethericWonders.Steps
{
    /// <summary>
    /// Collects the errors and warnings the game logs while a capture is open, and applies the log
    /// rule to them: every error fails (except <see cref="KnownEngineRace"/>), a warning fails only
    /// if it involves this mod.
    /// Start and Stop on the main thread; the callbacks may run on any thread.
    /// </summary>
    internal static class LogCapture
    {
        private const string HarmonyId = "stormravenstudio.aethericwonders.steps.log";

        private static readonly string[] Markers =
        {
            "AethericWonders", "Aetheric Wonders", "stormravenstudio", "AW_"
        };

        private static bool patched;
        private static volatile bool capturing;
        private static readonly List<string> Failing = new List<string>();

        /// <summary>How deep this thread is inside Log.Error / Log.Warning (Unity callbacks raised
        /// from in there are the same line).</summary>
        [ThreadStatic]
        private static int insideLogCall;

        public static bool IsCapturing => capturing;

        public static void Start()
        {
            if (!patched)
            {
                var error = AccessTools.Method(typeof(Log), nameof(Log.Error), new[] { typeof(string) });
                var warning = AccessTools.Method(typeof(Log), nameof(Log.Warning), new[] { typeof(string) });
                var harmony = new Harmony(HarmonyId);
                var prefix = new HarmonyMethod(typeof(LogCapture), nameof(EnterPrefix));
                var finalizer = new HarmonyMethod(typeof(LogCapture), nameof(LeaveFinalizer));
                harmony.Patch(error, prefix: prefix, postfix: new HarmonyMethod(typeof(LogCapture), nameof(ErrorPostfix)), finalizer: finalizer);
                harmony.Patch(warning, prefix: prefix, postfix: new HarmonyMethod(typeof(LogCapture), nameof(WarningPostfix)), finalizer: finalizer);
                Application.logMessageReceivedThreaded += OnUnityLog;
                patched = true;
            }

            lock (Failing)
            {
                Failing.Clear();
            }
            capturing = true;
        }

        /// <summary>Stops capturing and returns the lines that fail the log rule.</summary>
        public static List<string> Stop()
        {
            capturing = false;
            lock (Failing)
            {
                return Failing.ToList();
            }
        }

        private static void EnterPrefix() => insideLogCall++;

        private static Exception LeaveFinalizer(Exception __exception)
        {
            insideLogCall = Math.Max(0, insideLogCall - 1);
            return __exception;
        }

        private static void ErrorPostfix(string __0)
        {
            if (!capturing)
            {
                return;
            }
            if (KnownEngineRace.Matches(__0))
            {
                KnownEngineRace.Report(__0, "log capture");
                return;
            }
            Add("error: " + __0);
        }

        private static void WarningPostfix(string __0)
        {
            if (!capturing || __0 == null)
            {
                return;
            }
            // The steps' own frames would make every warning logged during a step look like ours.
            string stack = string.Join("\n", (Environment.StackTrace ?? string.Empty).Split('\n')
                .Where(l => l.IndexOf("AethericWonders.Steps", StringComparison.Ordinal) < 0));
            if (Markers.Any(m => __0.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0
                || stack.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                Add("warning involving this mod: " + __0);
            }
        }

        private static void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (capturing && insideLogCall == 0 && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            {
                if (KnownEngineRace.Matches(condition, stackTrace))
                {
                    KnownEngineRace.Report(condition, "log capture");
                    return;
                }
                Add("error (Unity): " + condition + "\n" + stackTrace);
            }
        }

        private static void Add(string line)
        {
            lock (Failing)
            {
                Failing.Add(line);
            }
        }
    }
}
