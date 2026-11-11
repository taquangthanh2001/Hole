using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Builds scenes from the layouts of Docs/LevelData/ExcelMaps_800/tools (unity_level.json). The item counts and positions come
    /// from that data, nothing is placed here. Items are coloured placeholder blocks with the real size until the models exist.
    /// </summary>
    public static class GeneratedLevelImporter
    {
        const string DataRoot = "Docs/LevelData/LayoutDemo";
        /// <summary>Every generated map is an island in this sea (the old levels' water).</summary>
        const string DefaultSea = "Assets/Material/Water_CityRevised.mat";
        /// <summary>A lighter, softer copy of the old levels' sea for the generated maps (the island should stand out, as in the demo).</summary>
        const string GeneratedSea = OutFolder + "/Materials/Sea_Generated.mat";

        static Material SeaFor(string requested)
        {
            if (!string.IsNullOrEmpty(requested) && requested != DefaultSea) return AssetDatabase.LoadAssetAtPath<Material>(requested);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GeneratedSea);
            if (!mat)
            {
                EnsureFolder(MaterialFolder);
                AssetDatabase.CopyAsset(DefaultSea, GeneratedSea);
                mat = AssetDatabase.LoadAssetAtPath<Material>(GeneratedSea);
            }
            mat.SetColor("_Color1", new Color(.52f, .86f, 1f));
            mat.SetColor("_Color2", new Color(.30f, .64f, .93f));
            EditorUtility.SetDirty(mat);
            return mat;
        }
        const string OutFolder = "Assets/_Game/Levels/Generated";
        const string MaterialFolder = OutFolder + "/Materials";
        const string TemplateScene = "MyLevel_Neon";
        const string LevelsAsset = "Assets/_Game/Data/Levels.asset";
        const string ReportFile = "Temp/generated_import.txt";
        const string RequestFile = "Temp/generated_request.txt";
        const float GroundCell = 2.5f;

        static readonly Color[] LevelColours =
        {
            new Color(1f, 1f, 1f), new Color(1f, .88f, .24f), new Color(.47f, .86f, .35f), new Color(.24f, .78f, .78f),
            new Color(.27f, .51f, .94f), new Color(.63f, .35f, .9f), new Color(.94f, .43f, .67f), new Color(.88f, .2f, .2f),
        };

        [Serializable]
        class GenItem
        {
            public string id, prefabId, type, kind;
            public int level;
            public float x, z, yaw, radius, length, width;
            // Optional: 1-based index into GenLevel.routes (0 = stands still) and the route point it starts on.
            public int route, routeStart;
            public float routeYaw;
        }

        [Serializable]
        class GenRoute
        {
            public float[] x, z;
            public float speed;
            public bool loop;
        }

        [Serializable]
        class GenLevel
        {
            public string mapId, theme, scene, variant;
            public float time, skill, spawnX, spawnZ;
            public int bots, coins;
            public float[] groundColor, boundaryX, boundaryZ, botX, botZ, tileZ, tileX0, tileX1, palette;
            public int[] tileKind;
            public GenItem[] items;
            // Optional: a ground model (largest side groundSize metres, turned groundYaw) and wall pieces along the edge.
            public string groundModel, wallModel, seaMaterial;
            public float groundSize, groundYaw, groundSurface, seaY;
            public float[] wallX, wallZ, wallYaw, wallLength;
            public GenRoute[] routes;
        }

        [MenuItem("Tools/Hole Game/Generated Levels/Import All (Variant A)")]
        static void ImportAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            s_models.Clear();
            var report = new StringBuilder();
            foreach (var file in LevelFiles("A_Natural")) Import(file, report);
            AssetDatabase.SaveAssets();
            File.WriteAllText(ReportFile, report.ToString());
            Debug.Log("[GeneratedLevels] " + report);
        }

        /// <summary>Temp/generated_request.txt holds e.g. "5 A": map number and variant letter.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Import From File")]
        static void ImportFromFile()
        {
            var p = File.ReadAllText(RequestFile).Trim().Split(' ');
            var report = new StringBuilder();
            var folder = Directory.GetDirectories(DataRoot, $"map{int.Parse(p[0]):00}_*").First();
            var variant = Directory.GetDirectories(folder).First(d => Path.GetFileName(d).StartsWith(p[1]));
            Import(Path.Combine(variant, "unity_level.json"), report);
            AssetDatabase.SaveAssets();
            File.WriteAllText(ReportFile, report.ToString());
            Debug.Log("[GeneratedLevels] " + report);
        }

        static IEnumerable<string> LevelFiles(string variant) =>
            Directory.GetDirectories(DataRoot, "map*").OrderBy(d => d).Select(d => Path.Combine(d, variant, "unity_level.json")).Where(File.Exists);

        static string SceneNameOf(GenLevel level) => $"{level.scene}_{level.variant}";

        static void Import(string file, StringBuilder report)
        {
            var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(file));
            var name = SceneNameOf(level);
            var path = $"{OutFolder}/{name}.unity";
            EnsureFolder(OutFolder);
            EnsureFolder(MaterialFolder);

            var active = SceneManager.GetActiveScene();
            var loaded = SceneManager.GetSceneByPath(path);
            if (loaded.IsValid() && loaded.isLoaded) EditorSceneManager.CloseScene(loaded, true);
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var template = GameSetup.FindScenePath(TemplateScene);
            if (template == null || !AssetDatabase.CopyAsset(template, path)) { report.AppendLine($"{name}: FAILED, could not copy {TemplateScene}"); return; }

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var arena = FindArena(scene);
            if (!arena) { report.AppendLine($"{name}: FAILED, the template has no Arena"); EditorSceneManager.CloseScene(scene, true); return; }
            foreach (Transform c in arena.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
            foreach (var r in scene.GetRootGameObjects())
            {
                if (arena.IsChildOf(r.transform)) continue;
                bool lighting = r.GetComponentInChildren<Light>(true) || r.GetComponentInChildren<UnityEngine.Rendering.Volume>(true) || r.GetComponentInChildren<ReflectionProbe>(true);
                if (!lighting) Object.DestroyImmediate(r);
            }
            if (arena.parent)
                foreach (Transform s in arena.parent.Cast<Transform>().ToList())
                    if (s != arena && !s.GetComponentInChildren<Light>(true)) Object.DestroyImmediate(s.gameObject);

            int strips = BuildGround(arena, level);
            BuildSpawns(arena, level);
            BuildItems(arena, level, name);
            EditorSceneManager.SaveScene(scene);

            // Counted from what is in the scene, not from what was asked for.
            var built = arena.GetComponentsInChildren<Rigidbody>(true).GroupBy(b => b.name).ToDictionary(g => g.Key, g => g.Count());
            var wanted = level.items.GroupBy(i => i.prefabId).ToDictionary(g => g.Key, g => g.Count());
            bool same = wanted.Count == built.Count && wanted.All(w => built.TryGetValue(w.Key, out var n) && n == w.Value);
            // A model whose mesh did not load would be an invisible item: count them.
            int noMesh = arena.GetComponentsInChildren<MeshFilter>(true).Count(f => !f.sharedMesh);
            report.AppendLine($"{name}: {level.theme}, {built.Values.Sum()}/{level.items.Length} items, {(same ? "counts match" : "COUNTS DIFFER")}, {strips} ground strips, " +
                              (noMesh == 0 ? "every model has its mesh" : $"MISSING MESH on {noMesh} objects"));

            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(scene, true);
        }

        static int BuildGround(Transform arena, GenLevel level)
        {
            var ground = new GameObject("Ground").transform;
            ground.SetParent(arena, false);
            float minX = level.boundaryX.Min(), maxX = level.boundaryX.Max(), minZ = level.boundaryZ.Min(), maxZ = level.boundaryZ.Max();
            // One long block per run of a district or road: the walk grid reads each renderer's box, so a shape needs many straight pieces.
            var materials = new Material[level.palette.Length / 3];
            for (int k = 0; k < materials.Length; k++)
                materials[k] = SavedMaterial($"Ground_{level.scene}_{k}", new Color(level.palette[k * 3], level.palette[k * 3 + 1], level.palette[k * 3 + 2]));
            // With a ground model the strips only tell the game where the land is: they sit inside the model's slab.
            var model = string.IsNullOrEmpty(level.groundModel) ? null : ModelFor(level.groundModel);
            float stripY = model ? -1.9f : -.5f;
            if (model) PlaceGroundModel(arena, level, model);
            PlaceSea(arena, level);
            for (int i = 0; i < level.tileZ.Length; i++)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "GroundStrip";
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(ground, false);
                strip.transform.position = new Vector3((level.tileX0[i] + level.tileX1[i]) / 2, stripY, level.tileZ[i]);
                strip.transform.localScale = new Vector3(level.tileX1[i] - level.tileX0[i], 1f, GroundCell);
                strip.GetComponent<Renderer>().sharedMaterial = materials[level.tileKind[i]];
            }
            int strips = level.tileZ.Length;
            var col = new GameObject("GroundCollider");
            col.transform.SetParent(ground, false);
            var box = col.AddComponent<BoxCollider>();
            box.center = new Vector3((minX + maxX) / 2, -.5f, (minZ + maxZ) / 2);
            box.size = new Vector3(maxX - minX, 1f, maxZ - minZ);
            return strips;
        }

        static void BuildSpawns(Transform arena, GenLevel level)
        {
            var root = new GameObject("SpawnPoints").transform;
            root.SetParent(arena, false);
            void Add(string n, float x, float z)
            {
                var t = new GameObject(n).transform;
                t.SetParent(root, false);
                t.position = new Vector3(x, 0f, z);
            }
            Add(MapRuntime.PlayerStartName, level.spawnX, level.spawnZ);
            for (int i = 0; i < level.botX.Length; i++) Add(MapRuntime.BotStartName + i, level.botX[i], level.botZ[i]);
        }

        static void BuildItems(Transform arena, GenLevel level, string name)
        {
            var falling = new GameObject("FallingObjects").transform;
            falling.SetParent(arena, false);
            var map = new GameObject(name + "_FallingObjects").transform;
            map.SetParent(falling, false);
            var groups = new Dictionary<string, Transform>();
            foreach (var it in level.items)
            {
                // MapRuntime knows a building by the word in its parent's name.
                bool building = it.type == "Nhà" || it.type == "Công trình";
                var groupName = (building ? "Building_" : "Items_") + it.prefabId;
                if (!groups.TryGetValue(groupName, out var group))
                {
                    group = new GameObject(groupName).transform;
                    group.SetParent(map, false);
                    groups[groupName] = group;
                }
                var root = new GameObject(it.prefabId);
                root.transform.SetParent(group, false);
                root.transform.SetPositionAndRotation(new Vector3(it.x, 0f, it.z), Quaternion.Euler(0f, -it.yaw, 0f));
                var body = root.AddComponent<Rigidbody>();
                body.isKinematic = true;
                root.AddComponent<ItemLevelTag>().Level = it.level;
                if (it.route > 0 && level.routes != null && it.route <= level.routes.Length)
                {
                    var r = level.routes[it.route - 1];
                    var rider = root.AddComponent<RouteRider>();
                    for (int k = 0; k < r.x.Length; k++) rider.Points.Add(new Vector3(r.x[k], 0f, r.z[k]));
                    rider.StartIndex = it.routeStart;
                    rider.Speed = r.speed;
                    rider.Loop = r.loop;
                    rider.YawOffset = it.routeYaw;
                }

                bool round = it.kind == "circle";
                // A built model (Assets/Art/<map>/Built/<id>/<id>.prefab, largest side 1 m) scaled to the Excel footprint.
                var model = PickVariant(it.prefabId, it.id);
                if (model)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.scene);
                    inst.transform.SetParent(root.transform, false);
                    // Wall pieces: length along the model's long side, height and thickness from width (they stay those of
                    // the long piece however short the piece is cut).
                    inst.transform.localScale = it.prefabId.StartsWith("wall_") ? new Vector3(it.length, it.width, it.width)
                        : Vector3.one * (round ? it.radius * 2f : Mathf.Max(it.length, it.width));
                    // The stack of floors must sit right under the edible root for BuildingSlicer.
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    var stack = inst.transform.Find("Neon_warehouse_floor");
                    if (stack) { stack.SetParent(root.transform, true); Object.DestroyImmediate(inst); }
                    // A collider of the model's own box: the game would otherwise build one from the turned world box.
                    var local = LocalMeshBounds(root.transform);
                    var box = root.AddComponent<BoxCollider>();
                    box.center = local.center;
                    box.size = local.size;
                    continue;
                }
                var shape = GameObject.CreatePrimitive(round ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                shape.name = "Placeholder";
                shape.transform.SetParent(root.transform, false);
                float across = round ? it.radius * 2f : Mathf.Max(it.length, it.width);
                float height = across * HeightFactor(it.type);
                // A Unity cylinder is 2 units tall at scale 1.
                shape.transform.localScale = round ? new Vector3(across, height / 2f, across) : new Vector3(it.length, height, it.width);
                shape.transform.localPosition = new Vector3(0f, height / 2f, 0f);
                if (round)
                {
                    // Its capsule collider would not match the block: a box of the same size.
                    Object.DestroyImmediate(shape.GetComponent<Collider>());
                    shape.AddComponent<BoxCollider>().size = new Vector3(.7f, 2f, .7f);
                }
                shape.GetComponent<Renderer>().sharedMaterial = LevelMaterial(it.level);
            }
        }

        /// <summary>The ground model with its top at y 0 (Ground layer, so holes cut through it), and the wall pieces along its edge.</summary>
        /// <summary>
        /// Sea all round every generated map, as on the old levels: the Hole/Water material on a wide plane just under
        /// the ground (WaterShore finds it by its shader and draws the shore foam).
        /// </summary>
        static void PlaceSea(Transform arena, GenLevel level)
        {
            var sea = SeaFor(level.seaMaterial);
            if (!sea) return;
            // Under GroundModel: WaterShore leaves a sea there at the height set here.
            var root = arena.Find("GroundModel") ?? new GameObject("GroundModel").transform;
            root.SetParent(arena, false);
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Sea";
            Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.transform.SetParent(root, false);
            plane.transform.localPosition = new Vector3(0f, level.seaY < 0f ? level.seaY : -.2f, 0f);
            plane.transform.localScale = new Vector3(160f, 1f, 160f);
            plane.GetComponent<Renderer>().sharedMaterial = sea;
        }

        static void PlaceGroundModel(Transform arena, GenLevel level, GameObject model)
        {
            var root = new GameObject("GroundModel").transform;
            root.SetParent(arena, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, arena.gameObject.scene);
            inst.transform.SetParent(root, false);
            inst.transform.localScale = Vector3.one * level.groundSize;
            inst.transform.localRotation = Quaternion.Euler(0f, level.groundYaw, 0f);
            // The walking surface (not the highest bump) at y 0, where the game's ground and the objects are.
            float top = (level.groundSurface > 0f ? level.groundSurface : LocalMeshBounds(inst.transform).max.y) * level.groundSize;
            inst.transform.localPosition = new Vector3(0f, -top, 0f);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = GameLayers.Ground;

            var wall = string.IsNullOrEmpty(level.wallModel) || level.wallX == null ? null : ModelFor(level.wallModel);
            if (!wall) return;
            var walls = new GameObject("Walls").transform;
            walls.SetParent(arena, false);
            for (int i = 0; i < level.wallX.Length; i++)
            {
                var w = (GameObject)PrefabUtility.InstantiatePrefab(wall, arena.gameObject.scene);
                w.transform.SetParent(walls, false);
                w.transform.localScale = Vector3.one * level.wallLength[i] * 1.04f;
                w.transform.SetPositionAndRotation(new Vector3(level.wallX[i], 0f, level.wallZ[i]), Quaternion.Euler(0f, level.wallYaw[i], 0f));
            }
        }

        static Bounds LocalMeshBounds(Transform root)
        {
            var toLocal = root.worldToLocalMatrix;
            Bounds b = default;
            bool any = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var m = toLocal * mf.transform.localToWorldMatrix;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return any ? b : new Bounds(Vector3.up * .5f, Vector3.one);
        }

        static readonly Dictionary<string, GameObject> s_models = new Dictionary<string, GameObject>();

        /// <summary>The model or one of its colour variants (&lt;id&gt;_v1.. next to it), always the same for the same item.</summary>
        static GameObject PickVariant(string id, string itemId)
        {
            var main = ModelFor(id);
            if (!main) return null;
            var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(main)).Replace('\\', '/');
            var all = new List<GameObject> { main };
            for (int k = 1; k < 10; k++)
            {
                var v = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{id}_v{k}.prefab");
                if (!v) break;
                all.Add(v);
            }
            if (all.Count == 1) return main;
            uint h = 2166136261;
            foreach (var c in itemId) h = (h ^ c) * 16777619;
            return all[(int)(h % (uint)all.Count)];
        }

        static GameObject ModelFor(string id)
        {
            if (s_models.TryGetValue(id, out var cached) && cached) return cached;
            var path = Directory.GetDirectories("Assets/Art").Select(d => $"{d.Replace('\\', '/')}/Built/{id}/{id}.prefab").FirstOrDefault(File.Exists);
            var go = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
            s_models[id] = go;
            return go;
        }

        static float HeightFactor(string type)
        {
            switch (type)
            {
                case "Công trình": return 2f;
                case "Nhà": return 1.5f;
                case "Cây": return 1.4f;
                case "Người": return 1f;
                case "Xe": return .4f;
                default: return .7f;
            }
        }

        static Material LevelMaterial(int level) => SavedMaterial($"Level_{level}", LevelColours[Mathf.Clamp(level - 1, 0, LevelColours.Length - 1)]);

        static Material SavedMaterial(string name, Color color)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Hole/Master Shader"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_Color", color);
            mat.DisableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Transform FindArena(Scene scene)
        {
            foreach (var r in scene.GetRootGameObjects())
            {
                if (r.name == "Arena") return r.transform;
                var a = r.transform.Find("Arena");
                if (a) return a;
            }
            return null;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            EnsureFolder(Path.GetDirectoryName(folder).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
        }

        // ------------------------------------------------------------------ trying a level in the game

        /// <summary>Adds the imported level of Temp/generated_request.txt to the end of the level list and plays it on the next Play From Loading.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Register For Test From File")]
        static void RegisterForTest()
        {
            var p = File.ReadAllText(RequestFile).Trim().Split(' ');
            var folder = Directory.GetDirectories(DataRoot, $"map{int.Parse(p[0]):00}_*").First();
            var variant = Directory.GetDirectories(folder).First(d => Path.GetFileName(d).StartsWith(p[1]));
            var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(Path.Combine(variant, "unity_level.json")));
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var name = SceneNameOf(level);
            if (!db.Levels.Any(l => l.SceneName == name))
                db.Levels.Add(new LevelDef { DisplayName = level.theme, SceneName = name, Mode = LevelMode.Classic, TimeLimit = level.time, Bots = level.bots, BotSkill = level.skill, CoinReward = level.coins });
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            PlayerPrefs.SetString(LevelDesignerWindow.DevPlaySceneKey, name);
            PlayerPrefs.Save();
            Debug.Log($"[GeneratedLevels] registered {name} as level {db.Levels.Count}");
        }

        /// <summary>While playing: what the game counts as edible on this map, per object name, in Temp/generated_edibles.txt.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Dump Edibles")]
        static void DumpEdibles()
        {
            var gm = GameManager.Instance;
            if (!gm) { Debug.LogError("[GeneratedLevels] not playing"); return; }
            var sb = new StringBuilder();
            foreach (var g in gm.DebugHoles.Map.Edibles.Where(e => e).GroupBy(e => e.name + (e.IsBuilding ? " [building]" : "") + " under " + (e.transform.parent ? e.transform.parent.name : "-")).OrderByDescending(g => g.Count()))
                sb.AppendLine($"{g.Count()}\t{g.Key}");
            File.WriteAllText("Temp/generated_edibles.txt", sb.ToString());
        }

        /// <summary>Adds every imported level of variant A to the end of the list, for trying them all in one play session.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Register All For Test")]
        static void RegisterAllForTest()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var first = db.Levels.Count;
            foreach (var file in LevelFiles("A_Natural"))
            {
                var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(file));
                var name = SceneNameOf(level);
                if (!db.Levels.Any(l => l.SceneName == name))
                    db.Levels.Add(new LevelDef { DisplayName = level.theme, SceneName = name, Mode = LevelMode.Classic, TimeLimit = level.time, Bots = level.bots, BotSkill = level.skill, CoinReward = level.coins });
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            File.WriteAllText("Temp/generated_first_level.txt", first.ToString());
        }

        /// <summary>While playing: puts the player's hole at Temp/generated_teleport.txt ("x z"), e.g. at a reward zone.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Dump Movers")]
        static void DumpMovers()
        {
            var sb = new StringBuilder();
            foreach (var m in Object.FindObjectsByType<PathMover>(FindObjectsSortMode.None))
                sb.AppendLine($"{m.name} at {m.transform.position:F1} speed {m.CurrentSpeed:F1} blocked by {m.BlockedBy}");
            File.WriteAllText("Temp/movers.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Generated Levels/Teleport Player From File")]
        static void Teleport()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            var p = File.ReadAllText("Temp/generated_teleport.txt").Trim().Split(' ');
            var hole = gm.DebugHoles.Player;
            var at = new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), hole.Position.y, float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
            hole.transform.position = at;
            hole.GetComponent<Rigidbody>().position = at;
        }

        /// <summary>While playing: how many pieces of each object have been swallowed, in Temp/generated_eaten.txt.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Dump Eaten")]
        static void DumpEaten()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            var sb = new StringBuilder();
            foreach (var g in gm.DebugHoles.Map.Edibles.Where(e => e).GroupBy(e => System.Text.RegularExpressions.Regex.Replace(e.name, "_F\\d+$", "")))
                sb.AppendLine($"{g.Key}\t{g.Count(e => e.Current == Edible.State.Eaten)}\t{g.Count()}");
            File.WriteAllText("Temp/generated_eaten.txt", sb.ToString());
        }

        // ------------------------------------------------------------------ testing one generated map as the whole game

        const string LevelsBackup = "Library/levels_backup.json";

        [Serializable] class LevelList { public List<LevelDef> levels; }

        /// <summary>
        /// Hides every level and makes the variant-A Map 1 of DataRoot the only one (Level 1), with no unfinished match to
        /// resume. The full list is kept in Library/levels_backup.json; Restore All Levels puts it back.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Test Map 1 As The Only Level")]
        static void OnlyMap1() => OnlyMap("/map01_");

        /// <summary>The map whose folder name starts as in Temp/test_map.txt (e.g. map02) becomes the only level.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Test Map From File As The Only Level")]
        static void OnlyMapFromFile() => OnlyMap("/" + File.ReadAllText("Temp/test_map.txt").Trim());

        static void OnlyMap(string folder)
        {
            var file = LevelFiles("A_Natural").FirstOrDefault(f => f.Replace('\\', '/').Contains(folder));
            if (file == null) { Debug.LogError($"[GeneratedLevels] no layout for {folder} in " + DataRoot); return; }
            var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(file));
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            // Never overwrite a backup that already holds the full list.
            if (!File.Exists(LevelsBackup)) File.WriteAllText(LevelsBackup, JsonUtility.ToJson(new LevelList { levels = db.Levels }, true));
            db.Levels = new List<LevelDef> { new LevelDef { DisplayName = level.theme, SceneName = SceneNameOf(level), Mode = LevelMode.Classic, TimeLimit = level.time, Bots = level.bots, BotSkill = level.skill, CoinReward = level.coins } };
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
            Debug.Log($"[GeneratedLevels] {SceneNameOf(level)} is now the only level; the full list is in {LevelsBackup}");
        }

        [MenuItem("Tools/Hole Dev/Generated Levels/Restore All Levels")]
        static void RestoreAll()
        {
            if (!File.Exists(LevelsBackup)) { Debug.LogError("[GeneratedLevels] no backup at " + LevelsBackup); return; }
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            db.Levels = JsonUtility.FromJson<LevelList>(File.ReadAllText(LevelsBackup)).levels;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => !s.path.StartsWith(OutFolder + "/")).ToArray();
            AssetDatabase.SaveAssets();
            MatchSave.Delete();
            File.Delete(LevelsBackup);
            Debug.Log($"[GeneratedLevels] restored {db.Levels.Count} levels");
        }

        /// <summary>English names shown in the game for the generated maps (Map 1..10).</summary>
        static readonly string[] NewMapNames =
        {
            "Industrial Zone", "Beach Resort", "Volcano Island", "Mushroom Valley", "Zoo Park",
            "Airport", "Happy Farm", "Winter Town", "Fairytale Castle", "Amusement Park",
        };

        /// <summary>
        /// Levels 1-10 play the ten maps built from the user's models (L_Map1_A .. L_Map10_A), in map order. Each slot
        /// keeps its mode, timer, bots, bot skill and reward, so the difficulty curve stays as it was; levels 11+ are
        /// unchanged. A saved unfinished match is dropped (it belongs to the old map).
        /// </summary>
        [MenuItem("Tools/Hole Game/Levels/Use New Maps For Levels 1-10")]
        static void UseNewMapsForFirstTen()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var report = new StringBuilder();
            for (int i = 0; i < NewMapNames.Length; i++)
            {
                var scene = $"L_Map{i + 1}_A";
                if (!File.Exists($"{OutFolder}/{scene}.unity")) { report.AppendLine($"level {i + 1}: MISSING {scene}, left as it was"); continue; }
                while (db.Levels.Count <= i) db.Levels.Add(new LevelDef());
                var def = db.Levels[i];
                report.AppendLine($"level {i + 1}: {def.DisplayName} ({def.SceneName}) -> {NewMapNames[i]} ({scene})");
                def.DisplayName = NewMapNames[i];
                def.SceneName = scene;
                def.FreeRoam = false;
                def.Night = false;
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
            File.WriteAllText("Temp/levels_new_maps.txt", report.ToString());
            Debug.Log("[GeneratedLevels] new maps for levels 1-10: " + report);
        }

        /// <summary>Takes every generated level off the list again.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Unregister All")]
        static void Unregister()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            int removed = db.Levels.RemoveAll(l => GameSetup.FindScenePath(l.SceneName)?.StartsWith(OutFolder + "/") == true);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => !s.path.StartsWith(OutFolder + "/")).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[GeneratedLevels] removed {removed} generated levels from the list");
        }
    }
}
