using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;
using Object = UnityEngine.Object;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Turns the .glb models under Assets/Art/&lt;map&gt;/ into game prefabs without a glTF package: reads the mesh and the
    /// base colour texture, cuts the triangle count to a phone budget, puts the pivot at the bottom centre with the length
    /// along X and the largest side 1 m (the level importer scales it to the Excel footprint), and saves
    /// Assets/Art/&lt;map&gt;/Built/&lt;model&gt;/&lt;model&gt;.prefab. warehouse_body + warehouse_roof become warehouse_01: three
    /// stacked floors and the roof, as a floor stack the game collapses one floor at a time (BuildingSlicer).
    /// </summary>
    public static class GlbModelBuilder
    {
        /// <summary>The map being built: Assets/Art/&lt;s_map&gt;. Map 1 menus set it, "From File" reads Temp/glb_map.txt.</summary>
        static string s_map = "map01_khu_cong_nghiep";
        static string ArtRoot => "Assets/Art/" + s_map;
        static string BuiltRoot => ArtRoot + "/Built";
        static bool IsGround(string name) => name.StartsWith("background_no_wall");
        const int TextureSize = 512;
        const int WarehouseFloors = 3;
        /// <summary>Stacks with another number of body floors (the carousel is one deck under its canopy).</summary>
        static readonly Dictionary<string, int> StackFloors = new Dictionary<string, int> { { "carousel_10", 1 } };
        /// <summary>
        /// Share of the body's height taken by a foundation at its bottom (the stone base of the winter cabin). Floors
        /// above the first are cut there and sit right on the floor below, or the base shows as a grey gap between floors.
        /// </summary>
        static readonly Dictionary<string, float> UpperFloorBaseCut = new Dictionary<string, float> { { "winter_cabin_08", 0.2f } };
        /// <summary>Body floors drawn lower than modelled (the castle watchtower's floors are tall: three made a 40 m tower).</summary>
        static readonly Dictionary<string, float> BodyHeightScale = new Dictionary<string, float> { { "castle_watchtower_09", 0.6f } };
        /// <summary>Longest the airliner at the boarding stairs may be, in truck lengths.</summary>
        const float PlaneMaxLength = 1.6f;

        /// <summary>Triangles per model, from the phone budget (about 750k on screen).</summary>
        static readonly Dictionary<string, int> Budget = new Dictionary<string, int>
        {
            { "factory_worker_01", 900 }, { "speed_bump_01", 400 }, { "roadside_tree_01", 800 }, { "forklift_01", 1500 },
            { "shipping_container_01", 400 }, { "semi_truck_01", 1500 }, { "warehouse_body", 800 }, { "warehouse_roof", 800 },
            { "warehouse_01", 2500 }, { "factory_building_01", 3000 },
        };

        // ------------------------------------------------------------------ glTF JSON (only what is read)
        [Serializable] class Gltf { public Accessor[] accessors; public BufferView[] bufferViews; public GMesh[] meshes; public GMaterial[] materials; public GTexture[] textures; public GImage[] images; public GNode[] nodes; }
        [Serializable] class Accessor { public int bufferView = -1; public int byteOffset; public int componentType; public int count; public string type; }
        [Serializable] class BufferView { public int byteOffset; public int byteLength; public int byteStride; }
        [Serializable] class GMesh { public Primitive[] primitives; }
        [Serializable] class Primitive { public Attributes attributes; public int indices = -1; public int material = -1; }
        [Serializable] class Attributes { public int POSITION = -1; public int NORMAL = -1; public int TEXCOORD_0 = -1; }
        [Serializable] class GMaterial { public Pbr pbrMetallicRoughness; }
        [Serializable] class Pbr { public TexRef baseColorTexture; public float[] baseColorFactor; }
        [Serializable] class TexRef { public int index = -1; }
        [Serializable] class GTexture { public int source = -1; }
        [Serializable] class GImage { public int bufferView = -1; public string mimeType; }
        [Serializable] class GNode { public int mesh = -1; public float[] matrix; public float[] translation; public float[] rotation; public float[] scale; }

        /// <summary>Full detail: the model as delivered (no triangle cut, 2048 texture), for judging the art. Heavy on a phone.</summary>
        static bool s_fullDetail;
        /// <summary>Item level of the model being built (from its L&lt;k&gt;_ file name), 0 when unknown.</summary>
        static int s_level;
        /// <summary>Texture size when not in full detail (Map 1 menus: 512; other maps: 1024, the items stay sharp).</summary>
        static int s_textureSize = TextureSize;

        /// <summary>Triangles by item level: hundreds of small items, a few big ones (about 750k on screen in all).</summary>
        static int LevelBudget(int level) => level switch { 1 => 400, 2 => 500, 3 => 800, 4 => 1000, 5 => 1500, 6 => 2000, 7 => 2500, 8 => 4000, _ => 1500 };
        static bool s_keepOrientation;

        /// <summary>Maps named in Temp/glb_map.txt, one per line (e.g. map02_beach_resort).</summary>
        static IEnumerable<string> MapsFromFile() =>
            File.ReadAllLines("Temp/glb_map.txt").Select(l => l.Trim()).Where(l => l.Length > 0);

        /// <summary>Builds the maps named in Temp/glb_map.txt (one per line) at full quality, as Map 1.</summary>
        [MenuItem("Tools/Hole Game/Models/Build GLB Prefabs For Map From File")]
        public static void BuildMapFromFile()
        {
            foreach (var map in MapsFromFile().ToList())
            {
                s_map = map;
                // Full quality, as Map 1 (README_MapFromModels.md 2.2a): no triangle cut, 2048 textures.
                try { BuildAllFullDetail(); }
                finally { s_map = "map01_khu_cong_nghiep"; }
            }
        }

        /// <summary>Only the ground model of the maps in Temp/glb_map.txt (its outline changed), at full quality; the
        /// items are left as they are.</summary>
        [MenuItem("Tools/Hole Game/Models/Build Ground Only For Map From File")]
        static void BuildGroundFromFile()
        {
            foreach (var map in MapsFromFile().ToList())
            {
                s_map = map;
                s_fullDetail = true;
                try
                {
                    var report = new StringBuilder();
                    foreach (var path in Directory.GetFiles($"{ArtRoot}/background", "background_no_wall*.glb"))
                    {
                        s_level = 0;
                        s_keepOrientation = true;
                        Build(path, Path.GetFileNameWithoutExtension(path), report);
                    }
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    File.WriteAllText("Temp/glb_build.txt", report.ToString());
                    Debug.Log("[GlbModelBuilder] ground only\n" + report);
                }
                finally { s_map = "map01_khu_cong_nghiep"; s_fullDetail = false; }
            }
        }

        [MenuItem("Tools/Hole Game/Models/Refresh Ground For Map From File")]
        static void RefreshGroundFromFile()
        {
            foreach (var map in MapsFromFile().ToList())
            {
                s_map = map;
                foreach (var path in Directory.GetFiles(BuiltRoot, "background_no_wall*.mat", SearchOption.AllDirectories))
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\', '/'));
                    if (!mat || mat.shader.name != "Hole/Ground Surfaces") continue;
                    ApplyGroundSurfaces(mat);
                    EditorUtility.SetDirty(mat);
                    Debug.Log("[GlbModelBuilder] ground refreshed " + path);
                }
            }
            s_map = "map01_khu_cong_nghiep";
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Hole Game/Models/Reimport Prefabs For Map From File")]
        public static void ReimportMapFromFile()
        {
            foreach (var map in MapsFromFile().ToList())
            {
                s_map = map;
                try { ReimportBuilt(); }
                finally { s_map = "map01_khu_cong_nghiep"; }
            }
        }

        [MenuItem("Tools/Hole Game/Models/Build Map 1 GLB Prefabs (Full Detail)")]
        public static void BuildAllFullDetail()
        {
            s_fullDetail = true;
            try { BuildAll(); }
            finally { s_fullDetail = false; }
        }

        [MenuItem("Tools/Hole Game/Models/Build Map 1 GLB Prefabs")]
        public static void BuildAll()
        {
            var report = new StringBuilder();
            var meshes = new Dictionary<string, (Mesh mesh, Material mat)>();
            // New layout: items/<Lk_model>.glb, items/parts/*.glb and background/*.glb, named by file. Older drops: one folder per model.
            // A second island of a theme (map02a_…) has only background/ (its items are the theme's): named by file too.
            bool byFile = Directory.Exists($"{ArtRoot}/items") || Directory.Exists($"{ArtRoot}/background") && Directory.GetFiles($"{ArtRoot}/background", "background_no_wall*.glb").Length > 0;
            var paths = byFile
                ? (Directory.Exists($"{ArtRoot}/items") ? Directory.GetFiles($"{ArtRoot}/items", "*.glb", SearchOption.AllDirectories) : new string[0]).Concat(Directory.Exists($"{ArtRoot}/background") ? Directory.GetFiles($"{ArtRoot}/background", "*.glb") : new string[0])
                : Directory.GetFiles(ArtRoot, "*.glb", SearchOption.AllDirectories).Where(p => !p.Replace('\\', '/').StartsWith(BuiltRoot));
            foreach (var path in paths)
            {
                var raw = byFile ? Path.GetFileNameWithoutExtension(path) : Path.GetFileName(Path.GetDirectoryName(path));
                var name = System.Text.RegularExpressions.Regex.Replace(raw, "^L\\d+_", "");
                var lm = System.Text.RegularExpressions.Regex.Match(raw, "^L(\\d+)_");
                s_level = lm.Success ? int.Parse(lm.Groups[1].Value) : 0;
                // Ground and wall pieces keep the way they were modelled (the map is laid out on them).
                // A straight wall piece is laid with its length along x (the layout expects it), like the items.
                s_keepOrientation = Path.GetFileName(Path.GetDirectoryName(path)) == "background" && !name.StartsWith("wall_straight");
                try { meshes[name] = Build(path, name, report); }
                catch (Exception ex) { report.AppendLine($"{name}: FAILED {ex.Message}"); }
            }
            // Stacked buildings: <name>_body + <name>_roof make <name> (warehouse_body/_roof make warehouse_01).
            foreach (var bodyName in meshes.Keys.Where(k => k.EndsWith("_body")).ToList())
            {
                var stem = bodyName.Substring(0, bodyName.Length - "_body".Length);
                if (!meshes.TryGetValue(stem + "_roof", out var roof)) continue;
                report.AppendLine(BuildWarehouse(meshes[bodyName], roof, stem == "warehouse" ? "warehouse_01" : stem));
            }
            // Models made of separate parts (each eaten on its own): the plane parked at the boarding stairs, the Ferris
            // wheel with cabins that drop off.
            if (meshes.TryGetValue("boarding_stairs_06", out var stairs) && meshes.TryGetValue("airplane_06", out var plane))
                report.AppendLine(BuildStairsWithPlane(stairs, plane, "boarding_stairs_06"));
            if (meshes.TryGetValue("ferris_frame_10", out var frame) && meshes.TryGetValue("ferris_cabin_red_10", out var cabinA))
                report.AppendLine(BuildFerrisWheel(frame, cabinA, meshes.TryGetValue("ferris_cabin_teal_10", out var cabinB) ? cabinB : cabinA, "ferris_wheel_10"));
            foreach (var v in VariantHues.Keys)
                if (meshes.ContainsKey(v)) report.AppendLine(BuildVariants(v));
            // Map 10 uses hand-made FBX models instead of the generated ones.
            if (s_map == "map10_cong_vien_giai_tri") ThemeFixBuilder.Build();
            // Models remade by hand (Assets/ThemeFix/Raccoon) replace the generated ones of this map.
            RaccoonSwap.Build(s_map);
            // Smaller APK, same look: small items' textures at 1024 on Android, meshes stored compressed.
            AssetDatabase.SaveAssets();
            report.Append(PhoneSizeOptimizer.Optimize(s_map));
            AssetDatabase.SaveAssets();
            // Settle the new meshes and textures before anything places the prefabs.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            File.WriteAllText("Temp/glb_build.txt", report.ToString());
            Debug.Log("[GlbModelBuilder]\n" + report);
        }

        /// <summary>
        /// Straight-down render of the built ground (largest side 1 m, centred) to Temp/ground_top.png, with its bounds in
        /// Temp/ground_top.json: the picture the map layout is read from.
        /// </summary>
        [MenuItem("Tools/Hole Game/Models/Render Map 1 Ground From Above")]
        public static void RenderGround()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BuiltRoot}/background_no_wall/background_no_wall.prefab");
            if (!prefab) { Debug.LogError("[GlbModelBuilder] build the prefabs first"); return; }
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            // From the mesh itself: a renderer in a fresh preview scene can still report empty bounds.
            var mf = go.GetComponentInChildren<MeshFilter>();
            var mb = mf.sharedMesh.bounds;
            var b = new Bounds(mf.transform.TransformPoint(mb.center), Vector3.Scale(mb.size, mf.transform.lossyScale));
            Debug.Log($"[GlbModelBuilder] ground bounds {b.size}");
            var lightGo = new GameObject("Light");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1f; light.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var camGo = new GameObject("Camera");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = scene;
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 1f);
            const int px = 2048;
            int w = px, h = Mathf.RoundToInt(px * b.size.z / b.size.x);
            cam.orthographicSize = b.size.z / 2f;
            cam.aspect = (float)w / h;
            cam.nearClipPlane = .01f; cam.farClipPlane = 10f;
            camGo.transform.SetPositionAndRotation(new Vector3(b.center.x, b.max.y + 1f, b.center.z), Quaternion.Euler(90f, 0f, 0f));
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes("Temp/ground_top.png", tex.EncodeToPNG());
            File.WriteAllText("Temp/ground_top.json", JsonUtility.ToJson(new GroundShot { minX = b.min.x, maxX = b.max.x, minZ = b.min.z, maxZ = b.max.z, topY = b.max.y, width = w, height = h }));
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            Debug.Log($"[GlbModelBuilder] ground rendered {w}x{h}, bounds {b.size}");
        }

        /// <summary>Reloads every built model from disk and logs any prefab whose mesh does not resolve.</summary>
        [MenuItem("Tools/Hole Game/Models/Reimport Map 1 Prefabs")]
        public static void ReimportBuilt()
        {
            AssetDatabase.ImportAsset(BuiltRoot, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var report = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { BuiltRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                int missing = go.GetComponentsInChildren<MeshFilter>(true).Count(f => !f.sharedMesh);
                report.AppendLine($"{Path.GetFileNameWithoutExtension(path)}: {(missing == 0 ? "ok" : $"MISSING MESH x{missing}")}");
            }
            File.WriteAllText("Temp/glb_reimport.txt", report.ToString());
            Debug.Log("[GlbModelBuilder] reimport\n" + report);
        }

        [Serializable] class GroundShot { public float minX, maxX, minZ, maxZ, topY; public int width, height; }

        static (Mesh, Material) Build(string path, string name, StringBuilder report)
        {
            var bytes = File.ReadAllBytes(path);
            if (BitConverter.ToUInt32(bytes, 0) != 0x46546C67) throw new Exception("not a binary glTF");
            int jsonLength = BitConverter.ToInt32(bytes, 12);
            var gltf = JsonUtility.FromJson<Gltf>(Encoding.UTF8.GetString(bytes, 20, jsonLength));
            int binStart = 20 + jsonLength + 8;

            var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            int textureImage = -1;
            foreach (var node in gltf.nodes.Where(n => n.mesh >= 0))
            {
                var m = NodeMatrix(node);
                foreach (var prim in gltf.meshes[node.mesh].primitives)
                {
                    int start = verts.Count;
                    var pos = ReadFloats(gltf, bytes, binStart, prim.attributes.POSITION, 3);
                    var nor = prim.attributes.NORMAL >= 0 ? ReadFloats(gltf, bytes, binStart, prim.attributes.NORMAL, 3) : null;
                    var uv = prim.attributes.TEXCOORD_0 >= 0 ? ReadFloats(gltf, bytes, binStart, prim.attributes.TEXCOORD_0, 2) : null;
                    int count = pos.Length / 3;
                    for (int i = 0; i < count; i++)
                    {
                        // glTF is right-handed: mirror X for Unity, and the UV origin is top left.
                        var p = m.MultiplyPoint3x4(new Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]));
                        verts.Add(new Vector3(-p.x, p.y, p.z));
                        if (nor != null) { var n = m.MultiplyVector(new Vector3(nor[i * 3], nor[i * 3 + 1], nor[i * 3 + 2])).normalized; normals.Add(new Vector3(-n.x, n.y, n.z)); }
                        uvs.Add(uv != null ? new Vector2(uv[i * 2], 1f - uv[i * 2 + 1]) : Vector2.zero);
                    }
                    var idx = prim.indices >= 0 ? ReadInts(gltf, bytes, binStart, prim.indices) : Enumerable.Range(0, count).ToArray();
                    for (int i = 0; i + 2 < idx.Length; i += 3) { tris.Add(start + idx[i]); tris.Add(start + idx[i + 2]); tris.Add(start + idx[i + 1]); }
                    if (textureImage < 0 && prim.material >= 0)
                    {
                        var tex = gltf.materials[prim.material].pbrMetallicRoughness?.baseColorTexture;
                        if (tex != null && tex.index >= 0) textureImage = gltf.textures[tex.index].source;
                    }
                }
            }

            // Pivot at the bottom centre, the long side along X, the largest side 1 m.
            var b = new Bounds(verts[0], Vector3.zero);
            foreach (var v in verts) b.Encapsulate(v);
            bool turn = !s_keepOrientation && b.size.z > b.size.x;
            float scale = 1f / Mathf.Max(b.size.x, b.size.z);
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i] - new Vector3(b.center.x, b.min.y, b.center.z);
                if (turn) v = new Vector3(v.z, v.y, -v.x);
                verts[i] = v * scale;
                if (normals.Count == verts.Count && turn) normals[i] = new Vector3(normals[i].z, normals[i].y, -normals[i].x);
            }
            var raw = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            raw.SetVertices(verts); raw.SetUVs(0, uvs); raw.SetTriangles(tris, 0);
            if (normals.Count == verts.Count) raw.SetNormals(normals); else raw.RecalculateNormals();

            // Wall pieces repeat hundreds of times around the island: always cut, even in full detail.
            bool repeated = name.StartsWith("wall_");
            int target = s_fullDetail && !repeated ? int.MaxValue : Budget.TryGetValue(name, out var t) ? t : repeated ? 300
                : name.EndsWith("_body") || name.EndsWith("_roof") ? 1000 : LevelBudget(s_level);
            var mesh = Simplify(raw, tris.Count / 3, target);
            Object.DestroyImmediate(raw);
            mesh.name = name;
            // Switching the index format drops the indices already set: rebuild them in 16 bits when they fit.
            if (mesh.vertexCount < 65000 && mesh.indexFormat != UnityEngine.Rendering.IndexFormat.UInt16)
            {
                var subs = new int[mesh.subMeshCount][];
                for (int s = 0; s < subs.Length; s++) subs[s] = mesh.GetTriangles(s);
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
                for (int s = 0; s < subs.Length; s++) mesh.SetTriangles(subs[s], s);
            }
            mesh.RecalculateBounds();

            var dir = $"{BuiltRoot}/{name}";
            EnsureFolder(dir);
            var meshPath = $"{dir}/{name}_mesh.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            var mat = MakeMaterial(gltf, bytes, binStart, textureImage, dir, name);
            if (!name.EndsWith("_body") && !name.EndsWith("_roof")) SavePrefab(name, dir, root => AddModel(root.transform, name, mesh, mat, Vector3.zero, Vector3.one));
            report.AppendLine($"{name}: {tris.Count / 3} -> {mesh.triangleCount()} triangles, size {mesh.bounds.size.x:F2} x {mesh.bounds.size.y:F2} x {mesh.bounds.size.z:F2}, texture {(textureImage >= 0 ? "yes" : "no")}");
            return (mesh, mat);
        }

        static string BuildWarehouse((Mesh mesh, Material mat) body, (Mesh mesh, Material mat) roof, string name)
        {
            // Roof stretched to the body's footprint; the bodies stacked, the roof on the top floor.
            var bb = body.mesh.bounds; var rb = roof.mesh.bounds;
            var roofScale = new Vector3(bb.size.x / rb.size.x, bb.size.x / rb.size.x, bb.size.z / rb.size.z);
            int floors = StackFloors.TryGetValue(name, out var n) ? n : WarehouseFloors;
            var dir = $"{BuiltRoot}/{name}";
            EnsureFolder(dir);
            // Upper floors without the foundation: cut at its top and lowered onto the floor below.
            var upper = body.mesh;
            float hs = BodyHeightScale.TryGetValue(name, out var squash) ? squash : 1f;
            float cut = UpperFloorBaseCut.TryGetValue(name, out var share) ? bb.size.y * share : 0f;
            if (cut > 0f)
            {
                upper = CutBelow(body.mesh, bb.min.y + cut, name + "_upper");
                var path = $"{dir}/{name}_upper_mesh.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(upper, path);
            }
            float upperHeight = (bb.size.y - cut) * hs;
            float FloorY(int f) => f == 0 ? 0f : bb.size.y * hs + upperHeight * (f - 1);
            float top = FloorY(floors);
            SavePrefab(name, dir, root =>
            {
                var stack = new GameObject("Neon_warehouse_floor").transform;
                stack.SetParent(root.transform, false);
                for (int f = 0; f < floors; f++)
                {
                    var floor = new GameObject("Floor" + f).transform;
                    floor.SetParent(stack, false);
                    AddModel(floor, "body", f == 0 ? body.mesh : upper, body.mat, new Vector3(0f, FloorY(f), 0f), new Vector3(1f, hs, 1f));
                    if (f == floors - 1) AddModel(floor, "roof", roof.mesh, roof.mat, new Vector3(0f, top, 0f), roofScale);
                }
            });
            return $"{name}: {floors} x body{(cut > 0f ? $" (upper floors without the bottom {share:P0})" : "")} + roof = {body.mesh.triangleCount() * floors + roof.mesh.triangleCount()} triangles, height {top + rb.size.y * roofScale.y:F2} for a 1 m footprint";
        }

        /// <summary>
        /// The mesh above a height, moved down so that height is its bottom: everything lower is pressed flat onto the
        /// cut (those faces lie hidden on the floor below).
        /// </summary>
        static Mesh CutBelow(Mesh src, float y, string name)
        {
            var v = src.vertices;
            for (int i = 0; i < v.Length; i++) v[i].y = Mathf.Max(v[i].y, y) - y;
            var m = Object.Instantiate(src);
            m.name = name;
            m.vertices = v;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A parts model: Neon_parts_floor with one child per part (ModelPart), each eaten on its own.</summary>
        static Transform PartsRoot(GameObject root)
        {
            var t = new GameObject("Neon_parts_floor").transform;
            t.SetParent(root.transform, false);
            return t;
        }

        static Transform AddPart(Transform parts, string name, int level, bool drops)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parts, false);
            var p = t.gameObject.AddComponent<ModelPart>();
            p.Level = level;
            p.DropsWithMain = drops;
            return t;
        }

        /// <summary>Plane placement, tunable for tests (Temp/plane_tune.txt: door share from the nose, sill share of the fuselage height, gap to the truck).</summary>
        static float[] PlaneTune()
        {
            var v = new[] { 0.2f, 0.5f, 0.01f, PlaneMaxLength };
            if (!File.Exists("Temp/plane_tune.txt")) return v;
            var p = File.ReadAllText("Temp/plane_tune.txt").Trim().Split(' ');
            for (int i = 0; i < Mathf.Min(p.Length, 4); i++) float.TryParse(p[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i]);
            return v;
        }

        /// <summary>
        /// Boarding stairs truck with a toy airliner parked at the top of its stairs: the fuselage across the truck's
        /// end, its front door (left side) at the top platform. The truck keeps its size; the plane is a separate,
        /// bigger item (level 8, as the terminal).
        /// </summary>
        static string BuildStairsWithPlane((Mesh mesh, Material mat) stairs, (Mesh mesh, Material mat) plane, string name)
        {
            var tune = PlaneTune();
            var sv = stairs.mesh.vertices; var sb = stairs.mesh.bounds;
            // The stairs' top: the highest vertices, at one end of the truck (x).
            float topY = sb.max.y;
            float topX = sv.Where(p => p.y > sb.min.y + sb.size.y * 0.9f).Average(p => p.x);
            float side = topX >= 0f ? 1f : -1f;
            float truckEnd = side > 0 ? sb.max.x : sb.min.x;

            // Plane: its tail fin is the highest part, at one end of the fuselage.
            var pv = plane.mesh.vertices; var pb = plane.mesh.bounds;
            var tail = pv.Where(p => p.y > pb.min.y + pb.size.y * 0.85f).ToList();
            float tailX = tail.Average(p => p.x) - pb.center.x, tailZ = tail.Average(p => p.z) - pb.center.z;
            bool alongX = Mathf.Abs(tailX) / pb.extents.x > Mathf.Abs(tailZ) / pb.extents.z;
            // Turn the fuselage along z, nose towards +z: its left side (the door) then faces -x, where the truck is.
            // Mirrored when the stairs rise towards -x.
            Quaternion turn = alongX ? Quaternion.Euler(0f, tailX > 0f ? 90f : -90f, 0f) : Quaternion.Euler(0f, tailZ > 0f ? 180f : 0f, 0f);
            if (side < 0f) turn = Quaternion.Euler(0f, 180f, 0f) * turn;
            var turned = pv.Select(p => turn * p).ToArray();
            var tb = new Bounds(turned[0], Vector3.zero);
            foreach (var p in turned) tb.Encapsulate(p);
            float noseZ = side > 0 ? tb.max.z : tb.min.z, length = tb.size.z;
            // The front door, part of the way back from the nose.
            float doorZ = noseZ - Mathf.Sign(noseZ - tb.center.z) * length * tune[0];
            var atDoor = turned.Where(p => Mathf.Abs(p.z - doorZ) < length * 0.04f).ToList();
            float bodyTop = atDoor.Max(p => p.y);
            float bodyEdge = side > 0 ? atDoor.Min(p => p.x) : atDoor.Max(p => p.x);
            // Door sill (a share of the fuselage height) level with the stairs' top platform.
            // ...but never longer than a few trucks (it would outgrow the terminal and every hole size with it).
            float scale = Mathf.Min(topY / Mathf.Max(0.05f, bodyTop * tune[1]), tune[3] / length);
            var at = new Vector3(truckEnd + side * tune[2] - bodyEdge * scale, 0f, -doorZ * scale);

            var dir = $"{BuiltRoot}/{name}";
            EnsureFolder(dir);
            SavePrefab(name, dir, root =>
            {
                var parts = PartsRoot(root);
                AddModel(AddPart(parts, "Stairs", 0, false), "stairs", stairs.mesh, stairs.mat, Vector3.zero, Vector3.one);
                var p = AddPart(parts, "Airplane", 8, false);
                p.localPosition = at;
                p.localRotation = turn;
                AddModel(p, "airplane", plane.mesh, plane.mat, Vector3.zero, Vector3.one * scale);
            });
            return $"{name}: stairs + airplane (x{scale:F2}, {length * scale:F2} m long for a 1 m truck, door at the {(side > 0 ? "+x" : "-x")} end)";
        }

        /// <summary>
        /// Ferris wheel frame with eight cabins on its rim (red and teal by turns). Each cabin is its own small item that
        /// drops off when the wheel starts to fall.
        /// </summary>
        static string BuildFerrisWheel((Mesh mesh, Material mat) frame, (Mesh mesh, Material mat) cabinA, (Mesh mesh, Material mat) cabinB, string name)
        {
            var fv = frame.mesh.vertices; var fb = frame.mesh.bounds;
            // The wheel stands in the x-y plane (its long side is x): above the base its width is the rim's diameter.
            var wheel = fv.Where(p => p.y > fb.min.y + fb.size.y * 0.35f).ToList();
            float minX = wheel.Min(p => p.x), maxX = wheel.Max(p => p.x);
            float radius = (maxX - minX) * 0.5f;
            var centre = new Vector3((minX + maxX) * 0.5f, fb.max.y - radius, wheel.Average(p => p.z));
            float cabinSize = radius * 2f * 0.21f;
            float ring = radius * 0.86f;
            var dir = $"{BuiltRoot}/{name}";
            EnsureFolder(dir);
            SavePrefab(name, dir, root =>
            {
                var parts = PartsRoot(root);
                AddModel(AddPart(parts, "Frame", 0, false), "frame", frame.mesh, frame.mat, Vector3.zero, Vector3.one);
                for (int k = 0; k < 8; k++)
                {
                    float a = Mathf.PI * 0.5f + k * Mathf.PI / 4f;
                    var cabin = k % 2 == 0 ? cabinA : cabinB;
                    var t = AddPart(parts, "Cabin" + k, 3, true);
                    // Centred on its rim point (as on the reference sheet), upright.
                    var cb = cabin.mesh.bounds;
                    t.localPosition = centre + new Vector3(Mathf.Cos(a) * ring, Mathf.Sin(a) * ring - cb.size.y * cabinSize * 0.5f, 0f);
                    AddModel(t, "cabin", cabin.mesh, cabin.mat, Vector3.zero, Vector3.one * cabinSize);
                }
            });
            return $"{name}: frame + 8 cabins (wheel radius {radius:F2}, cabin {cabinSize:F2} for a 1 m frame)";
        }

        static void AddModel(Transform parent, string name, Mesh mesh, Material mat, Vector3 at, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void SavePrefab(string name, string dir, Action<GameObject> fill)
        {
            var root = new GameObject(name);
            fill(root);
            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        static Material MakeMaterial(Gltf gltf, byte[] bytes, int binStart, int image, string dir, string name)
        {
            Texture2D tex = null;
            if (image >= 0)
            {
                var view = gltf.bufferViews[gltf.images[image].bufferView];
                var texPath = $"{dir}/{name}_albedo.png";
                var data = new byte[view.byteLength];
                Buffer.BlockCopy(bytes, binStart + view.byteOffset, data, 0, view.byteLength);
                // The game camera has no colour grading (phone cost): the brighter, livelier look is baked into the texture.
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                // A hand-fixed texture beside the models (Source~ is hidden from Unity) wins over the embedded one:
                // the ground's tree dots are painted out there (Docs/LevelData/ExcelMaps/tools/clean_ground_dots.py).
                var fixedPath = $"{ArtRoot}/background/Source~/{name}_albedo.png";
                t.LoadImage(File.Exists(fixedPath) ? File.ReadAllBytes(fixedPath) : data);
                Boost(t, IsGround(name) ? GroundSaturation : ItemSaturation, IsGround(name) ? GroundBrightness : ItemBrightness);
                File.WriteAllBytes(texPath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
                importer.maxTextureSize = s_fullDetail ? 2048 : s_textureSize;
                importer.anisoLevel = 8;
                // One texture over the whole island: keep it sharp (no compression, best filtering at a slant).
                if (IsGround(name)) { importer.textureCompression = TextureImporterCompression.Uncompressed; importer.anisoLevel = 16; importer.filterMode = FilterMode.Trilinear; }
                importer.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            var matPath = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Hole/Master Shader")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", tex);
            if (tex) mat.EnableKeyword("_MS_USE_TEXTURE"); else mat.DisableKeyword("_MS_USE_TEXTURE");
            if (IsGround(name)) ApplyGroundTiles(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static string GroundTilesDir => ArtRoot + "/background/GroundTiles";

        [Serializable]
        class GroundColors { public float[] lot, pink, kerb, grass, road, white, yellow; }

        /// <summary>
        /// The sharp ground (Docs/LevelData/ExcelMaps/tools/ground_tiles.py): when its distance maps and tiling pictures
        /// exist, the ground material draws surfaces with "Hole/Ground Tiles" instead of the one blurry 2048 picture.
        /// </summary>
        static void ApplyGroundTiles(Material mat)
        {
            if (File.Exists($"{GroundTilesDir}/surfaces.json")) { ApplyGroundSurfaces(mat); return; }
            var shader = Shader.Find("Hole/Ground Tiles");
            if (!shader || !File.Exists($"{GroundTilesDir}/ground_sdf_a.png")) return;
            Texture2D Load(string file, bool sdf)
            {
                var path = $"{GroundTilesDir}/{file}";
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.sRGBTexture = false;                       // distances and grey detail are data, not colours
                imp.mipmapEnabled = true;
                imp.wrapMode = sdf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = sdf ? 4 : 8;
                imp.maxTextureSize = sdf ? 2048 : 512;
                imp.textureCompression = sdf ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            mat.shader = shader;
            mat.SetTexture("_SdfA", Load("ground_sdf_a.png", true));
            mat.SetTexture("_SdfB", Load("ground_sdf_b.png", true));
            mat.SetTexture("_TileRoad", Load("tile_road.png", false));
            mat.SetTexture("_TileLot", Load("tile_lot.png", false));
            mat.SetTexture("_TilePink", Load("tile_pink.png", false));
            mat.SetTexture("_TileGrass", Load("tile_grass.png", false));
            var colors = JsonUtility.FromJson<GroundColors>(File.ReadAllText($"{GroundTilesDir}/colors.json"));
            // The same lift the old ground picture got (Boost), so the colours match the items.
            Color C(float[] c)
            {
                Color.RGBToHSV(new Color(c[0], c[1], c[2]), out var h, out var s, out var v);
                return Color.HSVToRGB(h, Mathf.Clamp01(s * GroundSaturation), Mathf.Clamp01(v * GroundBrightness));
            }
            mat.SetColor("_ColLot", C(colors.lot)); mat.SetColor("_ColPink", C(colors.pink)); mat.SetColor("_ColKerb", C(colors.kerb));
            mat.SetColor("_ColGrass", C(colors.grass)); mat.SetColor("_ColRoad", C(colors.road));
            mat.SetColor("_ColWhite", C(colors.white)); mat.SetColor("_ColYellow", C(colors.yellow));
        }

        [Serializable] class GroundSurface { public string kind; public float[] color; public string detail; public float strength; }
        [Serializable] class GroundSurfaceSet { public float range; public GroundSurface[] surfaces; }

        /// <summary>
        /// Sharp ground for Maps 2-9 (Docs/LevelData/ExcelMaps/tools/ground_tiles_auto.py): up to 8 colour areas and
        /// drawn lines, each with a distance map, drawn by "Hole/Ground Surfaces" instead of the one blurry picture.
        /// </summary>
        static void ApplyGroundSurfaces(Material mat)
        {
            var shader = Shader.Find("Hole/Ground Surfaces");
            if (!shader) { Debug.LogError("[GlbModelBuilder] shader Hole/Ground Surfaces not found"); return; }
            Texture2D Load(string file, bool sdf)
            {
                var path = $"{GroundTilesDir}/{file}";
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.sRGBTexture = false;
                imp.mipmapEnabled = true;
                imp.wrapMode = sdf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = sdf ? 4 : 8;
                imp.maxTextureSize = sdf ? 2048 : 512;
                imp.textureCompression = file.StartsWith("surfaces_sdf") ? TextureImporterCompression.Uncompressed // block compression makes the edges wobble
                    : sdf ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var set = JsonUtility.FromJson<GroundSurfaceSet>(File.ReadAllText($"{GroundTilesDir}/surfaces.json"));
            mat.shader = shader;
            mat.SetTexture("_SdfA", Load("surfaces_sdf_a.png", true));
            mat.SetTexture("_SdfB", Load("surfaces_sdf_b.png", true));
            if (File.Exists($"{GroundTilesDir}/detail_ratio.png")) mat.SetTexture("_DetailRatio", Load("detail_ratio.png", true));
            mat.SetTexture("_TileGrain", Load("tile_grain.png", false));
            mat.SetTexture("_TilePavers", Load("tile_pavers.png", false));
            mat.SetFloat("_SdfRange", set.range > 0 ? set.range : 8f);
            for (int i = 0; i < 8; i++)
            {
                var sf = set.surfaces != null && i < set.surfaces.Length ? set.surfaces[i] : null;
                if (sf == null) { mat.SetColor($"_Col{i}", Color.white); mat.SetVector($"_Det{i}", Vector4.zero); continue; }
                // The same lift the old ground picture got (Boost), so the colours match the items.
                Color.RGBToHSV(new Color(sf.color[0], sf.color[1], sf.color[2]), out var h, out var s, out var v);
                mat.SetColor($"_Col{i}", Color.HSVToRGB(h, Mathf.Clamp01(s * GroundSaturation), Mathf.Clamp01(v * GroundBrightness)));
                mat.SetVector($"_Det{i}", new Vector4(sf.detail == "pavers" ? 1f : 0f, sf.strength, 0f, 0f));
            }
        }

        const float ItemSaturation = 1.18f, ItemBrightness = 1.04f, GroundSaturation = 1.12f, GroundBrightness = 1.08f;

        static void Boost(Texture2D t, float saturation, float brightness)
        {
            var px = t.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                Color.RGBToHSV(px[i], out var h, out var s, out var v);
                var c = Color.HSVToRGB(h, Mathf.Clamp01(s * saturation), Mathf.Clamp01(v * brightness));
                px[i] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), px[i].a);
            }
            t.SetPixels32(px);
            t.Apply();
        }

        // ------------------------------------------------------------------ colour variants (the demo has trucks and containers in many colours)

        /// <summary>Target hues per model: copies whose main colour is turned to each, saved as &lt;model&gt;_v1.. next to the model.</summary>
        static readonly Dictionary<string, float[]> VariantHues = new Dictionary<string, float[]>
        {
            { "semi_truck_01", new[] { .77f, .79f, .33f, .0f } },           // purple twice (the demo's trucks are mostly purple), green, red
            { "shipping_container_01", new[] { .60f, .33f, .77f, .08f } },  // blue, green, purple, orange
        };

        static string BuildVariants(string name)
        {
            if (!VariantHues.TryGetValue(name, out var hues)) return null;
            var dir = $"{BuiltRoot}/{name}";
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{name}.prefab");
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes($"{dir}/{name}_albedo.png"));
            var px = src.GetPixels32();
            // The main colour: the most common hue among clearly coloured pixels.
            var bins = new int[36];
            foreach (var p in px)
            {
                Color.RGBToHSV(p, out var h, out var s, out var v);
                if (s > .35f && v > .25f) bins[Mathf.Min(35, (int)(h * 36))]++;
            }
            int best = 0;
            for (int i = 1; i < 36; i++) if (bins[i] > bins[best]) best = i;
            float main = (best + .5f) / 36f;
            for (int k = 0; k < hues.Length; k++)
            {
                var outPx = (Color32[])px.Clone();
                for (int i = 0; i < outPx.Length; i++)
                {
                    Color.RGBToHSV(outPx[i], out var h, out var s, out var v);
                    float d = Mathf.Abs(Mathf.DeltaAngle(h * 360f, main * 360f)) / 360f;
                    if (s < .25f || d > .07f) continue;
                    var c = Color.HSVToRGB(Mathf.Repeat(hues[k] + (h - main), 1f), s, v);
                    outPx[i] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), outPx[i].a);
                }
                var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                t.SetPixels32(outPx); t.Apply();
                var texPath = $"{dir}/{name}_albedo_v{k + 1}.png";
                File.WriteAllBytes(texPath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
                importer.maxTextureSize = s_fullDetail ? 2048 : s_textureSize; importer.anisoLevel = 8;
                importer.SaveAndReimport();
                var matPath = $"{dir}/{name}_v{k + 1}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!mat) { mat = new Material(Shader.Find("Hole/Master Shader")); AssetDatabase.CreateAsset(mat, matPath); }
                mat.SetColor("_Color", Color.white);
                mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
                mat.EnableKeyword("_MS_USE_TEXTURE");
                EditorUtility.SetDirty(mat);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = mat;
                inst.name = $"{name}_v{k + 1}";
                PrefabUtility.SaveAsPrefabAsset(inst, $"{dir}/{name}_v{k + 1}.prefab");
                Object.DestroyImmediate(inst);
            }
            Object.DestroyImmediate(src);
            return $"{name}: {hues.Length} colour variants from main hue {main:F2}";
        }

        static Matrix4x4 NodeMatrix(GNode n)
        {
            if (n.matrix != null && n.matrix.Length == 16)
            {
                var m = new Matrix4x4();
                for (int i = 0; i < 16; i++) m[i % 4, i / 4] = n.matrix[i];
                return m;
            }
            var t = n.translation != null && n.translation.Length == 3 ? new Vector3(n.translation[0], n.translation[1], n.translation[2]) : Vector3.zero;
            var r = n.rotation != null && n.rotation.Length == 4 ? new Quaternion(n.rotation[0], n.rotation[1], n.rotation[2], n.rotation[3]) : Quaternion.identity;
            var s = n.scale != null && n.scale.Length == 3 ? new Vector3(n.scale[0], n.scale[1], n.scale[2]) : Vector3.one;
            return Matrix4x4.TRS(t, r, s);
        }

        static float[] ReadFloats(Gltf g, byte[] bytes, int binStart, int accessor, int width)
        {
            var a = g.accessors[accessor]; var v = g.bufferViews[a.bufferView];
            int stride = v.byteStride > 0 ? v.byteStride : width * 4;
            var result = new float[a.count * width];
            int baseOffset = binStart + v.byteOffset + a.byteOffset;
            for (int i = 0; i < a.count; i++)
                for (int c = 0; c < width; c++)
                    result[i * width + c] = BitConverter.ToSingle(bytes, baseOffset + i * stride + c * 4);
            return result;
        }

        static int[] ReadInts(Gltf g, byte[] bytes, int binStart, int accessor)
        {
            var a = g.accessors[accessor]; var v = g.bufferViews[a.bufferView];
            int size = a.componentType == 5125 ? 4 : a.componentType == 5123 ? 2 : 1;
            int stride = v.byteStride > 0 ? v.byteStride : size;
            int baseOffset = binStart + v.byteOffset + a.byteOffset;
            var result = new int[a.count];
            for (int i = 0; i < a.count; i++)
            {
                int o = baseOffset + i * stride;
                result[i] = size == 4 ? (int)BitConverter.ToUInt32(bytes, o) : size == 2 ? BitConverter.ToUInt16(bytes, o) : bytes[o];
            }
            return result;
        }

        static Mesh Simplify(Mesh src, int tris, int target)
        {
            if (tris <= target) return Object.Instantiate(src);
            var kept = Simplify(src, tris, target, true);
            int left = kept.triangleCount();
            if (left <= target * 1.05f) return kept;
            var result = Simplify(kept, left, target, false);
            Object.DestroyImmediate(kept);
            if (result.triangleCount() <= target * 1.05f) return result;
            Object.DestroyImmediate(result);
            return Simplify(src, tris, target, false);
        }

        static Mesh Simplify(Mesh src, int tris, int target, bool keepSeams)
        {
            var simplifier = new MeshSimplifier
            {
                SimplificationOptions = new SimplificationOptions
                {
                    PreserveBorderEdges = false, PreserveUVSeamEdges = keepSeams, PreserveUVFoldoverEdges = false, PreserveSurfaceCurvature = false,
                    EnableSmartLink = true, VertexLinkDistance = double.Epsilon, MaxIterationCount = 100, Agressiveness = 7.0, UVComponentCount = 2,
                },
            };
            simplifier.Initialize(src);
            simplifier.SimplifyMesh(Mathf.Clamp01(target / (float)tris));
            return simplifier.ToMesh();
        }

        static int triangleCount(this Mesh m)
        {
            int n = 0;
            for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s) / 3;
            return n;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
