using System.Collections.Generic;
using Verse;

namespace AethericWonders
{
    /// <summary>Logs a failure the first time only, until the game restarts. The caller's key says
    /// what counts as the same failure.</summary>
    public static class LogOnce
    {
        private const string Prefix = "[Aetheric Wonders] ";

        private static readonly HashSet<string> Seen = new HashSet<string>();

        public static void Error(string key, string message)
        {
            if (Seen.Add(key))
            {
                Log.Error(Prefix + message);
            }
        }

        public static void Warning(string key, string message)
        {
            if (Seen.Add(key))
            {
                Log.Warning(Prefix + message);
            }
        }
    }
}
