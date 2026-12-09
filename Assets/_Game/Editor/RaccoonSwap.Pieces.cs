using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    public static partial class RaccoonSwap
    {
        /// <summary>Connected pieces of a mesh (triangles sharing corners, corners at one place count as shared).</summary>
        public static List<List<int>> Pieces(Vector3[] v, int[] tris, float weld)
        {
            var parent = Enumerable.Range(0, v.Length).ToArray();
            int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
            void Join(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var at = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] / weld);
                if (at.TryGetValue(key, out int j)) Join(i, j); else at[key] = i;
            }
            for (int t = 0; t < tris.Length; t += 3) { Join(tris[t], tris[t + 1]); Join(tris[t], tris[t + 2]); }
            var groups = new Dictionary<int, List<int>>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                int r = Find(tris[t]);
                if (!groups.TryGetValue(r, out var g)) groups[r] = g = new List<int>();
                g.Add(t);
            }
            return groups.Values.ToList();
        }

        [MenuItem("Tools/Hole Dev/Raccoon/Dump Pieces")]
        static void DumpPieces()
        {
            var sb = new StringBuilder();
            var id = File.Exists("Temp/raccoon_id.txt") ? File.ReadAllText("Temp/raccoon_id.txt").Trim() : "beach_cafe_02";
            var (fbx, _) = Models().First(m => m.id == id);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var f = go.GetComponentInChildren<MeshFilter>();
            var mesh = f.sharedMesh;
            var mats = f.GetComponent<Renderer>().sharedMaterials;
            var v = mesh.vertices;
            var all = new Bounds(v[0], Vector3.zero); foreach (var p in v) all.Encapsulate(p);
            sb.AppendLine($"{id}: bounds {all.min:F4} .. {all.max:F4}");
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                foreach (var g in Pieces(v, tris, all.size.magnitude * 1e-5f).OrderByDescending(g => g.Count))
                {
                    var b = new Bounds(v[tris[g[0]]], Vector3.zero);
                    foreach (int t in g) for (int k = 0; k < 3; k++) b.Encapsulate(v[tris[t + k]]);
                    float y0 = (b.min.y - all.min.y) / all.size.y, y1 = (b.max.y - all.min.y) / all.size.y;
                    sb.AppendLine($"  sub{s} {mats[s].name} tris {g.Count,5}  y {y0:F3}..{y1:F3}  x {(b.min.x - all.min.x) / all.size.x:F2}..{(b.max.x - all.min.x) / all.size.x:F2}  z {(b.min.z - all.min.z) / all.size.z:F2}..{(b.max.z - all.min.z) / all.size.z:F2}");
                }
            }
            File.WriteAllText("Temp/raccoon_pieces.txt", sb.ToString());
        }
    }
}
