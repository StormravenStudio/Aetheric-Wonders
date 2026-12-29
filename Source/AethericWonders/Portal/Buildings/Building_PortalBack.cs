using System.Collections.Generic;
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

        /// <summary>How long a ripple takes to travel out and fade.</summary>
        public int rippleTicks = 240;

        /// <summary>How much a ripple grows on the way, as a share of its size.</summary>
        public float rippleSpread = 0.12f;
    }

    /// <summary>The way back, on the far side. It belongs to one trip and is removed with it.
    /// The player can't damage, claim or deconstruct it.</summary>
    public class Building_PortalBack : Building_PortalEnd
    {
        public Building_PortalAltar altar;

        /// <summary>The puddle itself is printed into the map mesh, and the base method doesn't
        /// draw it again; it draws what the comps add.</summary>
        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            DrawRipples(drawLoc);
            if (Lit)
            {
                PortalShine.Draw(this, drawLoc);
            }
        }

        /// <summary>Two rings half a cycle apart, each growing as it fades in and out, on the
        /// puddle's centre and just under it.</summary>
        private void DrawRipples(Vector3 drawLoc)
        {
            PortalBackExtension extension = def.GetModExtension<PortalBackExtension>();
            GraphicData ripples = extension?.ripples;
            if (ripples == null)
            {
                return;
            }
            Vector3 center = drawLoc + ripples.drawOffset;
            float phase = PortalShine.Phase(extension.rippleTicks);
            for (int i = 0; i < 2; i++)
            {
                float t = Mathf.Repeat(phase + i * 0.5f, 1f);
                float wave = Mathf.Sin(Mathf.PI * t);
                float scale = 1f + (t - 0.5f) * extension.rippleSpread;
                center.y = drawLoc.y - Altitudes.AltInc * (0.5f + i * 0.1f);
                PortalShine.DrawPlane(center, ripples.drawSize * scale, ripples.Graphic.MatSingle,
                    new Color(1f, 1f, 1f, wave * wave));
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }
            PortalTrip trip = GameComponent_Portal.Instance?.Trip;
            if (trip == null || trip.portalBack != this || trip.altar == null)
            {
                yield break;
            }
            yield return new Command_Action
            {
                defaultLabel = "AW_ViewAltar".Translate(),
                defaultDesc = "AW_ViewAltarDesc".Translate(trip.TicksLeft.ToStringTicksToPeriod()),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/ViewCave"),
                action = () => CameraJumper.TryJumpAndSelect(trip.altar)
            };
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
