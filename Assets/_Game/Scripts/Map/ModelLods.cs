using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Lighter copies of the map models (Tools/Hole Game/Levels/Build Model LODs). The full model is drawn whenever it
    /// is big on screen; RenderCuller swaps to a copy once it covers fewer pixels than the full detail could show.
    /// </summary>
    [CreateAssetMenu(menuName = "Hole Game/Model LODs")]
    public class ModelLods : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            public Mesh Full;
            public Mesh[] Lods;
        }

        public List<Entry> Entries = new List<Entry>();

        static ModelLods s_loaded;
        static Dictionary<Mesh, Mesh[]> s_map;

        /// <summary>Full mesh first, then the lighter copies; null when the mesh has none.</summary>
        public static Mesh[] For(Mesh full)
        {
            if (!full) return null;
            if (s_map == null)
            {
                s_map = new Dictionary<Mesh, Mesh[]>();
                if (!s_loaded) s_loaded = Resources.Load<ModelLods>("ModelLods");
                if (s_loaded)
                    foreach (var e in s_loaded.Entries)
                    {
                        if (!e.Full || e.Lods == null || e.Lods.Length == 0) continue;
                        var chain = new Mesh[e.Lods.Length + 1];
                        chain[0] = e.Full;
                        for (int i = 0; i < e.Lods.Length; i++) chain[i + 1] = e.Lods[i] ? e.Lods[i] : chain[i];
                        s_map[e.Full] = chain;
                    }
            }
            return s_map.TryGetValue(full, out var lods) ? lods : null;
        }

        /// <summary>The full model of a mesh the map may be drawing as a lighter copy (itself when it is not one).</summary>
        public static Mesh FullOf(Mesh mesh)
        {
            if (!mesh) return mesh;
            For(mesh); // builds the tables
            if (s_full == null)
            {
                s_full = new Dictionary<Mesh, Mesh>();
                foreach (var kv in s_map)
                    foreach (var m in kv.Value) if (m) s_full[m] = kv.Key;
            }
            return s_full.TryGetValue(mesh, out var full) ? full : mesh;
        }

        static Dictionary<Mesh, Mesh> s_full;

        /// <summary>Editor: drop the cached table after the asset was rebuilt.</summary>
        public static void Reload() { s_map = null; s_loaded = null; s_full = null; }
    }
}
