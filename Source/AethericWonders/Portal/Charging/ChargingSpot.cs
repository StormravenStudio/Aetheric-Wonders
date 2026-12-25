using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>Where someone stands to channel or meditate: a free cell at the altar's edge, so
    /// that several can work at once.</summary>
    internal static class ChargingSpot
    {
        public static bool TryFind(Pawn pawn, Building_PortalAltar altar, Danger maxDanger, out IntVec3 spot)
        {
            Map map = altar.Map;
            spot = GenAdj.CellsAdjacent8Way(altar)
                .Where(c => c.InBounds(map) && c.Standable(map) && !c.IsForbidden(pawn)
                    && pawn.CanReserveSittableOrSpot(c) && pawn.CanReach(c, PathEndMode.OnCell, maxDanger))
                .OrderBy(c => c.DistanceToSquared(pawn.Position))
                .DefaultIfEmpty(IntVec3.Invalid)
                .First();
            return spot.IsValid;
        }
    }
}
