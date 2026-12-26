using RimWorld;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    public class PortalBackExtension : DefModExtension
    {
        /// <summary>The gold ripples on the ground around the puddle, reaching past the
        /// footprint.</summary>
        public GraphicData ripples;
    }

    /// <summary>The way back, on the far side. It belongs to one trip and is removed with it.
    /// The player can't damage, claim or deconstruct it.</summary>
    public class Building_PortalBack : Building_PortalEnd
    {
        public Building_PortalAltar altar;

        /// <summary>Printed into the map mesh with the puddle, on the same centre and just under
        /// it.</summary>
        public override void Print(SectionLayer layer)
        {
            base.Print(layer);
            GraphicData ripples = def.GetModExtension<PortalBackExtension>()?.ripples;
            if (ripples == null)
            {
                return;
            }
            Vector3 center = this.TrueCenter() + ripples.drawOffset;
            center.y -= Altitudes.AltInc / 2f;
            Printer_Plane.PrintPlane(layer, center, ripples.drawSize, ripples.Graphic.MatSingle);
        }

        public override void PreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
        {
            absorbed = true;
        }

        public override AcceptanceReport ClaimableBy(Faction by)
        {
            return false;
        }

        public override AcceptanceReport DeconstructibleBy(Faction faction)
        {
            return false;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref altar, "altar");
        }
    }
}
