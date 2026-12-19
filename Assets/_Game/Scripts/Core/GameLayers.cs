using UnityEngine;

namespace HoleGame
{
    public static class GameLayers
    {
        public const int OnGround = 8;       // edible objects resting on the ground
        public const int HoleColliders = 10; // hole wall colliders (only touch falling objects)
        public const int InHole = 11;        // edible objects currently falling into a hole
        public const int Ground = 13;        // ground visuals + ground collider (stencil-cut by holes)
        /// <summary>A piece wider than the hole eating it (hole widths set by hand, LevelGrowth.WidthsByHand), past the rim:
        /// it drops straight down touching nothing, or the things standing round the opening would hold it up (2026-12-19).</summary>
        public const int WideDrop = 14;

        public const int EdibleMask = (1 << OnGround) | (1 << InHole);

        static bool s_configured;

        public static void ConfigureCollisionMatrix()
        {
            if (s_configured) return;
            s_configured = true;
            for (int i = 0; i < 32; i++)
            {
                Physics.IgnoreLayerCollision(HoleColliders, i, i != InHole);
            }
            Physics.IgnoreLayerCollision(InHole, Ground, true);
            Physics.IgnoreLayerCollision(OnGround, Ground, false);
            Physics.IgnoreLayerCollision(InHole, InHole, false);
            // Solid objects: what drops into a hole knocks against what still stands round it (no passing through).
            Physics.IgnoreLayerCollision(InHole, OnGround, false);
            for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(WideDrop, i, true);
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }
    }
}
