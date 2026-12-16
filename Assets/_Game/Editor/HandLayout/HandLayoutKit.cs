using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// The "tray" of one level scene for hand layout (2026-12-16): what the map held when it was cleared, one template per
    /// kind (a single item of one model and level, or a pile of one model and size) with how many the map must get back.
    /// Lives next to its templates in Assets/_Game/Editor/HandLayoutKits/&lt;scene&gt;/ (an Editor folder: never in a build).
    /// </summary>
    public class HandLayoutKit : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("Model name of the item root (gift_box_08).")]
            public string Key;
            public int Level;
            [Tooltip("0: a single item. N: a pile (Pile_ folder) of N items.")]
            public int PileSize;
            [Tooltip("Category folder under <scene>_FallingObjects it goes in (Items_gift_box_08, Items_piles, Building_...).")]
            public string Folder;
            [Tooltip("The template: root at the origin, no turn, its own scale.")]
            public GameObject Prefab;
            [Tooltip("How many the map had: items for a single kind, piles for a pile kind.")]
            public int Target;
            [Tooltip("Footprint radius on the ground (m), for spacing.")]
            public float Radius;
            [Tooltip("Height of the root above the ground plane where the map had it.")]
            public float Y;
            [Tooltip("Off: it belongs on the water (speedboats).")]
            public bool OnLand = true;
            [Tooltip("Vehicles: every route the map's vehicles of this kind drove (world space). A placed one goes onto the nearest.")]
            public List<Route> Routes = new List<Route>();
        }

        [Serializable]
        public class Route
        {
            public List<Vector3> Points = new List<Vector3>();
            public bool Loop = true;
        }

        public string Scene;
        public string Created;
        public List<Entry> Entries = new List<Entry>();
    }
}
