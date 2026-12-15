using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Builds the game prefabs (Assets/Art/&lt;map&gt;/Built/&lt;id&gt;/&lt;id&gt;.prefab, same path and structure as before) from the
    /// remade FBX: pivot at the bottom centre, largest side 1 m, the front turned like the old model's.
    /// Textured models (NN_id_Tex.png/jpg) keep their UVs; plain-colour ones get a palette texture (as ThemeFixBuilder).
    /// Stacked buildings (Neon_warehouse_floor) stay stacked: the FBX is cut into a floor and a roof.
    /// After it: Import the levels of the maps again (the scenes hold unpacked copies) and Build Model LODs.
    /// </summary>
    public static partial class RaccoonSwap
    {
        /// <summary>Degrees about Y that turn the FBX's front onto the old model's front (checked on Temp/raccoon shots).</summary>
        static readonly Dictionary<string, float> Turn = new Dictionary<string, float>
        {
            { "lifeguard_tower_02", 90f }, { "beach_cafe_02", 90f },
            { "elephant_05", 90f }, { "animal_feed_cart_05", 90f }, { "animal_shelter2_05", 90f },
        };

        /// <summary>Stacked buildings: floors, and the height (share of the FBX) above which pieces are roof.</summary>
        static readonly Dictionary<string, (int floors, float roofFrom, float plateBelow)> Stacks = new Dictionary<string, (int, float, float)>
        {
            { "beach_cafe_02", (3, 0.77f, 0.07f) },
            // Roof is its own part in the FBX ("Mai"), so the cut height is not used.
            { "animal_shelter2_05", (2, 0f, -1f) },
            // Map 8 cabins: roof "Mai", floor plate "San", walls "Than" (cabin5's FBX has Than..Than4; floors stay
            // separate so the hole still eats them one by one).
            { "winter_cabin1_08", (1, 0f, -1f) },
            { "winter_cabin5_08", (5, 0f, -1f) },
        };

        [MenuItem("Tools/Hole Dev/Raccoon/Build Prefabs")]
        public static void BuildAll() => Build(null);

        [MenuItem("Tools/Hole Dev/Raccoon/Build Prefabs Map 5")]
        static void BuildMap5() => Build("map05_vuon_thu");

        [MenuItem("Tools/Hole Dev/Raccoon/Build Prefabs Map 8")]
        static void BuildMap8() => Build("map08_thi_tran_mua_dong");

        [MenuItem("Tools/Hole Dev/Raccoon/Build Prefabs Map 9")]
        static void BuildMap9() => Build("map09_lau_dai_co_tich");

        /// <summary>The fence pieces of every map (wall_straight_NN), 2026-12-11.</summary>
        [MenuItem("Tools/Hole Dev/Raccoon/Build Walls")]
        static void BuildWalls() { File.Delete("Temp/wall_posts.txt"); Build(null, id => id.StartsWith("wall_straight")); }

        /// <summary>Builds the remade models of one map folder (map02_beach_resort...), or all of them when map is null.</summary>
        public static string Build(string map, System.Func<string, bool> only = null)
        {
            var report = new StringBuilder();
            foreach (var (fbx, id) in Models())
            {
                var old = OldPrefabPath(id);
                if (old == null) { report.AppendLine($"{id}: no game prefab, skipped"); continue; }
                if (map != null && !old.Contains("/" + map + "/")) continue;
                if (only != null && !only(id)) continue;
                var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
                if (importer && !importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var rs = src.GetComponentsInChildren<MeshRenderer>(true).ToList();
                var tex = TextureOf(fbx);
                var colors = tex ? null : rs.SelectMany(r => r.sharedMaterials).Select(ColorOf).Distinct().ToList();
                var turn = Quaternion.Euler(0f, Turn.TryGetValue(id, out var a) ? a : 0f, 0f);

                // Size after the turn, in the FBX root's space.
                var rot = Matrix4x4.Rotate(turn);
                var b = new Bounds(); bool any = false;
                foreach (var r in rs)
                {
                    var m = rot * r.transform.localToWorldMatrix;
                    foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices)
                    {
                        var p = m.MultiplyPoint3x4(v);
                        if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                    }
                }
                float largest = Mathf.Max(b.size.x, b.size.z);
                // Wall pieces (2026-12-11, posts at both ends): one unit is from end post centre to end post centre,
                // so the next piece's end post lands on this one's instead of standing beside it.
                if (id.StartsWith("wall_straight")) largest = b.size.x - EndPostWidth(rs, rot, b);
                var norm = Matrix4x4.Scale(Vector3.one / largest) * Matrix4x4.Translate(-new Vector3(b.center.x, b.min.y, b.center.z)) * rot;

                var dir = Path.GetDirectoryName(old).Replace('\\', '/');
                var whole = Combine(rs, norm, colors);
                var mat = MaterialFor(dir, id, tex, colors);
                string shape;
                var root = new GameObject(id);
                if (Stacks.TryGetValue(id, out var st))
                {
                    float height = b.size.y / largest;
                    var roofParts = rs.Where(r => r.name == "Mai").ToList();
                    // Parts named Than, Than1, Than2...: one floor's walls each. The ground floor is everything but the
                    // roof and the upper walls; every upper floor is a copy of the lowest walls ("Than").
                    var walls = rs.FirstOrDefault(r => r.name == "Than");
                    var upperWalls = rs.Where(r => System.Text.RegularExpressions.Regex.IsMatch(r.name, "^Than\\d+$")).ToList();
                    var (floor, roof) = roofParts.Count > 0
                        ? (Combine(rs.Except(roofParts).Except(upperWalls).ToList(), norm, colors), Combine(roofParts, norm, colors))
                        : SplitAbove(whole, height * st.roofFrom);
                    var upper = walls ? Combine(new List<MeshRenderer> { walls }, norm, colors) : Drop(floor, y => y <= height * st.plateBelow);
                    if (upperWalls.Count > 0)
                    {
                        // The roof sits on the highest walls in the FBX; bring it down onto the lowest, as the stack
                        // below lifts it with the top floor.
                        float drop = Combine(upperWalls, norm, colors).bounds.max.y - upper.bounds.max.y;
                        roof.SetVertices(roof.vertices.Select(p => p - Vector3.up * drop).ToList());
                        roof.RecalculateBounds();
                    }
                    floor = Save(floor, $"{dir}/{id}_floor_mesh.asset");
                    upper = Save(upper, $"{dir}/{id}_upper_mesh.asset");
                    roof = Save(roof, $"{dir}/{id}_roof_mesh.asset");
                    float top = floor.bounds.max.y, upMin = upper.bounds.min.y;
                    var stack = Child(root.transform, "Neon_warehouse_floor");
                    float y0 = 0f;
                    for (int f = 0; f < st.floors; f++)
                    {
                        var t = Child(stack, "Floor" + f);
                        y0 = f == 0 ? 0f : top + (f - 1) * (top - upMin) - upMin;
                        Add(t, "body", f == 0 ? floor : upper, mat, y0);
                        if (f == st.floors - 1) Add(t, "roof", roof, mat, y0);
                    }
                    int tris = Tris(floor) + (st.floors - 1) * Tris(upper) + Tris(roof);
                    shape = $"{st.floors} floors + roof, {tris} tris, height {y0 + roof.bounds.max.y:F2}";
                    AssetDatabase.DeleteAsset($"{dir}/{id}_mesh.asset");
                }
                else
                {
                    whole = Save(whole, $"{dir}/{id}_mesh.asset");
                    Add(root.transform, id, whole, mat, 0f);
                    shape = $"{Tris(whole)} tris, size {whole.bounds.size.x:F2} x {whole.bounds.size.y:F2} x {whole.bounds.size.z:F2}";
                }
                foreach (var lod in new[] { "_mesh_lod1", "_mesh_lod2" }) AssetDatabase.DeleteAsset($"{dir}/{id}{lod}.asset");
                // The old generated 2048 texture is no longer used.
                if (AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{id}_albedo.png") && tex) AssetDatabase.DeleteAsset($"{dir}/{id}_albedo.png");
                PrefabUtility.SaveAsPrefabAsset(root, old);
                Object.DestroyImmediate(root);
                report.AppendLine($"{id} <- {Path.GetFileName(fbx)}: {shape}, {(tex ? $"texture {tex.name} {tex.width}px" : $"{colors.Count} colours")}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            // The editor keeps the prefab it had loaded (pointing at the deleted mesh, MISSING MESH) until it is imported again.
            Reimport(map);
            File.WriteAllText("Temp/raccoon_build.txt", report.ToString());
            Debug.Log("[Raccoon] " + report);
            return report.ToString();
        }

        [MenuItem("Tools/Hole Dev/Raccoon/Reimport Prefabs")]
        static void ReimportAll() => Reimport(null);

        /// <summary>Meshes re-created at a path the old mesh had load as nothing until imported again, then the prefabs.</summary>
        static void Reimport(string map)
        {
            const ImportAssetOptions Force = ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport;
            foreach (var (_, id) in Models())
            {
                var old = OldPrefabPath(id);
                if (old == null || (map != null && !old.Contains("/" + map + "/"))) continue;
                foreach (var mesh in Directory.GetFiles(Path.GetDirectoryName(old), "*_mesh*.asset")) AssetDatabase.ImportAsset(mesh.Replace('\\', '/'), Force);
                AssetDatabase.ImportAsset(old, Force);
            }
        }

        /// <summary>The remade models looked darker than the rest in game (2026-12-11): their colour is lifted by this.</summary>
        const float Brightness = 1.2f;

        /// <summary>How wide the post at the -x end is: the stretch from the end where the piece is (nearly) full height.</summary>
        static float EndPostWidth(List<MeshRenderer> rs, Matrix4x4 rot, Bounds b)
        {
            const int Bins = 200;
            var top = new float[Bins];
            for (int i = 0; i < Bins; i++) top[i] = b.min.y;
            foreach (var r in rs)
            {
                var m = rot * r.transform.localToWorldMatrix;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var v = mesh.vertices; var t = mesh.triangles;
                // Triangles, not vertices: a long panel edge has no vertices in the middle.
                for (int k = 0; k < t.Length; k += 3)
                {
                    var p0 = m.MultiplyPoint3x4(v[t[k]]); var p1 = m.MultiplyPoint3x4(v[t[k + 1]]); var p2 = m.MultiplyPoint3x4(v[t[k + 2]]);
                    float lo = Mathf.Min(p0.x, p1.x, p2.x), hi = Mathf.Max(p0.x, p1.x, p2.x), y = Mathf.Max(p0.y, p1.y, p2.y);
                    int a = Mathf.Clamp((int)((lo - b.min.x) / b.size.x * Bins), 0, Bins - 1), c = Mathf.Clamp((int)((hi - b.min.x) / b.size.x * Bins), 0, Bins - 1);
                    for (int i = a; i <= c; i++) top[i] = Mathf.Max(top[i], y);
                }
            }
            // The post: from the end until the outline drops well below the post's top (to the rails/panel).
            float postTop = top.Take(Bins / 8).Max();
            float high = b.min.y + (postTop - b.min.y) * .85f;
            // Bins at the very end can sit low (a rounded base); count from the first high one.
            int s = 0; while (s < Bins / 8 && top[s] <= high) s++;
            int n = s; while (n < Bins / 3 && top[n] > high) n++;
            // Twice the post centre from the end: a cap narrower than the post still finds its middle.
            float w = (s + n) * b.size.x / Bins;
            File.AppendAllText("Temp/wall_posts.txt", $"post {w / b.size.x:P1} | " +
                string.Join(" ", Enumerable.Range(0, Bins / 2).Where(i => i % 2 == 0).Select(i => ((top[i] - b.min.y) / (postTop - b.min.y) * 100f).ToString("0"))) + "\n");
            return w;
        }

        static int Tris(Mesh m) => (int)Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s)) / 3;

        static Color ColorOf(Material m) => !m ? Color.white : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void Add(Transform parent, string name, Mesh mesh, Material mat, float y)
        {
            var t = Child(parent, name);
            t.localPosition = new Vector3(0f, y, 0f);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>One mesh, one material. Textured: the FBX's UVs. Plain colours: each colour a cell of the palette.</summary>
        static Mesh Combine(List<MeshRenderer> rs, Matrix4x4 norm, List<Color> colors)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            foreach (var r in rs)
            {
                var src = r.GetComponent<MeshFilter>().sharedMesh;
                var m = norm * r.transform.localToWorldMatrix;
                var nm = m.inverse.transpose;
                bool flip = m.determinant < 0f;
                var sv = src.vertices; var sn = src.normals; var su = src.uv;
                var mats = r.sharedMaterials;
                for (int s = 0; s < src.subMeshCount; s++)
                {
                    float cell = colors != null ? (colors.IndexOf(ColorOf(mats[Mathf.Min(s, mats.Length - 1)])) + .5f) / colors.Count : 0f;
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
                            uv.Add(colors != null ? new Vector2(cell, .5f) : su.Length > k ? su[k] : Vector2.zero);
                        }
                        tris.Add(at);
                    }
                }
            }
            return MakeMesh(v, n, uv, tris);
        }

        static Mesh MakeMesh(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris)
        {
            var mesh = new Mesh { indexFormat = v.Count < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Pieces lying wholly above the height become the roof, the rest the floor.</summary>
        static (Mesh below, Mesh above) SplitAbove(Mesh whole, float y)
        {
            var v = whole.vertices; var t = whole.triangles;
            var lo = new List<int>(); var hi = new List<int>();
            foreach (var g in Pieces(v, t, 1e-4f))
            {
                float min = g.Min(i => Mathf.Min(v[t[i]].y, v[t[i + 1]].y, v[t[i + 2]].y));
                (min >= y ? hi : lo).AddRange(g);
            }
            return (Part(whole, lo), Part(whole, hi));
        }

        /// <summary>The mesh without the pieces whose top passes the test (the ground plate of upper floors).</summary>
        static Mesh Drop(Mesh whole, System.Func<float, bool> dropTop)
        {
            var v = whole.vertices; var t = whole.triangles;
            var keep = new List<int>();
            foreach (var g in Pieces(v, t, 1e-4f))
                if (!dropTop(g.Max(i => Mathf.Max(v[t[i]].y, v[t[i + 1]].y, v[t[i + 2]].y)))) keep.AddRange(g);
            return Part(whole, keep);
        }

        static Mesh Part(Mesh whole, List<int> triStarts)
        {
            var v = whole.vertices; var n = whole.normals; var u = whole.uv; var t = whole.triangles;
            var map = new Dictionary<int, int>();
            var pv = new List<Vector3>(); var pn = new List<Vector3>(); var pu = new List<Vector2>(); var pt = new List<int>();
            foreach (int s in triStarts)
                for (int k = 0; k < 3; k++)
                {
                    int i = t[s + k];
                    if (!map.TryGetValue(i, out int at)) { map[i] = at = pv.Count; pv.Add(v[i]); pn.Add(n[i]); pu.Add(u[i]); }
                    pt.Add(at);
                }
            return MakeMesh(pv, pn, pu, pt);
        }

        static Mesh Save(Mesh mesh, string path)
        {
            mesh.name = Path.GetFileNameWithoutExtension(path);
            // A fresh asset: copying into an old, compressed one leaves its packed data behind (broken triangles).
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Palette tweaks per model. 2026-12-15 (user: "khách sạn nghỉ dưỡng vàng quá"): the resort hotel's
        /// strong yellows are softened to sand / cream, the blue glass and red roofs stay.</summary>
        static Color Recolour(string id, Color c)
        {
            if (id != "resort_hotel_02") return c;
            Color.RGBToHSV(c, out var h, out var s, out var v);
            if (h < 0.09f || h > 0.18f || s < 0.4f) return c;
            return Color.HSVToRGB(h, s * 0.45f, Mathf.Min(v, 0.82f));
        }

        static Material MaterialFor(string dir, string id, Texture2D tex, List<Color> colors)
        {
            if (!tex)
            {
                const int cell = 16;
                var t = new Texture2D(colors.Count * cell, cell, TextureFormat.RGBA32, false);
                for (int x = 0; x < t.width; x++)
                    for (int y = 0; y < cell; y++) { var c = Recolour(id, colors[x / cell]); c.a = 1f; t.SetPixel(x, y, c); }
                t.Apply();
                var texPath = $"{dir}/{id}_albedo.png";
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
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            var matPath = $"{dir}/{id}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Hole/Master Shader")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetColor("_Color", new Color(Brightness, Brightness, Brightness, 1f));
            mat.SetTexture("_MainTex", tex);
            mat.EnableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
