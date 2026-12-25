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
                // The game's log buffer can be cleared and only holds the latest entries; the log
                // file has everything since the game started. A logging framework may put its own
                // text in front of ours and change the severity, so only the prefix counts.
                var found = new HashSet<string>(Log.Messages
                    .Where(m => m.text != null && m.text.Contains(Prefix))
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
                        if (line.Contains(Prefix))
                        {
                            found.Add(line);
                        }
                    }
                }

                // Without the prefix, so that this report, once logged, isn't found by a rerun.
                ctx.Assert(found.Count == 0, "logged by Aetheric Wonders: "
                    + string.Join(" | ", found.Select(f => f.Replace(Prefix, string.Empty))));
            });
        }

        private static string FirstLine(string text) => text.Split('\n')[0].TrimEnd('\r');
    }
}
