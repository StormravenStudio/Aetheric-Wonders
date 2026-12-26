using UnityEngine;
using Verse;

namespace AethericWonders
{
    public class PawnRenderNodeProperties_Ghost : PawnRenderNodeProperties
    {
        public GraphicData cloaked;
        public GraphicData uncloaked;
    }

    /// <summary>A ghost's body: see-through while cloaked, solid once the cloak is broken. The
    /// graphics are marked dirty when it breaks.</summary>
    public class PawnRenderNode_Ghost : PawnRenderNode
    {
        public PawnRenderNode_Ghost(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            var properties = (PawnRenderNodeProperties_Ghost)Props;
            bool cloaked = !(pawn is Pawn_GhostThief ghost) || ghost.Cloaked;
            return (cloaked ? properties.cloaked : properties.uncloaked).Graphic;
        }
    }

    /// <summary>The stolen stack, floating at the chest of the ghost that carries it.</summary>
    public static class GhostLootDrawing
    {
        private const float Size = 0.6f;
        private const float Above = 0.05f;
        private const float Below = 0.01f;

        /// <summary>How far from the ghost's middle towards the way it faces: at the chest seen
        /// from the front or back, and at the chest's front edge seen from the side.</summary>
        private const float Chest = 0.12f;
        private const float Side = 0.28f;

        /// <summary>What is drawn for this ghost, and where, when the ghost itself is drawn at
        /// <paramref name="drawLoc"/>. False with empty hands.</summary>
        public static bool TryGet(Pawn_GhostThief ghost, Vector3 drawLoc, out Thing loot, out Vector3 position)
        {
            loot = ghost.Loot;
            position = drawLoc;
            if (loot == null)
            {
                return false;
            }
            Rot4 facing = ghost.Rotation;
            if (facing == Rot4.North)
            {
                // Its far side: behind the body, seen only through a see-through cloak.
                position += new Vector3(0f, -Below, Chest);
            }
            else if (facing == Rot4.South)
            {
                position += new Vector3(0f, Above, -Chest);
            }
            else
            {
                // Half over the body.
                position += new Vector3(facing == Rot4.East ? Side : -Side, Above, -Chest);
            }
            return true;
        }

        public static void Draw(Pawn_GhostThief ghost, Vector3 drawLoc)
        {
            if (TryGet(ghost, drawLoc, out Thing loot, out Vector3 position))
            {
                Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(Size, 1f, Size));
                Graphics.DrawMesh(MeshPool.plane10, matrix, loot.Graphic.MatSingleFor(loot), 0);
            }
        }
    }
}
