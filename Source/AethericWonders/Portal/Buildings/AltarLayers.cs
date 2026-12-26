using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    public enum AltarLayerKind
    {
        BlackHole,
        Glow,
        Crystal,
        Chain,
        Surprise
    }

    /// <summary>
    /// One picture drawn with the altar. Places are in cells from the middle of the altar as drawn,
    /// x to the right and y down, as in the spec's Clarifications. A layer stands at
    /// <see cref="offset"/> with the size of its graphic.
    /// </summary>
    public class AltarLayer
    {
        public AltarLayerKind kind;
        public GraphicData graphic;

        public Vector2 offset;

        public AltitudeLayer altitude = AltitudeLayer.Building;

        /// <summary>Added to the altitude, to order layers that share one.</summary>
        public float nudge;

        public int minStep;
        public int maxStep = 3;

        /// <summary>Drawn only while the portal is open in this altar.</summary>
        public bool openOnly;

        /// <summary>Part of the brighter glow of the last upgrade.</summary>
        public bool brighter;

        public bool ShownAt(int step, bool open)
        {
            return step >= minStep && step <= maxStep && (open || !openOnly);
        }
    }

    /// <summary>A picture that now and then shows in the open altar instead of the black hole. It
    /// changes nothing but the look.</summary>
    public class AltarSurprise
    {
        /// <summary>Saved with the trip.</summary>
        public string name;

        /// <summary>The size of the altar, see-through outside the ring.</summary>
        public GraphicData graphic;

        /// <summary>0 for a picture that never comes up by chance.</summary>
        public float weight;

        private AltarLayer layer;

        /// <summary>Just above the black hole.</summary>
        public AltarLayer Layer => layer ?? (layer = new AltarLayer
        {
            kind = AltarLayerKind.Surprise,
            graphic = graphic,
            openOnly = true,
            nudge = 0.03f
        });
    }

    /// <summary>The altar's drawn layers, set on its Def.</summary>
    public class AltarLayersExtension : DefModExtension
    {
        /// <summary>The middle of the altar as drawn, from the middle of its footprint.</summary>
        public Vector2 drawnCentre;

        public List<AltarLayer> layers = new List<AltarLayer>();

        /// <summary>How often an opening shows a surprise.</summary>
        public float surpriseChance;

        public List<AltarSurprise> surprises = new List<AltarSurprise>();

        /// <summary>The name of the surprise a new trip shows, or null for the black hole.</summary>
        public string PickSurprise()
        {
            if (!Rand.Chance(surpriseChance))
            {
                return null;
            }
            return surprises.Where(s => s.weight > 0f).TryRandomElementByWeight(s => s.weight, out AltarSurprise picked)
                ? picked.name
                : null;
        }

        /// <summary>The listed surprise of this name, or null.</summary>
        public AltarSurprise Surprise(string name)
        {
            return name == null ? null : surprises.Find(s => s.name == name);
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (layers.Any(l => l.graphic == null))
            {
                yield return "every altar layer needs a graphic";
            }
            if (surprises.Any(s => s.name.NullOrEmpty()))
            {
                yield return "every surprise needs a name";
            }
            foreach (var same in surprises.Where(s => !s.name.NullOrEmpty()).GroupBy(s => s.name).Where(g => g.Count() > 1))
            {
                yield return "more than one surprise is called " + same.Key;
            }
            if (surprises.Any(s => s.graphic == null))
            {
                yield return "every surprise needs a graphic";
            }
        }
    }

    /// <summary>Draws what lies under, over and around the altar: the black hole of the open
    /// portal, the ground around it, and the crystals, chains and glow of its upgrades.</summary>
    public static class AltarLayers
    {
        /// <summary>The layers the altar is drawn with now.</summary>
        public static IEnumerable<AltarLayer> Shown(Building_PortalAltar altar)
        {
            AltarLayersExtension extension = altar.def.GetModExtension<AltarLayersExtension>();
            if (extension == null)
            {
                yield break;
            }
            int step = altar.UpgradeStep;
            PortalTrip trip = GameComponent_Portal.Instance?.Trip;
            bool open = trip?.altar == altar;
            foreach (AltarLayer layer in extension.layers)
            {
                if (layer.ShownAt(step, open))
                {
                    yield return layer;
                }
            }
            AltarSurprise surprise = open ? extension.Surprise(trip.surprise) : null;
            if (surprise != null)
            {
                yield return surprise.Layer;
            }
        }

        public static void Draw(Building_PortalAltar altar, Vector3 drawLoc)
        {
            AltarLayersExtension extension = altar.def.GetModExtension<AltarLayersExtension>();
            if (extension == null)
            {
                return;
            }
            Vector3 centre = At(drawLoc, extension.drawnCentre);
            foreach (AltarLayer layer in Shown(altar))
            {
                Vector3 position = At(centre, layer.offset);
                position.y = layer.altitude.AltitudeFor() + layer.nudge;
                Vector3 size = new Vector3(layer.graphic.drawSize.x, 1f, layer.graphic.drawSize.y);
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(position, Quaternion.identity, size),
                    layer.graphic.Graphic.MatSingle, 0);
            }
        }

        private static Vector3 At(Vector3 centre, Vector2 offset)
        {
            return centre + new Vector3(offset.x, 0f, -offset.y);
        }
    }
}
