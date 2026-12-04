using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;

namespace HoleGame.EditorTools
{
    public static partial class ThemeFixBuilder
    {
        // The toy train of the round's finale (2026-12-03): Sketchfab "Toy Train" by studio.permeated, CC BY 4.0 (the game's
        // credits must name the author). Source copy and notes: Assets/Art/map10_cong_vien_giai_tri/Source~/toy_train.
        const string TrainFbx = Source + "/Tau Hoa.fbx";
        const string TrainDir = Built + "/toy_train_10";

        /// <summary>The cars, front to back: prefab name, body node, wheel nodes. The rail and the couplers are left out.</summary>
        static readonly (string name, string body, string[] wheels)[] TrainCars =
        {
            ("toy_train_engine_10", "1st", new[] { "Wheel_3", "Wheel_4" }),
            ("toy_train_car1_10", "2nd", new[] { "Wheel_9" }),
            ("toy_train_car2_10", "3rd", new[] { "Wheel_13" }),
            ("toy_train_car3_10", "4th", new[] { "Wheel_18", "Wheel_19" }),
        };

        /// <summary>The FBX's Octane materials come in grey: their colour by material name (R, W, B, Y, g, O, P). Since
        /// 2026-12-03 the pastel colours of the model's Sketchfab page (the user asked): pink roofs and boiler front, white
        /// bodies, light blue bases, pale yellow stripes, purple bands and hubs; the gifts keep their bright colours.</summary>
        static readonly Dictionary<string, string> TrainColours = new Dictionary<string, string>
        {
            { "R", "F27FD6" }, { "W", "F8F6F4" }, { "B", "9CCBF0" }, { "Y", "F5EFA0" }, { "g", "43B649" }, { "O", "FF8A1F" },
            { "P", "A96BE6" }, { "Octane Mix Material1", "9A6FD8" }, { "OctMetal1", "C9A6F2" }, { "Octane Material1", "E4E0EA" },
        };
        const int BodyTris = 2400, WheelTris = 160;

        static Color TrainColour(Material m) =>
            m && TrainColours.TryGetValue(m.name, out var hex) && ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : new Color(.85f, .85f, .85f);

