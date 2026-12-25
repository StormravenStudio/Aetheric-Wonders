using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace AethericWonders
{
    /// <summary>The far side of a portal: a camp-like map on the world map, which is why anyone
    /// left there can walk home (specs/001-aether-portal/research.md, R2). Unlike a camp, its map
    /// is kept while the portal is open.</summary>
    public class PortalDestination : MapParent
    {
        public bool tripOpen;

        public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
        {
            alsoRemoveWorldObject = false;
            if (tripOpen
                || Map.mapPawns.AnyPawnBlockingMapRemoval
                || TransporterUtility.IncomingTransporterPreventingMapRemoval(Map))
            {
                return false;
            }
            alsoRemoveWorldObject = true;
            return true;
        }

        /// <summary>While the portal is open the storyteller leaves this map alone: the only dangers
        /// are what comes through the portal. Afterwards it is a camp like any other.</summary>
        public override IEnumerable<IncidentTargetTagDef> IncidentTargetTags()
        {
            if (tripOpen)
            {
                yield break;
            }
            foreach (IncidentTargetTagDef tag in base.IncidentTargetTags())
            {
                yield return tag;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref tripOpen, "tripOpen");
        }
    }
}
