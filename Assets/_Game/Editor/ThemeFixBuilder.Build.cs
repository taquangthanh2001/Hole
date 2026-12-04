using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    public static partial class ThemeFixBuilder
    {
        /// <summary>
        /// Rebuilds map 10's item prefabs from the FBX files. Run the level import after it (the scenes hold
        /// unpacked copies of the models) and Build Model LODs.
        /// </summary>
        static string s_only;

        /// <summary>Only the ferris wheel (made to turn, 2026-12-04); then Import Map 10 again and Build Model LODs.</summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Build Ferris Wheel")]
        static void BuildFerris() { s_only = "ferris_wheel_10"; try { Build(); } finally { s_only = null; } }

        [MenuItem("Tools/Hole Dev/Theme Fix/Build Map 10")]
        public static void Build()
        {
            var report = new StringBuilder();
            foreach (var kv in Items)
            {
                if (s_only != null && kv.Value != s_only) continue;
                var path = $"{Source}/{kv.Key}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (!importer) { report.AppendLine($"{kv.Value}: MISSING {path}"); continue; }
                if (!importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var rs = fbx.GetComponentsInChildren<MeshRenderer>(true).ToList();
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                // Pivot at the bottom centre, the long side along X, the largest side 1 m (as GlbModelBuilder).
                var turn = b.size.z > b.size.x ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                float largest = Mathf.Max(b.size.x, b.size.z);
                var norm = Matrix4x4.TRS(Vector3.zero, turn, Vector3.one / largest) * Matrix4x4.Translate(-new Vector3(b.center.x, b.min.y, b.center.z));
                var dir = $"{Built}/{kv.Value}";
                var colors = rs.SelectMany(r => r.sharedMaterials).Select(ColorOf).Distinct().ToList();
                var mat = PaletteMaterial(colors, dir, kv.Value);
                var root = new GameObject(kv.Value);
                if (kv.Value == "ferris_wheel_10")
                {
                    // The stand and the wheel are one part; the eight cabins drop off when the wheel falls (ModelPart).
                    var cabins = rs.Where(r => r.name != "pCube3" && r.name != "polySurface75").ToList();
                    var parts = Child(root.transform, "Neon_parts_floor");
                    var frame = Child(parts, "Frame");
                    frame.gameObject.AddComponent<ModelPart>();
                    // The stand (pCube3) stays, the wheel (polySurface75) turns about its hub (2026-12-04): its own
                    // child with the pivot on the hub, FerrisSpin turning it and carrying the cabins round.
                    var standR = rs.Where(r => r.name == "pCube3").ToList();
                    var wheelR = rs.Where(r => r.name == "polySurface75").ToList();
                    Add(frame, "frame", Save(Combine(standR, norm, colors), $"{dir}/{kv.Value}_mesh.asset"), mat);
                    var hub = norm.MultiplyPoint3x4(wheelR[0].bounds.center);
                    var wheel = Child(frame, "Wheel");
                    wheel.localPosition = hub;
                    Add(wheel, "wheel", Save(Combine(wheelR, Matrix4x4.Translate(-hub) * norm, colors), $"{dir}/ferris_wheel_ring_mesh.asset"), mat);
                    var spin = frame.gameObject.AddComponent<FerrisSpin>();
                    spin.Wheel = wheel;
                    // The ring is flat in the FBX's XY plane: its axis is the FBX's Z.
                    spin.Axis = norm.MultiplyVector(Vector3.forward).normalized;
                    // The cabins are copies of each other: one mesh drawn eight times.
                    Mesh cabinMesh = null;
                    for (int k = 0; k < cabins.Count; k++)
                    {
                        if (k > 0) AssetDatabase.DeleteAsset($"{dir}/ferris_cabin{k}_mesh.asset");
                        var cb = cabins[k].bounds;
                        var c = norm.MultiplyPoint3x4(new Vector3(cb.center.x, cb.min.y, cb.center.z));
                        var t = Child(parts, "Cabin" + k);
                        t.localPosition = c;
                        var p = t.gameObject.AddComponent<ModelPart>();
                        p.Level = 0;    // the wheel's own level: the same model is item level 5 and 13 (sheet page 5, 2026-12-02)
                        p.DropsWithMain = true;
                        if (!cabinMesh) cabinMesh = Save(Combine(new List<MeshRenderer> { cabins[k] }, Matrix4x4.Translate(-c) * norm, colors), $"{dir}/ferris_cabin0_mesh.asset");
                        Add(t, "cabin", cabinMesh, mat);
                    }
                    report.AppendLine($"  ferris wheel: {cabins.Count} cabins");
                }
                else if (kv.Value == "carousel_10")
                {
                    // Sheet page 5: the carousel drops its horses one by one (each +1), like the wheel its cabins; the big
                    // carousel (carousel_whole_10, item level 10) falls in one piece.
                    var whole = Save(Combine(rs, norm, colors), $"{dir}/{kv.Value}_mesh.asset");
                    var (frameMesh, horses) = SplitHorses(whole);
                    var parts = Child(root.transform, "Neon_parts_floor");
                    var frame = Child(parts, "Frame");
                    frame.gameObject.AddComponent<ModelPart>();
                    Add(frame, "frame", Save(frameMesh, $"{dir}/carousel_frame_mesh.asset"), mat);
                    for (int k = 0; k < horses.Count; k++)
                    {
                        var t = Child(parts, "Horse" + k);
                        t.localPosition = horses[k].pivot;
                        var p = t.gameObject.AddComponent<ModelPart>();
                        p.DropsWithMain = true;
                        Add(t, "horse", Save(horses[k].mesh, $"{dir}/carousel_horse{k}_mesh.asset"), mat);
                    }
                    report.AppendLine($"  carousel: {horses.Count} horses");
                    var wholeDir = $"{Built}/carousel_whole_10";
                    Directory.CreateDirectory(wholeDir);
                    AssetDatabase.Refresh();
                    var wholeRoot = new GameObject("carousel_whole_10");
                    Add(wholeRoot.transform, "carousel_whole_10", whole, mat);
                    PrefabUtility.SaveAsPrefabAsset(wholeRoot, $"{wholeDir}/carousel_whole_10.prefab");
                    Object.DestroyImmediate(wholeRoot);
                }
                else Add(root.transform, kv.Value, Save(Combine(rs, norm, colors), $"{dir}/{kv.Value}_mesh.asset"), mat);
                PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/{kv.Value}.prefab");
                Object.DestroyImmediate(root);
                var sz = turn * b.size / largest;
                report.AppendLine($"{kv.Value} <- {kv.Key}: {colors.Count} colours, {Mathf.Abs(sz.x):F2} x {Mathf.Abs(sz.y):F2} x {Mathf.Abs(sz.z):F2}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            File.WriteAllText("Temp/themefix_build.txt", report.ToString());
            Debug.Log("[ThemeFix] " + report);
        }

        /// <summary>
        /// The diamond base map (real metres, walking surface at y 0, no underside: a hole would show it) as the ground
        /// model base_map_10 of L_Map10f.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Build Base Map")]
        static void BuildBase()
        {
            var path = "Assets/ThemeFix/Base Map.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
            var r = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshRenderer>();
            var colors = r.sharedMaterials.Select(ColorOf).Distinct().ToList();
            var src = r.GetComponent<MeshFilter>().sharedMesh;
            // Submesh 0 is the walking surface.
            float top = src.GetTriangles(0).Max(k => r.transform.TransformPoint(src.vertices[k]).y);
            var mesh = Combine(new List<MeshRenderer> { r }, Matrix4x4.Translate(Vector3.down * top), colors);
            var n = mesh.normals;
            var t = mesh.triangles;
            mesh.SetTriangles(Enumerable.Range(0, t.Length / 3).Where(k => n[t[k * 3]].y > -.9f).SelectMany(k => new[] { t[k * 3], t[k * 3 + 1], t[k * 3 + 2] }).ToArray(), 0);
            var dir = $"{Built}/base_map_10";
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            var root = new GameObject("base_map_10");
            Add(root.transform, "base_map_10", Save(mesh, $"{dir}/base_map_10_mesh.asset"), PaletteMaterial(colors, dir, "base_map_10"));
            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/base_map_10.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ThemeFix] base map built, {colors.Count} colours, surface was at {top:F3}");
        }

        /// <summary>L_Map10f becomes level 1, a copy of the Map 10 level (time, bots, goals), which follows it as level 2.</summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Base Map As Level 1")]
        static void BaseFirst()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>("Assets/_Game/Data/Levels.asset");
            db.Levels.RemoveAll(l => l.SceneName == "L_Map10f_A");
            var copy = JsonUtility.FromJson<LevelDef>(JsonUtility.ToJson(db.Levels.First(l => l.SceneName == "L_Map10_A")));
            copy.SceneName = "L_Map10f_A";
            copy.DisplayName = "Amusement Park New";
            db.Levels.Insert(0, copy);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
        }

        /// <summary>The six islands of map 10 become levels 1-6; the rest keep their order after them.</summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Move Map 10 Levels First")]
        static void MoveFirst()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>("Assets/_Game/Data/Levels.asset");
            db.Levels = db.Levels.OrderBy(l => l.SceneName.StartsWith("L_Map10") ? 0 : 1).ToList();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
        }

        /// <summary>The FBX's dark reds, yellows and black, brighter: the game's shader adds shade on top of them.</summary>
        static readonly Dictionary<string, string> Brighter = new Dictionary<string, string>
        {
            { "980F00", "DC2418" }, { "9D2140", "D8345F" }, { "FF1D00", "FF3A22" },
            { "CE9C16", "FFD04A" }, { "FFB200", "FFC62A" }, { "050404", "38344A" },
        };

        static Color InGame(Color c) =>
            Brighter.TryGetValue(ColorUtility.ToHtmlStringRGB(c), out var hex) && ColorUtility.TryParseHtmlString("#" + hex, out var b) ? b : c;

        static Color ColorOf(Material m) => !m ? Color.white : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void Add(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = Child(parent, name).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>One mesh, one material: every colour is a cell of the palette texture.</summary>
        static Mesh Combine(List<MeshRenderer> rs, Matrix4x4 norm, List<Color> colors)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            foreach (var r in rs)
            {
                var src = r.GetComponent<MeshFilter>().sharedMesh;
                var m = norm * r.localToWorldMatrix;
                var nm = m.inverse.transpose;
                bool flip = m.determinant < 0f;
                var sv = src.vertices; var sn = src.normals;
                var mats = r.sharedMaterials;
                for (int s = 0; s < src.subMeshCount; s++)
                {
                    float u = (colors.IndexOf(ColorOf(mats[Mathf.Min(s, mats.Length - 1)])) + .5f) / colors.Count;
                    var map = new Dictionary<int, int>();
                    var idx = src.GetTriangles(s);
                    for (int i = 0; i < idx.Length; i++)
                    {
                        int k = idx[flip ? i - i % 3 + 2 - i % 3 : i];
                        if (!map.TryGetValue(k, out int at))
                        {
                            map[k] = at = v.Count;
                            v.Add(m.MultiplyPoint3x4(sv[k]));
                            n.Add(nm.MultiplyVector(sn[k]).normalized);
                            uv.Add(new Vector2(u, .5f));
                        }
                        tris.Add(at);
                    }
                }
            }
            var mesh = new Mesh { indexFormat = v.Count < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// The carousel FBX is one mesh: its pieces (connected triangles) are sorted into the frame and one part per horse
        /// (horse, saddle, reins and its pole), each horse round the pole nearest it. Model space as Combine leaves it:
        /// largest side 1, bottom centre at 0. A horse mesh is moved to its own bottom centre (its pivot).
        /// </summary>
        static (Mesh frame, List<(Mesh mesh, Vector3 pivot)> horses) SplitHorses(Mesh whole)
        {
            var v = whole.vertices; var n = whole.normals; var uv = whole.uv; var tris = whole.triangles;
            // Pieces: triangles joined by shared corners (corners at the same place count as shared).
            var parent = Enumerable.Range(0, v.Length).ToArray();
            int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
            void Join(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var at = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] * 20000f);
                if (at.TryGetValue(key, out int j)) Join(i, j); else at[key] = i;
            }
            for (int t = 0; t < tris.Length; t += 3) { Join(tris[t], tris[t + 1]); Join(tris[t], tris[t + 2]); }
            var pieces = new Dictionary<int, (List<int> tris, Bounds b)>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                int r = Find(tris[t]);
                if (!pieces.TryGetValue(r, out var p)) p = (new List<int>(), new Bounds(v[tris[t]], Vector3.zero));
                for (int k = 0; k < 3; k++) { p.tris.Add(tris[t + k]); p.b.Encapsulate(v[tris[t + k]]); }
                pieces[r] = p;
            }
            float Ring(Bounds b) => new Vector2(b.center.x, b.center.z).magnitude;
            float Across(Bounds b) => Mathf.Max(b.size.x, b.size.z);
            Vector2 Flat(Bounds b) => new Vector2(b.center.x, b.center.z);
            // The poles: thin, tall, out on the ring. Horse pieces: smaller than half the carousel, off its middle.
            var poles = pieces.Values.Where(p => p.b.size.y > .35f && Across(p.b) < .1f && Ring(p.b) > .25f).ToList();
            var groups = poles.Select(_ => new List<int>()).ToList();
            var frameTris = new List<int>();
            // Between the floor and the canopy: the bulbs round the deck's rim and the canopy's rim stay on the frame.
            float low = poles.Count > 0 ? poles.Min(p => p.b.min.y) + .02f : 0f, high = poles.Count > 0 ? poles.Max(p => p.b.max.y) - .02f : 0f;
            foreach (var p in pieces.Values)
            {
                if (poles.Count == 0 || Ring(p.b) < .25f || Across(p.b) > .5f || p.b.center.y < low || p.b.center.y > high) { frameTris.AddRange(p.tris); continue; }
                int best = 0;
                for (int k = 1; k < poles.Count; k++)
                    if (Vector2.Distance(Flat(p.b), Flat(poles[k].b)) < Vector2.Distance(Flat(p.b), Flat(poles[best].b))) best = k;
                groups[best].AddRange(p.tris);
            }
            Mesh Part(List<int> idx, Vector3 shift)
            {
                var map = new Dictionary<int, int>();
                var pv = new List<Vector3>(); var pn = new List<Vector3>(); var pu = new List<Vector2>(); var pt = new List<int>(idx.Count);
                foreach (int k in idx)
                {
                    if (!map.TryGetValue(k, out int m)) { map[k] = m = pv.Count; pv.Add(v[k] - shift); pn.Add(n[k]); pu.Add(uv[k]); }
                    pt.Add(m);
                }
                var mesh = new Mesh { indexFormat = pv.Count < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(pv); mesh.SetNormals(pn); mesh.SetUVs(0, pu); mesh.SetTriangles(pt, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
            var horses = new List<(Mesh, Vector3)>();
            foreach (var g in groups)
            {
                if (g.Count == 0) continue;
                var b = new Bounds(v[g[0]], Vector3.zero);
                foreach (int k in g) b.Encapsulate(v[k]);
                var pivot = new Vector3(b.center.x, b.min.y, b.center.z);
                horses.Add((Part(g, pivot), pivot));
            }
            return (Part(frameTris, Vector3.zero), horses);
        }

        static Mesh Save(Mesh mesh, string path)
        {
            mesh.name = Path.GetFileNameWithoutExtension(path);
            // A fresh asset: copying into the old, compressed one leaves its packed data behind (broken triangles).
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Material PaletteMaterial(List<Color> colors, string dir, string name)
        {
            const int cell = 16;
            var t = new Texture2D(colors.Count * cell, cell, TextureFormat.RGBA32, false);
            for (int x = 0; x < t.width; x++)
                for (int y = 0; y < cell; y++) { var c = InGame(colors[x / cell]); c.a = 1f; t.SetPixel(x, y, c); }
            t.Apply();
            var texPath = $"{dir}/{name}_albedo.png";
            File.WriteAllBytes(texPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.ClearPlatformTextureSettings("Android");
            ti.SaveAndReimport();
            var matPath = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Hole/Master Shader")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.EnableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
