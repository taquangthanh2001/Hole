using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Tools/Hole Dev/Analyze Repeated Meshes: how the triangles of the most repeated Neon models are spent, for the
    /// pack mesh and the game's copy: pieces (welded by position), tiny pieces, degenerate faces, open edges,
    /// and the share of faces no ray from outside reaches. Written to Temp/mesh_analysis.txt.
    /// </summary>
    public static class DevMeshAnalysis
    {
        static readonly string[] Paths =
        {
            "Buildings/apartment_floor/apartment_floor", "Buildings/office_floor/office_floor", "Props/seawall/seawall",
        };

        [MenuItem("Tools/Hole Dev/Analyze Repeated Meshes")]
        static void Run()
        {
            var sb = new StringBuilder();
            foreach (var p in Paths)
            {
                string model = Path.GetFileName(p);
                var fbx = AssetDatabase.LoadAllAssetsAtPath($"Assets/Art/NeonToytown/{p}.fbx").OfType<Mesh>().ToList();
                sb.AppendLine($"== {model}: fbx meshes {fbx.Count}");
                foreach (var m in fbx) Analyze(sb, "pack", m);
                Analyze(sb, "game", AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Art/NeonToytown/Optimized/{model}.asset"));
            }
            File.WriteAllText("Temp/mesh_analysis.txt", sb.ToString());
        }

        static void Analyze(StringBuilder sb, string label, Mesh m)
        {
            var v = m.vertices;
            var t = m.triangles;
            int tris = t.Length / 3;
            // Weld by position.
            var weld = new Dictionary<Vector3Int, int>();
            var id = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] * 10000f);
                if (!weld.TryGetValue(key, out int w)) { w = weld.Count; weld[key] = w; }
                id[i] = w;
            }
            var parent = Enumerable.Range(0, weld.Count).ToArray();
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            var edges = new Dictionary<(int, int), int>();
            int degenerate = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = id[t[i]], b = id[t[i + 1]], c = id[t[i + 2]];
                parent[Find(a)] = Find(b);
                parent[Find(b)] = Find(c);
                float area = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude * 0.5f;
                if (area < 1e-7f) degenerate++;
                foreach (var e in new[] { (a, b), (b, c), (c, a) })
                {
                    var k = e.Item1 < e.Item2 ? e : (e.Item2, e.Item1);
                    edges.TryGetValue(k, out int n);
                    edges[k] = n + 1;
                }
            }
            var pieces = new Dictionary<int, int>();
            for (int i = 0; i < t.Length; i += 3)
            {
                int r = Find(id[t[i]]);
                pieces.TryGetValue(r, out int n);
                pieces[r] = n + 1;
            }
            var sizes = pieces.Values.OrderByDescending(x => x).ToList();
            int open = edges.Values.Count(n => n == 1);
            int nonManifold = edges.Values.Count(n => n > 2);

            // Faces no outside ray reaches: rays from outside the box at each face, against a temporary collider.
            var go = new GameObject("Probe") { hideFlags = HideFlags.DontSave };
            go.transform.position = new Vector3(0, -3000, 0);
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = m;
            Physics.SyncTransforms();
            var seen = new bool[tris];
            var bounds = m.bounds;
            float reach = bounds.extents.magnitude * 3f;
            var rng = new System.Random(7);
            for (int r = 0; r < 60000; r++)
            {
                var dir = new Vector3((float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1)).normalized;
                var target = bounds.center + Vector3.Scale(bounds.extents, new Vector3((float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1)));
                var origin = go.transform.position + target + dir * reach;
                if (col.Raycast(new Ray(origin, -dir), out var hit, reach * 2f) && hit.triangleIndex >= 0) seen[hit.triangleIndex] = true;
            }
            Object.DestroyImmediate(go);

            sb.AppendLine($"  [{label}] tris {tris} verts {v.Length} welded {weld.Count} size {bounds.size} submeshes {m.subMeshCount}");
            sb.AppendLine($"    pieces {sizes.Count}: largest {string.Join(",", sizes.Take(8))} | pieces under 30 tris {sizes.Count(x => x < 30)} holding {sizes.Where(x => x < 30).Sum()} tris");
            sb.AppendLine($"    degenerate {degenerate} open edges {open} non-manifold edges {nonManifold} | faces seen from outside {seen.Count(x => x)} of {tris}");
        }
    }
}