        /// <summary>The FBX's nodes with their mesh, triangles, size and material names, into Temp/train_info.txt.</summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Dump Train")]
        static void DumpTrain()
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(TrainFbx);
            var sb = new StringBuilder();
            if (!fbx) { File.WriteAllText("Temp/train_info.txt", "MISSING " + TrainFbx); return; }
            var all = fbx.GetComponentsInChildren<Renderer>(true);
            var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds);
            sb.AppendLine($"whole: centre {b.center} size {b.size}, renderers {all.Length}, triangles {all.Sum(Tris)}");
            void Walk(Transform t, int depth)
            {
                var r = t.GetComponent<Renderer>();
                string info = r ? $" tris {Tris(r)} centre {r.bounds.center} size {r.bounds.size} mats {string.Join("/", r.sharedMaterials.Select(m => m ? m.name : "-"))}" : "";
                sb.AppendLine(new string(' ', depth * 2) + t.name + info);
                foreach (Transform c in t) Walk(c, depth + 1);
            }
            Walk(fbx.transform, 0);
            File.WriteAllText("Temp/train_info.txt", sb.ToString());
        }

        /// <summary>
        /// One prefab per car in Built/toy_train_10: real FBX units (the engine is 2.9 long), pivot at the bottom centre,
        /// the front towards +Z, one palette material for the train. Bodies cut to ~2400 triangles, wheels to ~160.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Build Train")]
        public static void BuildTrain()
        {
            var importer = AssetImporter.GetAtPath(TrainFbx) as ModelImporter;
            if (!importer) { Debug.LogError("[Train] missing " + TrainFbx); return; }
            if (!importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(TrainFbx);
            var byName = fbx.GetComponentsInChildren<MeshRenderer>(true).GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First());
            Directory.CreateDirectory(TrainDir);
            AssetDatabase.Refresh();
            var colours = TrainCars.SelectMany(c => new[] { c.body }.Concat(c.wheels)).Where(byName.ContainsKey)
                .SelectMany(n => byName[n].sharedMaterials).Select(TrainColour).Distinct().ToList();
            var mat = TrainPalette(colours);
            var report = new StringBuilder();
            foreach (var car in TrainCars)
            {
                if (!byName.TryGetValue(car.body, out var body)) { report.AppendLine($"{car.name}: MISSING {car.body}"); continue; }
                var b = body.bounds;
                // The train runs along FBX +X (engine in front): +X becomes +Z, pivot at the body's bottom centre.
                var norm = Matrix4x4.Rotate(Quaternion.Euler(0f, -90f, 0f)) * Matrix4x4.Translate(-new Vector3(b.center.x, b.min.y, b.center.z));
                var pieces = new List<Mesh> { Cut(TrainCombine(body, norm, colours), BodyTris) };
                // The FBX wheels (49k triangles an axle, they do not simplify) become simple ones of the same size and place.
                foreach (var w in car.wheels.Where(byName.ContainsKey))
                    pieces.Add(Axle(byName[w].bounds, norm, colours));
                var mesh = Flat(Merge(pieces));
                foreach (var p in pieces) Object.DestroyImmediate(p);
                var root = new GameObject(car.name);
                Add(root.transform, car.name, Save(mesh, $"{TrainDir}/{car.name}_mesh.asset"), mat);
                PrefabUtility.SaveAsPrefabAsset(root, $"{TrainDir}/{car.name}.prefab");
                Object.DestroyImmediate(root);
                report.AppendLine($"{car.name}: {mesh.triangles.Length / 3} triangles, size {mesh.bounds.size}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            // A rebuilt mesh asset leaves the loaded prefab pointing at nothing until the prefab is imported again.
            foreach (var car in TrainCars) AssetDatabase.ImportAsset($"{TrainDir}/{car.name}.prefab", ImportAssetOptions.ForceUpdate);
            Directory.CreateDirectory("Temp/themefix");
            foreach (var car in TrainCars)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{TrainDir}/{car.name}.prefab");
                if (prefab) Shot(prefab, $"Temp/themefix/{car.name}.png", 135f);
            }
            File.WriteAllText("Temp/train_build.txt", report.ToString());
            Debug.Log("[Train] " + report);
        }

        /// <summary>Pictures of the built cars, Temp/themefix/toy_train_*.png, with their renderer bounds in Temp/train_shot.txt.</summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Shot Train")]
        static void ShotTrain()
        {
            Directory.CreateDirectory("Temp/themefix");
            var sb = new StringBuilder();
            foreach (var car in TrainCars)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{TrainDir}/{car.name}.prefab");
                if (!prefab) { sb.AppendLine(car.name + " missing"); continue; }
                var mf = prefab.GetComponentInChildren<MeshFilter>(true);
                var direct = AssetDatabase.LoadAssetAtPath<Mesh>($"{TrainDir}/{car.name}_mesh.asset");
                sb.AppendLine($"  children {prefab.transform.childCount}, filter {(mf ? "yes" : "no")}, raw ref {(mf ? (ReferenceEquals(mf.sharedMesh, null) ? "null" : "set") : "-")}, direct load {(direct ? direct.vertexCount.ToString() : "FAIL")}");
                sb.AppendLine($"{car.name}: mesh {(mf && mf.sharedMesh ? mf.sharedMesh.name + " " + mf.sharedMesh.vertexCount + " verts, bounds " + mf.sharedMesh.bounds : "NONE")}");
                Shot(prefab, $"Temp/themefix/{car.name}.png", 135f);
            }
            File.WriteAllText("Temp/train_shot.txt", sb.ToString());
        }

        static Mesh TrainCombine(MeshRenderer r, Matrix4x4 norm, List<Color> colours)
        {
            var src = r.GetComponent<MeshFilter>().sharedMesh;
            var m = norm * r.localToWorldMatrix;
            var nm = m.inverse.transpose;
            bool flip = m.determinant < 0f;
            var sv = src.vertices; var sn = src.normals; var mats = r.sharedMaterials;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            var weld = new Dictionary<(int, int, int, int), int>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                float u = (colours.IndexOf(TrainColour(mats[Mathf.Min(s, mats.Length - 1)])) + .5f) / colours.Count;
                var map = new Dictionary<int, int>();
                var idx = src.GetTriangles(s);
                for (int i = 0; i < idx.Length; i++)
                {
                    int k = idx[flip ? i - i % 3 + 2 - i % 3 : i];
                    if (!map.TryGetValue(k, out int at))
                    {
                        // Welded by position and colour (the FBX splits every hard edge, which leaves the simplifier stuck).
                        var p = m.MultiplyPoint3x4(sv[k]);
                        var key = (Mathf.RoundToInt(p.x * 2e4f), Mathf.RoundToInt(p.y * 2e4f), Mathf.RoundToInt(p.z * 2e4f), Mathf.RoundToInt(u * 1000f));
                        if (!weld.TryGetValue(key, out at)) { weld[key] = at = v.Count; v.Add(p); n.Add(nm.MultiplyVector(sn[k]).normalized); uv.Add(new Vector2(u, .5f)); }
                        map[k] = at;
                    }
                    tris.Add(at);
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            return mesh;
        }

        /// <summary>Fewer triangles, colour borders kept (they are UV seams of the palette).</summary>
        static Mesh Cut(Mesh src, int target)
        {
            // Keeps the colour borders first; when that stalls well above the target, more passes without them.
            var m = Cut(src, target, true);
            for (int pass = 0; pass < 4 && m.triangles.Length / 3 > target * 1.2f; pass++) m = Cut(m, target, false);
            return m;
        }

        static Mesh Cut(Mesh src, int target, bool keepSeams)
        {
            int tris = src.triangles.Length / 3;
            if (tris <= target || File.Exists("Temp/train_nocut.txt")) return src;
            var simplifier = new MeshSimplifier
            {
                SimplificationOptions = new SimplificationOptions
                {
                    PreserveBorderEdges = false, PreserveUVSeamEdges = keepSeams, PreserveUVFoldoverEdges = false, PreserveSurfaceCurvature = false,
                    EnableSmartLink = true, VertexLinkDistance = 1e-4, MaxIterationCount = 400, Agressiveness = 7.0, UVComponentCount = 2,
                },
            };
            simplifier.Initialize(src);
            simplifier.SimplifyMesh(Mathf.Clamp01(target / (float)tris));
            var result = simplifier.ToMesh();
            Debug.Log($"[Train] cut {tris} -> {result.triangles.Length / 3} (verts {src.vertexCount} -> {result.vertexCount})");
            Object.DestroyImmediate(src);
            return result;
        }

        /// <summary>Two wheels (white tyre, dark hub) on an axle along the FBX's Z, filling the axle's bounds.</summary>
        static Mesh Axle(Bounds b, Matrix4x4 norm, List<Color> colours)
        {
            const int seg = 14;
            int wi = colours.FindIndex(c => ColorUtility.ToHtmlStringRGB(c) == TrainColours["W"]);
            int hi = colours.FindIndex(c => ColorUtility.ToHtmlStringRGB(c) == TrainColours["Octane Mix Material1"]);
            float uW = ((wi < 0 ? 0 : wi) + .5f) / colours.Count, uH = ((hi < 0 ? 0 : hi) + .5f) / colours.Count;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float r = b.extents.y, thick = Mathf.Min(.14f, b.size.z * .12f);
            void Disc(float z, float zIn)
            {
                // Tyre rim (sides and tread) and a dark hub on the outer face.
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                    Vector3 P(float a, float rr, float zz) => new Vector3(b.center.x + Mathf.Cos(a) * rr, b.center.y + Mathf.Sin(a) * rr, zz);
                    void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
                    {
                        int k = v.Count; v.AddRange(new[] { p0, p1, p2, p3 }); for (int j = 0; j < 4; j++) uv.Add(new Vector2(u, .5f));
                        t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k, k + 2, k + 1, k, k + 3, k + 2 });   // both sides
                    }
                    Quad(P(a0, r, z), P(a1, r, z), P(a1, r, zIn), P(a0, r, zIn), uW);                       // tread
                    Quad(P(a0, r * .55f, z), P(a1, r * .55f, z), P(a1, r, z), P(a0, r, z), uW);             // tyre face
                    Quad(P(a0, 0f, z), P(a1, 0f, z), P(a1, r * .55f, z), P(a0, r * .55f, z), uH);           // hub
                    Quad(P(a0, 0f, zIn), P(a1, 0f, zIn), P(a1, r, zIn), P(a0, r, zIn), uW);                 // inner face
                }
            }
            Disc(b.max.z, b.max.z - thick);
            Disc(b.min.z, b.min.z + thick);
            for (int i = 0; i < v.Count; i++) v[i] = norm.MultiplyPoint3x4(v[i]);
            var mesh = new Mesh();
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>Every triangle its own corners and face normal: crisp faces like a toy, whatever the welding did.</summary>
        static Mesh Flat(Mesh src)
        {
            var sv = src.vertices; var su = src.uv; var t = src.triangles;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            int bad = 0;
            bool Ok(Vector3 p) => !(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) || float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z));
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = sv[t[i]]; var b = sv[t[i + 1]]; var c = sv[t[i + 2]];
                var cr = Vector3.Cross(b - a, c - a);
                if (!Ok(a) || !Ok(b) || !Ok(c) || cr.sqrMagnitude < 1e-14f) { bad++; continue; }      // broken or empty triangles out
                var fn = cr.normalized;
                for (int j = 0; j < 3; j++) { v.Add(sv[t[i + j]]); n.Add(fn); uv.Add(su[t[i + j]]); }
            }
            if (bad > 0) Debug.Log($"[Train] dropped {bad} broken or empty triangles");
            var mesh = new Mesh { indexFormat = v.Count < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(Enumerable.Range(0, v.Count).ToArray(), 0);
            mesh.RecalculateBounds();
            Object.DestroyImmediate(src);
            return mesh;
        }

        static Mesh Merge(List<Mesh> pieces)
        {
            // 32-bit indices while merging (16-bit wraps past 65535 vertices and scrambles the triangles), 16-bit after if it fits.
            int verts = pieces.Sum(p => p.vertexCount);
            var mesh = new Mesh { indexFormat = verts < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(pieces.Select(p => new CombineInstance { mesh = p, transform = Matrix4x4.identity }).ToArray(), true, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material TrainPalette(List<Color> colours)
        {
            const int cell = 16;
            var t = new Texture2D(colours.Count * cell, cell, TextureFormat.RGBA32, false);
            for (int x = 0; x < t.width; x++)
                for (int y = 0; y < cell; y++) { var c = colours[x / cell]; c.a = 1f; t.SetPixel(x, y, c); }
            t.Apply();
            var texPath = $"{TrainDir}/toy_train_10_albedo.png";
            File.WriteAllBytes(texPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.npotScale = TextureImporterNPOTScale.None; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
            var matPath = $"{TrainDir}/toy_train_10.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Hole/Master Shader")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.EnableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static int Tris(Renderer r)
        {
            var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
            return m ? (int)Enumerable.Range(0, m.subMeshCount).Sum(k => (long)m.GetIndexCount(k)) / 3 : 0;
        }
    }
}
