using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// 2026-12-16 (user: "bồn nước bị lỗi màu"): the stone fountain's water had white and pale patches where its
    /// up-facing water faces read stone-white texels of the atlas. Water faces are the up-facing ones that read blue,
    /// plus pale up-facing ones walled in by them; their texels go to the water's blue. The fixed texture is a copy in
    /// Built/stone_fountain_09 (the source jpg is left alone) and the material is pointed at it.
    /// </summary>
    static class FountainWaterFix
    {
        const string Dir = "Assets/Art/map09_lau_dai_co_tich/Built/stone_fountain_09";
        const string MeshPath = Dir + "/stone_fountain_09_mesh.asset";
        const string MatPath = Dir + "/stone_fountain_09.mat";
        const string OutPath = Dir + "/stone_fountain_09_albedo.png";

        [MenuItem("Tools/Hole Game/Models/Fix Fountain Water Colour")]
        static void Fix()
        {
            var log = new System.Text.StringBuilder();
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            var srcTex = mat ? mat.GetTexture("_MainTex") as Texture2D : null;
            if (!mesh || !srcTex) { File.WriteAllText("Temp/fountain_fix.txt", "missing mesh or texture"); return; }
            const string srcPath = "Assets/ThemeFix/anh Thanh/anh Thanh/Map 9/50_stone_fountain_09.jpg";
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(srcPath));
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32();

            var v = mesh.vertices; var uv = mesh.uv; var tris = mesh.triangles;
            int n = tris.Length / 3;
            var up = new bool[n]; var kind = new int[n]; // 0 other, 1 blue, 2 pale
            var mean = new Color[n];
            for (int t = 0; t < n; t++)
            {
                Vector3 a = v[tris[3 * t]], b = v[tris[3 * t + 1]], c = v[tris[3 * t + 2]];
                var nr = Vector3.Cross(b - a, c - a).normalized;
                up[t] = Mathf.Abs(nr.y) > 0.8f; // some water faces are wound the other way
                if (!up[t]) continue;
                var cols = Raster(uv[tris[3 * t]], uv[tris[3 * t + 1]], uv[tris[3 * t + 2]], w, h).Select(i => (Color)px[i]).ToList();
                if (cols.Count == 0) { var u = (uv[tris[3 * t]] + uv[tris[3 * t + 1]] + uv[tris[3 * t + 2]]) / 3f; cols.Add(tex.GetPixelBilinear(u.x, u.y)); }
                var m = new Color(cols.Average(q => q.r), cols.Average(q => q.g), cols.Average(q => q.b));
                mean[t] = m;
                Color.RGBToHSV(m, out var hh, out var ss, out var vv);
                kind[t] = hh > 0.45f && hh < 0.62f && ss > 0.35f ? 1 : ss < 0.3f && vv > 0.7f ? 2 : 0;
            }
            // Neighbours by shared positions (the mesh is split at UV seams).
            var key = new Dictionary<Vector3Int, List<int>>();
            Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
            for (int t = 0; t < n; t++)
                if (up[t])
                    for (int k = 0; k < 3; k++)
                    {
                        var kk = K(v[tris[3 * t + k]]);
                        if (!key.TryGetValue(kk, out var l)) key[kk] = l = new List<int>();
                        l.Add(t);
                    }
            var water = new bool[n];
            for (int t = 0; t < n; t++) water[t] = kind[t] == 1;
            // Pale up-facing faces whose neighbours are mostly water, grown a few times (a patch may be several faces).
            for (int pass = 0; pass < 6; pass++)
            {
                int added = 0;
                for (int t = 0; t < n; t++)
                {
                    if (water[t] || kind[t] != 2) continue;
                    var nb = new HashSet<int>();
                    for (int k = 0; k < 3; k++) foreach (var o in key[K(v[tris[3 * t + k]])]) if (o != t) nb.Add(o);
                    int wn = nb.Count(o => water[o]);
                    if (nb.Count > 0 && wn * 2 >= nb.Count) { water[t] = true; added++; }
                }
                if (added == 0) break;
            }
            var blues = Enumerable.Range(0, n).Where(t => kind[t] == 1).Select(t => mean[t]).ToList();
            var waterBlue = new Color(blues.Average(q => q.r), blues.Average(q => q.g), blues.Average(q => q.b), 1f);
            int painted = 0, faces = 0;
            for (int t = 0; t < n; t++)
            {
                if (!water[t]) continue;
                faces++;
                foreach (var i in Raster(uv[tris[3 * t]], uv[tris[3 * t + 1]], uv[tris[3 * t + 2]], w, h, 2))
                {
                    Color.RGBToHSV(px[i], out var hh, out var ss, out var vv);
                    if (ss < 0.3f && vv > 0.6f) { px[i] = waterBlue; painted++; }
                }
            }
            // Blue faces lying flat but facing down are water wound the wrong way: culled from above, they left a hole in the
            // basin. They get their own vertices, wound and lit upwards. Once flipped they face up, so a rerun changes nothing.
            var verts = v.ToList(); var norms = mesh.normals.ToList(); var uvs = uv.ToList();
            var tangents = mesh.tangents.Length == v.Length ? mesh.tangents.ToList() : null;
            var colors = mesh.colors.Length == v.Length ? mesh.colors.ToList() : null;
            int flipped = 0;
            for (int t = 0; t < n; t++)
            {
                Vector3 a = v[tris[3 * t]], b = v[tris[3 * t + 1]], c = v[tris[3 * t + 2]];
                if (Vector3.Cross(b - a, c - a).normalized.y > -0.8f || kind[t] != 1) continue;
                var idx = new[] { tris[3 * t], tris[3 * t + 2], tris[3 * t + 1] };
                for (int k = 0; k < 3; k++)
                {
                    int o = idx[k];
                    verts.Add(v[o]); norms.Add(Vector3.up); uvs.Add(uv[o]);
                    if (tangents != null) tangents.Add(mesh.tangents[o]);
                    if (colors != null) colors.Add(mesh.colors[o]);
                    tris[3 * t + k] = verts.Count - 1;
                }
                flipped++;
            }
            if (flipped > 0)
            {
                if (verts.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                var subs = Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetSubMesh(s)).ToList();
                mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
                if (tangents != null) mesh.SetTangents(tangents);
                if (colors != null) mesh.SetColors(colors);
                if (subs.Count == 1) mesh.SetTriangles(tris, 0);
                else foreach (var s in Enumerable.Range(0, subs.Count)) mesh.SetTriangles(tris.Skip(subs[s].indexStart).Take(subs[s].indexCount).ToArray(), s);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            log.AppendLine($"flipped {flipped} down-facing water faces");
            tex.SetPixels32(px);
            File.WriteAllBytes(OutPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(OutPath);
            var newTex = AssetDatabase.LoadAssetAtPath<Texture2D>(OutPath);
            mat.SetTexture("_MainTex", newTex);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            log.AppendLine($"tris {n}, up {up.Count(x => x)}, blue {kind.Count(k => k == 1)}, pale {kind.Count(k => k == 2)}, water faces {faces}, texels painted {painted}, blue {waterBlue}");
            File.WriteAllText("Temp/fountain_fix.txt", log.ToString());
        }

        /// <summary>Texel indices inside a UV triangle, grown by pad texels.</summary>
        static IEnumerable<int> Raster(Vector2 a, Vector2 b, Vector2 c, int w, int h, int pad = 0)
        {
            a = new Vector2(a.x * w, a.y * h); b = new Vector2(b.x * w, b.y * h); c = new Vector2(c.x * w, c.y * h);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)) - pad), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)) + pad);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)) - pad), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)) + pad);
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(area) < 1e-6f) yield break;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f);
                    if (DistToTri(p, a, b, c) <= pad) yield return y * w + x;
                }
        }

        static float DistToTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            if (!(neg && pos)) return 0f;
            return Mathf.Min(Seg(p, a, b), Seg(p, b, c), Seg(p, c, a));
        }

        static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
        static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
