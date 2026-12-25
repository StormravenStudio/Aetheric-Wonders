using System.Linq;
using Verse;

namespace AethericWonders
{
    /// <summary>One altar per map, built or planned (FR-002).</summary>
    public class PlaceWorker_OneAltarPerMap : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map,
            Thing thingToIgnore = null, Thing thing = null)
        {
            if (!(checkingDef is ThingDef def))
            {
                return true;
            }
            bool another = new[] { def, def.blueprintDef, def.frameDef }
                .Where(d => d != null)
                .SelectMany(d => map.listerThings.ThingsOfDef(d))
                .Any(t => t != thingToIgnore && t != thing);
            return another ? new AcceptanceReport("AW_OneAltarPerMap".Translate()) : true;
        }
    }
}
