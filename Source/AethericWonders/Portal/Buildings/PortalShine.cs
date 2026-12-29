using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>The soft golden shine over an open end of the portal, set on its Def. The light it
    /// casts is the Def's glower, not this.</summary>
    public class PortalShineExtension : DefModExtension
    {
        public Color color = new Color(1f, 0.75f, 0.25f);

        /// <summary>The size of the halo in cells.</summary>
        public Vector2 size = new Vector2(4f, 4f);

        /// <summary>The weakest and strongest of the pulse, 0 to 1.</summary>
        public float minStrength = 0.1f;
        public float maxStrength = 0.3f;

        /// <summary>How long one pulse takes.</summary>
        public int pulseTicks = 300;

        public AltitudeLayer altitude = AltitudeLayer.MoteOverhead;
    }

    /// <summary>Draws the shine. Its picture is a plain ring of light made here, clear in the
    /// middle so that what is in the portal stays as it is.</summary>
    [StaticConstructorOnStartup]
    public static class PortalShine
    {
        private const int Pixels = 128;

        /// <summary>Where the ring is brightest and how wide it is, as shares of the half size.</summary>
        private const float RingAt = 0.62f;
        private const float RingWidth = 0.22f;

        private static readonly Material Halo = MaterialPool.MatFrom(MakeHalo(), ShaderDatabase.MoteGlow, Color.white);
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        public static void Draw(Thing thing, Vector3 drawLoc)
        {
            PortalShineExtension shine = thing.def.GetModExtension<PortalShineExtension>();
            if (shine == null)
            {
                return;
            }
            float wave = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Phase(shine.pulseTicks));
            Color color = shine.color;
            color.a = Mathf.Lerp(shine.minStrength, shine.maxStrength, wave);
            drawLoc.y = shine.altitude.AltitudeFor();
            DrawPlane(drawLoc, shine.size, Halo, color);
        }

        /// <summary>How far through a cycle of this length the game is, from 0 to 1.</summary>
        public static float Phase(int ticks)
        {
            int length = Mathf.Max(1, ticks);
            return (Find.TickManager.TicksGame % length) / (float)length;
        }

        /// <summary>A flat picture tinted for this one draw.</summary>
        public static void DrawPlane(Vector3 centre, Vector2 size, Material material, Color color)
        {
            Block.SetColor(ShaderPropertyIDs.Color, color);
            Matrix4x4 matrix = Matrix4x4.TRS(centre, Quaternion.identity, new Vector3(size.x, 1f, size.y));
            Graphics.DrawMesh(MeshPool.plane10, matrix, material, 0, null, 0, Block);
        }

        private static Texture2D MakeHalo()
        {
            Texture2D texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false)
            {
                name = "AW_PortalShine",
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[Pixels * Pixels];
            float half = (Pixels - 1) / 2f;
            for (int y = 0; y < Pixels; y++)
            {
                for (int x = 0; x < Pixels; x++)
                {
                    float r = new Vector2(x - half, y - half).magnitude / half;
                    float off = (r - RingAt) / RingWidth;
                    // Fades to nothing before the edge of the picture.
                    float strength = Mathf.Exp(-off * off) * Mathf.Clamp01((1f - r) * 5f);
                    pixels[y * Pixels + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(strength * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
