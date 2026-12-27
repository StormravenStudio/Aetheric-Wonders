using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>One end of the portal, as seen from an encounter.</summary>
    public enum EncounterEnd
    {
        Home,
        Away
    }

    /// <summary>Where and when an encounter is about to happen.</summary>
    public class EncounterContext
    {
        public PortalTrip trip;
        public EncounterEnd end;
        public Map map;

        /// <summary>A free cell beside the portal end, or invalid if there is none.</summary>
        public IntVec3 arrivalCell = IntVec3.Invalid;

        public int upgradeStep;

        /// <summary>The altar at home, the portal back on the far side.</summary>
        public Building_PortalEnd PortalEnd =>
            end == EncounterEnd.Home ? (Building_PortalEnd)trip.altar : trip.portalBack;

        /// <summary>Null if that end of the trip no longer stands.</summary>
        public static EncounterContext For(PortalTrip trip, EncounterEnd end, int upgradeStep)
        {
            var context = new EncounterContext { trip = trip, end = end, upgradeStep = upgradeStep };
            Building_PortalEnd portalEnd = context.PortalEnd;
            if (portalEnd == null || !portalEnd.Spawned)
            {
                return null;
            }
            context.map = portalEnd.Map;
            if (context.TryFindCellNearEnd(out IntVec3 cell))
            {
                context.arrivalCell = cell;
            }
            return context;
        }

        /// <summary>A cell to stand on beside the portal end, on its side of any wall or closed
        /// door.</summary>
        public bool TryFindCellNearEnd(out IntVec3 cell)
        {
            Building_PortalEnd portalEnd = PortalEnd;
            CellRect footprint = portalEnd.OccupiedRect();
            bool Fits(IntVec3 c) => c.Standable(map) && !c.Fogged(map) && !footprint.Contains(c)
                && map.reachability.CanReach(c, portalEnd, PathEndMode.Touch,
                    TraverseParms.For(TraverseMode.NoPassClosedDoors));
            return CellFinder.TryFindRandomCellNear(portalEnd.Position, map, 4, Fits, out cell)
                || CellFinder.TryFindRandomCellNear(portalEnd.Position, map, 7, Fits, out cell);
        }
    }
}
