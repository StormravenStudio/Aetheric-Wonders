using RimWorld.Planet;
using Verse;

namespace AethericWonders
{
    /// <summary>What happens in an encounter. One instance for each <see cref="EncounterDef"/>,
    /// holding nothing that needs saving. The scheduler catches and logs what a worker throws.</summary>
    public abstract class EncounterWorker
    {
        public EncounterDef def;

        /// <summary>Asked before each roll that could succeed. No means nothing happens and nothing
        /// is announced.</summary>
        public virtual bool CanHappen(EncounterContext c) => true;

        /// <summary>Makes it happen. False means nothing happened. The base sends the alert, which
        /// points at what arrived.</summary>
        public abstract bool TryStart(EncounterContext c, out LookTargets arrived);

        /// <summary>The portal is closing. The portal back still stands.</summary>
        public virtual void PortalClosing(PortalTrip trip)
        {
        }

        /// <summary>The encounter's own options, drawn under its switch while it is on.</summary>
        public virtual void DoOptions(Listing_Standard listing, AethericWondersSettings settings)
        {
        }
    }
}
