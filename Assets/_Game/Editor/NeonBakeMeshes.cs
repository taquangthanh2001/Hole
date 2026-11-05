using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Low-poly copy with a new texture, for the models repeated hundreds of times on a map (floor modules, sea wall).
    /// Their UVs are cut into many islands and the simplifier never collapses a seam vertex into a plain one, so
    /// plain simplifying stalls at thousands of triangles. Here the shape is simplified on its own instead: faces no
    /// outside view reaches are dropped, vertices are welded, the shape goes down to the target, gets new
    /// box-projected UVs, and the pack model's colours are projected onto a new texture.
    /// </summary>
    public static class NeonBakeMeshes
    {
        const float ProbeOffset = 0.3f;
        const int PaddingTexels = 4;

        /// <summary>Returns the new mesh and writes its texture to texPath.</summary>
        public static Mesh Bake(Mesh high, string albedoPath, int target, int texSize, string texPath, List<string> report)
        {
            var probe = new GameObject("BakeProbe") { hideFlags = HideFlags.DontSave };
            try
            {
                probe.transform.position = new Vector3(0, -4000, 0);
                var collider = probe.AddComponent<MeshCollider>();
                collider.sharedMesh = high;
                Physics.SyncTransforms();

                var visible = VisibleFaces(high, collider, probe.transform.position);
                var shape = WeldedShape(high, visible);
                int kept = shape.triangles.Length / 3;
                var simplifier = new MeshSimplifier
                {
                    SimplificationOptions = new SimplificationOptions
                    {
                        PreserveBorderEdges = false,
                        PreserveUVSeamEdges = false,
                        PreserveUVFoldoverEdges = false,
                        PreserveSurfaceCurvature = false,
                        EnableSmartLink = false,
                        VertexLinkDistance = double.Epsilon,
                        MaxIterationCount = 300,
                        Agressiveness = 7.0,
                        UVComponentCount = 2,
                    },
                };
                simplifier.Initialize(shape);
                simplifier.SimplifyMesh(Mathf.Clamp01(target / (float)kept));
                var low = simplifier.ToMesh();
                Object.DestroyImmediate(shape);

                var result = Unwrap(low);
                Object.DestroyImmediate(low);
                BakeTexture(result, high, collider, probe.transform.position, albedoPath, texSize, texPath, out float filled);
                report.Add($"  baked {high.name}: {high.triangles.Length / 3} tris, {kept} visible, {result.triangles.Length / 3} final, {filled:P0} of texels hit, {texSize}px");
                return result;
            }
            finally { Object.DestroyImmediate(probe); }
        }

        // ---------------------------------------------------------------- hidden faces

        /// <summary>A face stays if a ray from outside reaches any of 4 points on it from any of 26 directions around its normal.</summary>
        static bool[] VisibleFaces(Mesh m, MeshCollider collider, Vector3 at)
        {
            var v = m.vertices;
            var t = m.triangles;
            var dirs = new List<Vector3>();
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                    for (int c = -1; c <= 1; c++)
                        if (a != 0 || b != 0 || c != 0) dirs.Add(new Vector3(a, b, c).normalized);
            float reach = m.bounds.extents.magnitude * 3f + 1f;
            var seen = new bool[t.Length / 3];
            for (int f = 0; f < seen.Length; f++)
            {
                Vector3 a = v[t[f * 3]], b = v[t[f * 3 + 1]], c = v[t[f * 3 + 2]];
                var n = Vector3.Cross(b - a, c - a).normalized;
                var center = (a + b + c) / 3f;
                var points = new[] { center, Vector3.Lerp(center, a, 0.8f), Vector3.Lerp(center, b, 0.8f), Vector3.Lerp(center, c, 0.8f) };
                foreach (var p in points)
                {
                    foreach (var d0 in dirs)
                    {
                        var d = d0;
                        if (Vector3.Dot(d, n) <= 0.05f) continue;
                        var origin = at + p + d * reach;
                        if (collider.Raycast(new Ray(origin, -d), out var hit, reach + 0.01f) &&
                            (hit.triangleIndex == f || (hit.point - (at + p)).sqrMagnitude < 1e-6f))
                        {
                            seen[f] = true;
                            break;
                        }
                    }
                    if (seen[f]) break;
                }
            }
            return seen;
        }

        /// <summary>Only positions, one vertex per position: nothing but the shape holds the simplifier back.</summary>
        static Mesh WeldedShape(Mesh m, bool[] keep)
        {
            var v = m.vertices;
            var t = m.triangles;
            var map = new Dictionary<Vector3Int, int>();
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int Id(int i)
            {
                var key = Vector3Int.RoundToInt(v[i] * 10000f);
                if (!map.TryGetValue(key, out int id)) { id = verts.Count; map[key] = id; verts.Add(v[i]); }
                return id;
            }
            for (int f = 0; f < keep.Length; f++)
            {
                if (!keep[f]) continue;
                int a = Id(t[f * 3]), b = Id(t[f * 3 + 1]), c = Id(t[f * 3 + 2]);
                if (a == b || b == c || a == c) continue;
                tris.Add(a); tris.Add(b); tris.Add(c);
            }
            var shape = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            shape.SetVertices(verts);
            shape.SetTriangles(tris, 0);
            shape.RecalculateNormals();
            return shape;
        }

        // ---------------------------------------------------------------- new UVs

        /// <summary>Faces grouped by main direction and contact into flat charts, packed into shelves at one texel density.</summary>
        static Mesh Unwrap(Mesh low)
        {
            var v = low.vertices;
            var t = low.triangles;
            int faces = t.Length / 3;
            var normals = new Vector3[faces];
            var axis = new int[faces];
            for (int f = 0; f < faces; f++)
            {
                var n = Vector3.Cross(v[t[f * 3 + 1]] - v[t[f * 3]], v[t[f * 3 + 2]] - v[t[f * 3]]).normalized;
                normals[f] = n;
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                axis[f] = ay >= ax && ay >= az ? (n.y > 0 ? 0 : 1) : ax >= az ? (n.x > 0 ? 2 : 3) : (n.z > 0 ? 4 : 5);
            }

            // Charts: faces of one direction joined through shared edges.
            var parent = Enumerable.Range(0, faces).ToArray();
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            var edgeOwner = new Dictionary<(int, int), int>();
            var vertexFaces = new List<int>[v.Length];
            for (int f = 0; f < faces; f++)
                for (int e = 0; e < 3; e++)
                {
                    int a = t[f * 3 + e], b = t[f * 3 + (e + 1) % 3];
                    (vertexFaces[a] ??= new List<int>()).Add(f);
                    var key = a < b ? (a, b) : (b, a);
                    if (edgeOwner.TryGetValue(key, out int other)) { if (axis[other] == axis[f]) parent[Find(f)] = Find(other); }
                    else edgeOwner[key] = f;
                }

            var charts = new Dictionary<int, List<int>>();
            for (int f = 0; f < faces; f++)
            {
                int r = Find(f);
                if (!charts.TryGetValue(r, out var list)) charts[r] = list = new List<int>();
                list.Add(f);
            }

            Vector2 Project(Vector3 p, int a) => a <= 1 ? new Vector2(p.x, p.z) : a <= 3 ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);

            var infos = charts.Values.Select(list =>
            {
                int a = axis[list[0]];
                var min = new Vector2(float.MaxValue, float.MaxValue);
                var max = new Vector2(float.MinValue, float.MinValue);
                foreach (var f in list)
                    for (int e = 0; e < 3; e++)
                    {
                        var q = Project(v[t[f * 3 + e]], a);
                        min = Vector2.Min(min, q);
                        max = Vector2.Max(max, q);
                    }
                return (faces: list, axis: a, min, size: max - min);
            }).OrderByDescending(c => c.size.y).ToList();

            // The largest density at which all charts fit on shelves.
            float pad = PaddingTexels / 1024f * 2f;
            bool Fits(float s, out Vector2[] offsets)
            {
                offsets = new Vector2[infos.Count];
                float x = pad, y = pad, row = 0f;
                for (int i = 0; i < infos.Count; i++)
                {
                    var size = infos[i].size * s;
                    if (x + size.x + pad > 1f) { x = pad; y += row + pad; row = 0f; }
                    if (x + size.x + pad > 1f || y + size.y + pad > 1f) return false;
                    offsets[i] = new Vector2(x, y);
                    x += size.x + pad;
                    row = Mathf.Max(row, size.y);
                }
                return true;
            }
            float lo = 0.0001f, hi = 100f;
            for (int i = 0; i < 40; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (Fits(mid, out _)) lo = mid; else hi = mid;
            }
            Fits(lo, out var placed);

            // One output vertex per position + chart + smoothed normal (hard edges stay hard).
            var outVerts = new List<Vector3>();
            var outNormals = new List<Vector3>();
            var outUv = new List<Vector2>();
            var outTris = new List<int>();
            var cache = new Dictionary<(int, int, Vector3Int), int>();
            for (int c = 0; c < infos.Count; c++)
            {
                var info = infos[c];
                foreach (var f in info.faces)
                    for (int e = 0; e < 3; e++)
                    {
                        int i = t[f * 3 + e];
                        var sum = Vector3.zero;
                        foreach (var g in vertexFaces[i])
                            if (Vector3.Dot(normals[g], normals[f]) > 0.64f) sum += normals[g]; // within about 50 degrees
                        var n = sum.normalized;
                        var key = (i, c, Vector3Int.RoundToInt(n * 100f));
                        if (!cache.TryGetValue(key, out int id))
                        {
                            id = outVerts.Count;
                            cache[key] = id;
                            outVerts.Add(v[i]);
                            outNormals.Add(n);
                            outUv.Add((Project(v[i], info.axis) - info.min) * lo + placed[c]);
                        }
                        outTris.Add(id);
                    }
            }
            var result = new Mesh();
            if (outVerts.Count > 65000) result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            result.SetVertices(outVerts);
            result.SetNormals(outNormals);
            result.SetUVs(0, outUv);
            result.SetTriangles(outTris, 0);
            result.RecalculateBounds();
            return result;
        }

        // ---------------------------------------------------------------- new texture

        static void BakeTexture(Mesh low, Mesh high, MeshCollider collider, Vector3 at, string albedoPath, int size, string texPath, out float filled)
        {
            var albedo = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            albedo.LoadImage(File.ReadAllBytes(albedoPath));
            var highUv = high.uv;
            var highTris = high.triangles;

            var v = low.vertices;
            var uv = low.uv;
            var t = low.triangles;
            var pixels = new Color32[size * size];
            var written = new bool[size * size];
            int inside = 0;
            for (int f = 0; f < t.Length / 3; f++)
            {
                int ia = t[f * 3], ib = t[f * 3 + 1], ic = t[f * 3 + 2];
                Vector3 pa = v[ia], pb = v[ib], pc = v[ic];
                var n = Vector3.Cross(pb - pa, pc - pa).normalized;
                Vector2 a = uv[ia] * size, b = uv[ib] * size, c = uv[ic] * size;
                float den = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(den) < 1e-6f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)) - 1), x1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)) + 1);
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)) - 1), y1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var q = new Vector2(x + 0.5f, y + 0.5f);
                        float w0 = ((b.y - c.y) * (q.x - c.x) + (c.x - b.x) * (q.y - c.y)) / den;
                        float w1 = ((c.y - a.y) * (q.x - c.x) + (a.x - c.x) * (q.y - c.y)) / den;
                        float w2 = 1f - w0 - w1;
                        const float slack = -0.02f;
                        if (w0 < slack || w1 < slack || w2 < slack) continue;
                        int index = y * size + x;
                        if (written[index]) continue;
                        inside++;
                        var p = pa * w0 + pb * w1 + pc * w2;
                        if (!Sample(collider, at + p, n, highTris, highUv, albedo, out var color)) continue;
                        pixels[index] = color;
                        written[index] = true;
                    }
            }
            int hits = written.Count(w => w);
            filled = inside > 0 ? hits / (float)inside : 0f;
            Dilate(pixels, written, size);

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(albedo);
        }

        /// <summary>The pack model's colour under a point: straight along the normal, then from a few tilted views.</summary>
        static bool Sample(MeshCollider collider, Vector3 point, Vector3 n, int[] tris, Vector2[] uv, Texture2D albedo, out Color32 color)
        {
            color = default;
            var tangent = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var bitangent = Vector3.Cross(n, tangent);
            for (int i = 0; i < 5; i++)
            {
                var d = i == 0 ? n : (n + (i == 1 ? tangent : i == 2 ? -tangent : i == 3 ? bitangent : -bitangent) * 0.5f).normalized;
                var origin = point + d * ProbeOffset;
                if (!collider.Raycast(new Ray(origin, -d), out var hit, ProbeOffset * 3f)) continue;
                int f = hit.triangleIndex;
                var w = hit.barycentricCoordinate;
                var at = uv[tris[f * 3]] * w.x + uv[tris[f * 3 + 1]] * w.y + uv[tris[f * 3 + 2]] * w.z;
                Color c = albedo.GetPixelBilinear(at.x, at.y);
                c.a = 1f;
                color = c;
                return true;
            }
            return false;
        }

        /// <summary>Spreads the colours outwards so mipmaps and texture filtering never pull in the empty background.</summary>
        static void Dilate(Color32[] pixels, bool[] written, int size)
        {
            var current = written;
            for (int pass = 0; pass < 8; pass++)
            {
                var next = (bool[])current.Clone();
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int i = y * size + x;
                        if (current[i]) continue;
                        int r = 0, g = 0, b = 0, n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
                                int j = ny * size + nx;
                                if (!current[j]) continue;
                                r += pixels[j].r; g += pixels[j].g; b += pixels[j].b; n++;
                            }
                        if (n == 0) continue;
                        pixels[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                        next[i] = true;
                    }
                current = next;
            }
            // Whatever is left between charts: the average colour, so low mips stay in tone.
            long sr = 0, sg = 0, sb = 0, count = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (current[i]) { sr += pixels[i].r; sg += pixels[i].g; sb += pixels[i].b; count++; }
            if (count == 0) return;
            var average = new Color32((byte)(sr / count), (byte)(sg / count), (byte)(sb / count), 255);
            for (int i = 0; i < pixels.Length; i++)
                if (!current[i]) pixels[i] = average;
        }
    }
}
