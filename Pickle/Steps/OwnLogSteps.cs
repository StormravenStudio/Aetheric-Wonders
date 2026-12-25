using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using UnityEngine;
using Verse;

namespace AethericWonders.Steps
{
    /// <summary>Finds this mod's own warnings and errors by their prefix. The stock step for a mod's
    /// warnings doesn't see the ones logged while the game started.</summary>
    [PickleSteps]
    public class OwnLogSteps
    {
        /// <summary>What LogOnce puts in front of every warning and error. The mod logs nothing
        /// else with it.</summary>
        private const string Prefix = "[Aetheric Wonders]";

        [Then("Aetheric Wonders has logged no warning or error, startup included")]
        public Task NoWarningOrErrorOfOurs(PickleContext ctx)
        {
            return Harness.OnMain(() =>
            {
                // The game's log buffer knows the severity, but it can be cleared and only holds
                // the latest entries. The log file has everything since the game started.
                var found = new HashSet<string>(Log.Messages
                    .Where(m => m.type != LogMessageType.Message && m.text != null
                        && m.text.StartsWith(Prefix, StringComparison.Ordinal))
                    .Select(m => FirstLine(m.text)));

                string path = Application.consoleLogPath;
                ctx.Require(!string.IsNullOrEmpty(path) && File.Exists(path), "the game's log file was not found");
                // The game still has the file open.
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.StartsWith(Prefix, StringComparison.Ordinal))
                        {
                            found.Add(line);
                        }
                    }
                }

                ctx.Assert(found.Count == 0, "logged by Aetheric Wonders: " + string.Join(" | ", found));
            });
        }

        private static string FirstLine(string text) => text.Split('\n')[0].TrimEnd('\r');
    }
}
