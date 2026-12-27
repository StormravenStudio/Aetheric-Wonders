using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>One open portal, from the moment it opens to the moment it closes
    /// (specs/001-aether-portal/data-model.md, Trip).</summary>
    public class PortalTrip : IExposable
    {
        public Building_PortalAltar altar;
        public Building_PortalBack portalBack;
        public PortalDestination destination;

        public int openedTick;

        /// <summary>Fixed at opening, so that changed options don't affect this trip.</summary>
        public int closesTick;

        /// <summary>How long the trip was set to last when it opened.</summary>
        public int lengthTicks = 3 * GenDate.TicksPerDay;

        /// <summary>The one low-time warning has been given.</summary>
        public bool warned;

        /// <summary>The warning comes with half a day left, or at half its time for a trip shorter
        /// than a day.</summary>
        public int WarnTicks => System.Math.Min(GenDate.TicksPerDay, lengthTicks) / 2;

        /// <summary>No new encounter starts within an hour of this. Far in the past until the
        /// first one.</summary>
        public int lastEncounterTick = -GenDate.TicksPerDay;

        /// <summary>The name of the picture shown instead of the black hole, or null. Picked once,
        /// when the trip begins.</summary>
        public string surprise;

        /// <summary>Not saved: guards against closing twice.</summary>
        public bool closing;

        public int TicksLeft => System.Math.Max(0, closesTick - Find.TickManager.TicksGame);

        public void ExposeData()
        {
            Scribe_References.Look(ref altar, "altar");
            Scribe_References.Look(ref portalBack, "portalBack");
            Scribe_References.Look(ref destination, "destination");
            Scribe_Values.Look(ref openedTick, "openedTick");
            Scribe_Values.Look(ref closesTick, "closesTick");
            Scribe_Values.Look(ref lengthTicks, "lengthTicks", 3 * GenDate.TicksPerDay);
            Scribe_Values.Look(ref warned, "warned");
            Scribe_Values.Look(ref lastEncounterTick, "lastEncounterTick", -GenDate.TicksPerDay);
            Scribe_Values.Look(ref surprise, "surprise");
        }
    }
}
