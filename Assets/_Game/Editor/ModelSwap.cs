using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Swaps the ripped map props for another model set (Kenney CC0 in Assets/Art/Kenney, Neon Toytown in
    /// Assets/Art/NeonToytown). Works on a copy of each map scene (&lt;map&gt;_&lt;Theme&gt;.unity next to the original),
    /// points the level at the copy and swaps the original out of Build Settings; "Restore" undoes both.
    /// Each swapped object keeps its GameObject, Rigidbody and place in the map: only the visuals are replaced
    /// (fitted to the old footprint) and the colliders are rebuilt around the new mesh.
    /// </summary>
    public static class ModelSwap
    {
        const string LevelsPath = "Assets/_Game/Data/Levels.asset";

        class Rule
        {
            public string[] Prefixes = new string[0];
            /// <summary>Name keywords: "bus" matches the token bus/buses, "fire+truck" needs both tokens.</summary>
            public string[] Keys = new string[0];
            public string[] Models;    // paths under the theme root, without .fbx
            public bool Stretch;       // fit each axis (hedges, fences) instead of a uniform scale
            public bool Building;      // swallow the floors/roof stacked on it and replace the whole stack
            public bool FitHeight;     // scale to the old height (poles, trees: their footprint is an arm or a canopy)
            public float Scale = 1f;   // extra factor on top of the fit (chunky sets read bigger than the ripped props)
            public bool Character;     // rigged/VAT person: drop the whole old hierarchy, use the auto-rigged figure (ToyRig)
            public float MinSize;      // footprint the object needs for this rule (a "Building_Sign" is not a building)
            /// <summary>Building families: one family per city block (BlockSize), so a block reads as one kind of street.</summary>
            public string[][] Blocks;
        }

        const float BlockSize = 30f;
        /// <summary>Floors of a stacked building (the slicer used to stop at 7; a module stack is cheap to go one higher).</summary>
        const int MinStack = 2, MaxStack = 8;

        static Rule R(string prefix, params string[] models) => new Rule { Prefixes = prefix.Split('|'), Models = models };
        static Rule H(string prefix, params string[] models) => new Rule { Prefixes = prefix.Split('|'), Models = models, FitHeight = true };
        static Rule K(string keys, params string[] models) => new Rule { Keys = keys.Split('|'), Models = models };
        static Rule KH(string keys, params string[] models) => new Rule { Keys = keys.Split('|'), Models = models, FitHeight = true };

        /// <summary>Lower-case words of a name: City_Props_S_TrafficLIght -> city, props, s, traffic, light.</summary>
        static HashSet<string> Tokens(string name) => new HashSet<string>(
            System.Text.RegularExpressions.Regex.Split(name, @"[^A-Za-z]+|(?<=[a-z])(?=[A-Z])")
                .Where(t => t.Length > 0).Select(t => t.ToLowerInvariant()));

        static bool HasToken(HashSet<string> tokens, string key) => tokens.Contains(key) || tokens.Contains(key + "s") || tokens.Contains(key + "es");

        static bool Matches(Rule rule, string baseName, HashSet<string> tokens, float size) =>
            size >= rule.MinSize &&
            (rule.Prefixes.Any(p => baseName.StartsWith(p)) || rule.Keys.Any(k => k.Split('+').All(part => HasToken(tokens, part))));

        /// <summary>Footprint size: average of the long and short side.</summary>
        static float Footprint(Bounds b) => (Mathf.Max(b.size.x, b.size.z) + Mathf.Min(b.size.x, b.size.z)) * 0.5f;

        class Theme
        {
            public string Name;
            public string Root;
            public Rule[] Rules;
            /// <summary>Colour overrides by converted material name (keeps foliage in the map's palette).</summary>
            public Dictionary<string, Color> ColorOverrides = new Dictionary<string, Color>();
            /// <summary>Tint buildings by the colour in the ripped name (for grey sets).</summary>
            public bool TintBuildings;
            /// <summary>Albedo saved next to each model (model_albedo.png) instead of the FBX material's texture.</summary>
            public bool AlbedoBesideModel;
            /// <summary>Use the low-poly meshes from NeonOptimizeMeshes instead of the FBX ones.</summary>
            public bool UseOptimized;
            /// <summary>Level 1 lets holes roam the whole map (sea included) while it uses this copy.</summary>
            public bool FreeRoam;
            /// <summary>Name keywords of objects deleted outright (map boundary walls when holes may roam freely).</summary>
            public string[] RemoveKeys = new string[0];
            /// <summary>Copies of a model closer than this to a kept one are deleted after the swap.</summary>
            public Dictionary<string, float> Spacing = new Dictionary<string, float>();
            /// <summary>Props that would be scaled below this to fit their original are deleted instead (0 = keep all).</summary>
            public float MinPropScale;
            /// <summary>Tall models built from one floor module stacked to the old height (model -> floor module).</summary>
            public Dictionary<string, string> Stacks = new Dictionary<string, string>();
            /// <summary>Anything no rule names is replaced by footprint size: first entry whose MaxSize is above it.</summary>
            public (float MaxSize, Rule Rule)[] SizeFallback;
            public string MaterialDir => Root + "/Materials";
        }

        static readonly Theme Kenney = new Theme
        {
            Name = "Kenney",
            Root = "Assets/Art/Kenney",
            TintBuildings = true,
            Rules = new[]
            {
                R("City_Vehicles_Police", "car-kit/police"),
                R("City_Vehicles_Taxi", "car-kit/taxi"),
                R("City_Vehicles_Van", "car-kit/van", "car-kit/delivery"),
                R("City_Vehicles_Car", "car-kit/sedan", "car-kit/sedan-sports", "car-kit/hatchback-sports", "car-kit/suv"),
                R("City_Props_S_Box", "furniture-kit/cardboardBoxClosed", "furniture-kit/cardboardBoxOpen"),
                R("City_Props_S_Bench", "furniture-kit/bench", "furniture-kit/benchCushion"),
                H("City_Vegetation_S_PottedPlant", "furniture-kit/pottedPlant", "furniture-kit/plantSmall1", "furniture-kit/plantSmall2"),
                R("Park_Vegetation_S_Bush", "nature-kit/plant_bush", "nature-kit/plant_bushDetailed", "nature-kit/plant_bushLarge"),
                // Hedges stay original: stretched Kenney bushes read as crystal spikes.
                H("Park_Props_S_StreetLight|City_Props_S_LightPost", "city-kit-roads/light-curved", "city-kit-roads/light-square"),
                R("City_Props_S_Foldable_Chair", "furniture-kit/chair", "furniture-kit/chairRounded"),
                R("Park_Vegetation_S_FlowerOrange", "nature-kit/flower_redA", "nature-kit/flower_yellowA", "nature-kit/flower_purpleA"),
                new Rule { Prefixes = new[] { "Park_Props_S_Fence" }, Models = new[] { "nature-kit/fence_simple", "nature-kit/fence_planks" }, Stretch = true },
                H("Park_Vegetation_S_Tree", "nature-kit/tree_default", "nature-kit/tree_oak", "nature-kit/tree_detailed", "nature-kit/tree_fat"),
                R("City_Props_S_Cone", "city-kit-roads/construction-cone"),
                R("City_Props_S_Dumpster", "city-kit-roads/dumpster"),
                R("City_Props_S_Bin", "furniture-kit/trashcan"),
                H("Beach_Props_S_Umbrella", "city-kit-commercial/detail-parasol-a", "city-kit-commercial/detail-parasol-b"),
                R("Park_Prop_S_PicnicTable", "furniture-kit/table"),
                H("City_Props_S_TrafficSign", "city-kit-roads/road-sign-warning"),
                R("City_SmallAssets_Pebbles", "nature-kit/rock_smallA", "nature-kit/rock_smallB", "nature-kit/rock_smallC"),
                new Rule
                {
                    Prefixes = new[] { "city_appartments_M_base" }, Building = true,
                    Models = new[] { "city-kit-commercial/building-a", "city-kit-commercial/building-b", "city-kit-commercial/building-c", "city-kit-commercial/building-d",
                                     "city-kit-commercial/building-e", "city-kit-commercial/building-f", "city-kit-commercial/building-g", "city-kit-commercial/building-h" },
                },
            },
            // Kenney's teal greens clash with the lime ground of the ripped maps: pull foliage to the map's palette.
            ColorOverrides = new Dictionary<string, Color>
            {
                { "nature-kit_leafsGreen", new Color(0.36f, 0.76f, 0.24f) },
                { "nature-kit_grass", new Color(0.45f, 0.82f, 0.28f) },
                { "furniture-kit_plant", new Color(0.36f, 0.76f, 0.24f) },
            },
        };

        static readonly string[] NeonBuildings =
            { "Buildings/apartment/apartment", "Buildings/office/office", "Buildings/house/house", "Buildings/cafe/cafe", "Buildings/shop/shop" };
        /// <summary>
        /// One kind of building per block (BlockSize): low houses, apartment towers, a high street of shops and
        /// cafes, or offices. Towers are the commonest, as in the original city maps.
        /// </summary>
        static readonly string[][] NeonBlocks =
        {
            new[] { "Buildings/house/house" },
            new[] { "Buildings/apartment/apartment" },
            new[] { "Buildings/apartment/apartment" },
            new[] { "Buildings/shop/shop", "Buildings/cafe/cafe" },
            new[] { "Buildings/office/office" },
        };
        /// <summary>Minimum distance between two copies of a prop: the ripped maps line every kerb with posts and lamps.</summary>
        static readonly Dictionary<string, float> NeonSpacing = new Dictionary<string, float>
        {
            { "Props/street_lamp/street_lamp", 10f },
            { "Props/hydrant/hydrant", 15f },
            { "Props/cone_barrier/cone_barrier", 12f },
            { "Props/trash_can/trash_can", 8f },
            { "Nature/flower_planter/flower_planter", 6f },
            { "Nature/bush/bush", 3f },
            { "Nature/oak_tree/oak_tree", 4f },
            { "Nature/pine_tree/pine_tree", 4f },
        };

        /// <summary>
        /// Neon Toytown: 24 clay-toy models, one albedo each. Every old model goes, in every map: props are matched by
        /// the words in their names (survey of all 22 maps: 16.5k objects, 1765 kinds), people become the boy /
        /// police officer figures, building stacks become one building, the rest is replaced by size and the
        /// boundary walls are removed.
        /// </summary>
        static readonly Theme Neon = new Theme
        {
            Name = "Neon",
            Root = "Assets/Art/NeonToytown",
            AlbedoBesideModel = true,
            UseOptimized = true,
            FreeRoam = true,
            // Coins and gems of the original (lines of them across the roads) would come back as rows of hydrants and cones.
            RemoveKeys = new[] { "boundarie", "boundary", "coin", "gem" },
            Spacing = NeonSpacing,
            MinPropScale = 0.55f,
            Stacks = new Dictionary<string, string>
            {
                { "Buildings/apartment/apartment", "Buildings/apartment_floor/apartment_floor" },
                { "Buildings/office/office", "Buildings/office_floor/office_floor" },
            },
            SizeFallback = new[]
            {
                (1.0f, R("*", "Props/hydrant/hydrant", "Props/trash_can/trash_can", "Props/cone_barrier/cone_barrier")),
                (2.5f, R("*", "Props/bench/bench", "Nature/bush/bush", "Nature/flower_planter/flower_planter", "Props/hotdog_cart/hotdog_cart")),
                (6f, R("*", "Nature/oak_tree/oak_tree", "Nature/pine_tree/pine_tree", "Nature/bush/bush")),
                (float.MaxValue, new Rule { Prefixes = new[] { "*" }, Models = new[] { "Buildings/shop/shop", "Buildings/cafe/cafe", "Buildings/house/house" }, Blocks = NeonBlocks, Building = true }),
            },
            Rules = new[]
            {
                // People first (their names also say "police").
                new Rule { Keys = new[] { "character+police", "character+cop" }, Models = new[] { "Characters/police_officer/police_officer" }, FitHeight = true, Character = true },
                new Rule { Prefixes = new[] { "Character_" }, Models = new[] { "Characters/boy/boy" }, FitHeight = true, Character = true },
                new Rule { Keys = new[] { "gas+station", "petrol", "fuel" }, Models = new[] { "Buildings/gas_station/gas_station" }, Building = true, MinSize = 4f },
                new Rule { Keys = new[] { "appartment", "apartment", "building", "skycraper", "skyscraper", "hospital", "market", "shop", "cafe", "hall", "bld", "house", "office", "restaurant+building" }, Models = NeonBuildings, Blocks = NeonBlocks, Building = true, MinSize = 4f },
                K("fire+truck|firetruck", "Vehicles/fire_truck/fire_truck"),
                K("bus", "Vehicles/bus/bus"),
                K("taxi", "Vehicles/taxi/taxi"),
                K("police|ambulance", "Vehicles/police/police", "Vehicles/van/van"),
                K("van|truck|pickup|delivery", "Vehicles/van/van"),
                K("car|vehicle|sedan|suv", "Vehicles/sedan/sedan", "Vehicles/taxi/taxi"),
                KH("tree|palm|pine", "Nature/oak_tree/oak_tree", "Nature/pine_tree/pine_tree"),
                K("hedge|bush|shrub", "Nature/bush/bush"),
                K("flower|flowery|plant|potted|pot|vine", "Nature/flower_planter/flower_planter"),
                new Rule { Keys = new[] { "light", "lamp", "lightpost", "streetlight", "traffic" }, Models = new[] { "Props/street_lamp/street_lamp" }, FitHeight = true, Scale = 0.7f },
                K("bench|chair|table|picnic|seat|sofa", "Props/bench/bench"),
                K("garbage|bag|bin|trash|dumpster|rubbish|can|barrel|bucket|basket|crate|box", "Props/trash_can/trash_can"),
                K("cone|barrier|fence|sign|billboard|construction|banner|parking", "Props/cone_barrier/cone_barrier"),
                K("pole|hydrant|meter|sewer|electric|mailbox|mail|pillar", "Props/hydrant/hydrant"),
                K("hotdog|cart|stand|food|umbrella|cabin|vending|machine|phone|kiosk", "Props/hotdog_cart/hotdog_cart"),
            },
        };

        static Theme s_theme;
        static readonly Dictionary<Material, Material> s_converted = new Dictionary<Material, Material>();

        [MenuItem("Tools/Hole Game/Model Test/Build Level 1 With Kenney Models")]
        public static void BuildKenney() => Build(Kenney, 0);

        [MenuItem("Tools/Hole Game/Model Test/Build Level 1 With Neon Models")]
        public static void BuildNeon()
        {
            PrepareNeon();
            Build(Neon, 0);
        }

        [MenuItem("Tools/Hole Game/Model Test/Build ALL Levels With Neon Models")]
        public static void BuildNeonAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Neon] Stop play mode first."); return; }
            PrepareNeon();
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            var report = new List<string>();
            for (int i = 0; i < db.Levels.Count; i++)
            {
                EditorUtility.DisplayProgressBar("Neon", $"Level {i + 1}: {db.Levels[i].SceneName}", i / (float)db.Levels.Count);
                try { report.Add($"L{i + 1} " + Build(Neon, i)); }
                finally { EditorUtility.ClearProgressBar(); }
            }
            PruneBuildScenes();
            File.WriteAllText("Temp/neon_all.txt", string.Join("\n", report));
            Debug.Log("[Neon] all levels done -> Temp/neon_all.txt");
        }

        [MenuItem("Tools/Hole Game/Model Test/Restore ALL Levels Original")]
        public static void RestoreAll()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            for (int i = 0; i < db.Levels.Count; i++) Restore(i);
        }

        /// <summary>Build Settings keep the game scene and the maps the levels use; test copies and replaced maps go.</summary>
        [MenuItem("Tools/Hole Game/Model Test/Prune Unused Maps From Build")]
        public static void PruneBuildScenes()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            var used = new HashSet<string>(db.Levels.Select(l => l.SceneName));
            var all = EditorBuildSettings.scenes;
            var kept = all.Where((s, i) => i == 0 || used.Contains(Path.GetFileNameWithoutExtension(s.path))).ToArray();
            EditorBuildSettings.scenes = kept;
            AssetDatabase.SaveAssets();
            Debug.Log($"[ModelSwap] build scenes: {kept.Length} kept, removed {string.Join(", ", all.Except(kept).Select(s => Path.GetFileNameWithoutExtension(s.path)))}");
        }

        static void PrepareNeon()
        {
            NeonImportSettings.Apply();
            if (!AssetDatabase.IsValidFolder(NeonImportSettings.Root + "/Optimized")) NeonOptimizeMeshes.Build();
            else NeonOptimizeMeshes.BuildMissing();
            AssignSeaWall();
        }

        /// <summary>The sea wall is placed along the coast at runtime (WaterShore): hand its low-poly mesh and material to GameArt.</summary>
        [MenuItem("Tools/Hole Game/Model Test/Assign Neon Sea Wall")]
        public static void AssignSeaWall()
        {
            const string model = "Props/seawall/seawall";
            s_theme = Neon;
            var art = Resources.Load<GameArt>("GameArt");
            if (!art) { Debug.LogError("[Neon] Resources/GameArt missing"); return; }
            art.SeaWallMesh = NeonOptimizeMeshes.For(Path.GetFileName(model), 0, 1);
            if (!art.SeaWallMesh) Debug.LogError("[Neon] no low-poly sea wall mesh (Optimize New Neon Meshes)");
            art.SeaWallMaterial = AlbedoMaterial(model);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            NeonAutoRig.Build();
        }

        /// <summary>The level's original map scene (the one without a _Theme suffix), searched by name.</summary>
        static string OriginalScenePath(string sceneName)
        {
            foreach (var suffix in new[] { "_" + Neon.Name, "_" + Kenney.Name })
                if (sceneName.EndsWith(suffix)) sceneName = sceneName.Substring(0, sceneName.Length - suffix.Length);
            return AssetDatabase.FindAssets("t:Scene " + sceneName).Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == sceneName);
        }

        internal static string BuildNeonLevel(int levelIndex) { PrepareNeon(); return Build(Neon, levelIndex); }

        static string Build(Theme theme, int levelIndex)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"[{theme.Name}] Stop play mode first."); return "play mode"; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "cancelled";
            s_theme = theme;

            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            string source = OriginalScenePath(db.Levels[levelIndex].SceneName);
            if (source == null) { Debug.LogError($"[{theme.Name}] no original scene for level {levelIndex + 1} ({db.Levels[levelIndex].SceneName})"); return "missing scene"; }
            // Same folder as the original: hand-made levels are recognised by their path (_Game/Levels).
            string testScene = $"{Path.GetDirectoryName(source).Replace('\\', '/')}/{Path.GetFileNameWithoutExtension(source)}_{theme.Name}.unity";

            AssetDatabase.DeleteAsset(testScene);
            if (!AssetDatabase.CopyAsset(source, testScene)) { Debug.LogError($"[{theme.Name}] Cannot copy " + source); return "copy failed"; }
            s_converted.Clear();
            s_placed.Clear();
            s_tinted.Clear();
            s_albedo.Clear();
            if (!AssetDatabase.IsValidFolder(theme.MaterialDir)) AssetDatabase.CreateFolder(theme.Root, "Materials");

            var scene = EditorSceneManager.OpenScene(testScene, OpenSceneMode.Additive);
            // Lowest first, so a building base is swapped (and swallows its floors) before the floors come up.
            var bodies = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Rigidbody>(true))
                .OrderBy(rb => { var rs = OwnRenderers(rb.transform); return rs.Count > 0 ? WorldBounds(rs).min.y : float.MaxValue; })
                .ToList();
            var removed = new HashSet<Rigidbody>();
            var counts = new Dictionary<string, int>();
            int skipped = 0, deleted = 0;
            foreach (var rb in bodies)
            {
                if (!rb || removed.Contains(rb)) continue;
                string baseName = BaseName(rb.name);
                var tokens = Tokens(baseName);
                if (theme.RemoveKeys.Any(k => HasToken(tokens, k)))
                {
                    removed.Add(rb);
                    Object.DestroyImmediate(rb.gameObject);
                    deleted++;
                    continue;
                }
                var own = OwnRenderers(rb.transform);
                float metric = own.Count > 0 ? Footprint(WorldBounds(own)) : 0f;
                var rule = theme.Rules.FirstOrDefault(r => Matches(r, baseName, tokens, metric));
                string key = rule == null ? null : (rule.Keys.Length > 0 ? rule.Keys[0] : rule.Prefixes[0]);
                if (rule == null && theme.SizeFallback != null && own.Count > 0)
                {
                    rule = theme.SizeFallback.First(f => metric < f.MaxSize).Rule;
                    key = "by size: " + baseName;
                }
                if (rule == null) { skipped++; continue; }
                if (Swap(rb, rule, bodies, removed))
                    counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
            }
            int thinned = Thin(theme);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.SaveAssets();

            PointLevel(levelIndex, testScene, source, theme.FreeRoam);
            string summary = $"{testScene}: swapped {counts.Values.Sum()} objects, removed {removed.Count - deleted} stacked building pieces, deleted {deleted}, thinned {thinned}, left {skipped} as they were.";
            Debug.Log($"[{theme.Name}] {summary} ({string.Join(", ", counts.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value))}) Level {levelIndex + 1} now uses the {theme.Name} copy.");
            return summary;
        }

        [MenuItem("Tools/Hole Game/Model Test/Restore Level 1 Original")]
        public static void Restore() => Restore(0);

        static void Restore(int levelIndex)
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            string current = AssetDatabase.FindAssets("t:Scene " + db.Levels[levelIndex].SceneName).Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == db.Levels[levelIndex].SceneName);
            string source = OriginalScenePath(db.Levels[levelIndex].SceneName);
            if (source == null) return;
            PointLevel(levelIndex, source, current != source ? current : null, false);
            Debug.Log($"[ModelSwap] Level {levelIndex + 1} uses the original map again ({source}).");
        }

        /// <summary>Points the level at the scene, puts it in Build Settings and takes the replaced one out (it still exists in the project).</summary>
        static void PointLevel(int levelIndex, string path, string replaced, bool freeRoam)
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            db.Levels[levelIndex].SceneName = Path.GetFileNameWithoutExtension(path);
            db.Levels[levelIndex].FreeRoam = freeRoam;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            // The map is loaded by name, so it must be in the build; the replaced map (and its old models) no longer.
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != replaced).ToList();
            if (scenes.All(s => s.path != path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static string BaseName(string name)
        {
            int i = name.IndexOf(" (");
            return i > 0 ? name.Substring(0, i) : name;
        }

        static bool Swap(Rigidbody rb, Rule rule, List<Rigidbody> all, HashSet<Rigidbody> removed)
        {
            var t = rb.transform;
            var oldRenderers = OwnRenderers(t);
            if (oldRenderers.Count == 0) return false;
            var old = LocalBounds(t, oldRenderers);

            if (rule.Building)
            {
                // Floors and roof stacked on this base become part of the one new building.
                var foot = WorldBounds(oldRenderers);
                foreach (var other in all)
                {
                    if (!other || other == rb || removed.Contains(other)) continue;
                    var parts = OwnRenderers(other.transform);
                    if (parts.Count == 0) continue;
                    // Floors and roofs, not the small props standing on them (those stay; the map hides any left floating).
                    if (Footprint(WorldBounds(parts)) < Footprint(foot) * 0.4f) continue;
                    var c = WorldBounds(parts).center;
                    // Anything standing on it (floors, roof, roof props), not its neighbours on the ground.
                    if (c.x < foot.min.x || c.x > foot.max.x || c.z < foot.min.z || c.z > foot.max.z || c.y < foot.min.y + 0.5f) continue;
                    old.Encapsulate(LocalBounds(t, parts));
                    removed.Add(other);
                    Object.DestroyImmediate(other.gameObject);
                }
            }

            foreach (var r in oldRenderers)
            {
                var mf = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (mf) Object.DestroyImmediate(mf);
            }
            foreach (var c in OwnComponents<Collider>(t)) Object.DestroyImmediate(c);
            foreach (var a in OwnComponents<Animator>(t)) Object.DestroyImmediate(a);
            foreach (var a in OwnComponents<Animation>(t)) Object.DestroyImmediate(a);   // legacy clips (ducks) on a mesh that is gone
            if (rule.Character)
                // Armature, mesh holders, accessories: nothing of the old person is needed any more.
                for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject);

            var models = rule.Models;
            if (rule.Blocks != null)
            {
                var block = new Vector3(Mathf.Floor(t.position.x / BlockSize), 0f, Mathf.Floor(t.position.z / BlockSize));
                int b = rule.Blocks.Length;
                models = rule.Blocks[(Hash(block * 10f) % b + b) % b];
            }
            int n = models.Length;
            string model = models[(Hash(t.position) % n + n) % n];
            bool stacked = s_theme.Stacks.TryGetValue(model, out var floorModel);
            if (stacked) model = floorModel;
            // People use the auto-rigged skinned prefab when there is one (NeonAutoRig).
            var prefab = rule.Character && s_theme.UseOptimized ? AssetDatabase.LoadAssetAtPath<GameObject>(NeonAutoRig.PrefabPath(Path.GetFileName(model))) : null;
            if (!prefab) prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{s_theme.Root}/{model}.fbx");
            if (!prefab) { Debug.LogError($"[{s_theme.Name}] Missing model " + model); return false; }
            GameObject Spawn()
            {
                if (!s_theme.UseOptimized) return (GameObject)PrefabUtility.InstantiatePrefab(prefab, t.gameObject.scene);
                // Plain copy (not a prefab link) so the low-poly meshes can replace the FBX ones.
                var copy = Object.Instantiate(prefab);
                var filters = copy.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    var low = NeonOptimizeMeshes.For(Path.GetFileName(model), i, filters.Length);
                    if (low) filters[i].sharedMesh = low;
                }
                return copy;
            }
            GameObject go;
            if (stacked)
            {
                // One floor module repeated up to the old height, each floor turned a random quarter so the
                // stack does not read as one window pattern copied. The slicer makes every floor its own edible.
                var module = prefab.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh.bounds).First();
                float fit = Mathf.Min(old.size.x, old.size.z) / Mathf.Max(module.size.x, module.size.z) * rule.Scale;
                int floors = Mathf.Clamp(Mathf.RoundToInt(old.size.y / (module.size.y * fit)), MinStack, MaxStack);
                go = new GameObject();
                for (int k = 0; k < floors; k++)
                {
                    var floor = Spawn();
                    floor.name = "Floor" + k;
                    floor.transform.SetParent(go.transform, false);
                    floor.transform.localPosition = new Vector3(0f, module.size.y * k - module.min.y, 0f);
                    floor.transform.localRotation = Quaternion.Euler(0f, 90f * (((Hash(t.position + Vector3.up * k) >> 4) % 4 + 4) % 4), 0f);
                }
            }
            else go = Spawn();
            go.name = s_theme.Name + "_" + Path.GetFileName(model);
            go.transform.SetParent(t, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var newRenderers = go.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToList();
            var tint = rule.Building && s_theme.TintBuildings ? BuildingTint(baseNameOf: BaseName(rb.name)) : (Color?)null;
            foreach (var r in newRenderers)
            {
                var mats = r.sharedMaterials;
                if (mats.Length == 0) mats = new Material[1];
                r.sharedMaterials = mats.Select(m => Tinted(Convert(m, model), tint)).ToArray();
            }

            // Line the long side up with the old object's (both sets face +Z, the ripped ones vary).
            var nb = LocalBounds(t, newRenderers);
            bool rotated = false;
            if (Elongated(old) && Elongated(nb) && (old.size.x > old.size.z) != (nb.size.x > nb.size.z))
            {
                go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                rotated = true;
                nb = LocalBounds(t, newRenderers);
            }

            Vector3 scale;
            if (rule.Stretch)
            {
                var s = new Vector3(old.size.x / nb.size.x, old.size.y / nb.size.y, old.size.z / nb.size.z);
                scale = rotated ? new Vector3(s.z, s.y, s.x) : s;   // localScale is in the model's own (rotated) axes
            }
            else
            {
                float u = rule.FitHeight ? old.size.y / nb.size.y : Mathf.Min(old.size.x / nb.size.x, old.size.z / nb.size.z);
                // A squat model fitted to a wide plot would tower over the street: never taller than the old stack.
                // (A floor stack already has the old height, give or take half a floor.)
                if (rule.Building && !stacked) u = Mathf.Min(u, old.size.y / nb.size.y);
                scale = Vector3.one * (u * rule.Scale);
            }
            go.transform.localScale = scale;
            nb = LocalBounds(t, newRenderers);
            go.transform.localPosition += new Vector3(old.center.x - nb.center.x, old.min.y - nb.min.y, old.center.z - nb.center.z);
            nb = LocalBounds(t, newRenderers);

            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = nb.center;
            box.size = Vector3.Max(nb.size, Vector3.one * 0.1f);
            s_placed.Add((t, model));
            return true;
        }

        static readonly List<(Transform T, string Model)> s_placed = new List<(Transform, string)>();

        /// <summary>
        /// Deletes props standing closer than the theme's spacing to a kept copy of the same model (kerbs of lamps and
        /// posts), and props shrunk below MinPropScale to fit a tiny original (a chair as a doll-size bench).
        /// </summary>
        static int Thin(Theme theme)
        {
            int thinned = 0;
            if (theme.MinPropScale > 0f)
                foreach (var p in s_placed.ToList())
                {
                    if (!p.T || !(p.Model.StartsWith("Props/") || p.Model.StartsWith("Nature/"))) continue;
                    var model = p.T.Find(theme.Name + "_" + Path.GetFileName(p.Model));
                    if (!model || model.localScale.x >= theme.MinPropScale) continue;
                    Object.DestroyImmediate(p.T.gameObject);
                    thinned++;
                }
            foreach (var group in s_placed.Where(p => p.T && theme.Spacing.ContainsKey(p.Model)).GroupBy(p => p.Model))
            {
                float min = theme.Spacing[group.Key];
                var kept = new List<Vector3>();
                foreach (var p in group.Where(p => p.T).ToList().OrderBy(p => p.T.position.x).ThenBy(p => p.T.position.z))
                {
                    if (!p.T) continue;   // went with a thinned parent
                    var pos = p.T.position;
                    if (kept.Any(k => (k.x - pos.x) * (k.x - pos.x) + (k.z - pos.z) * (k.z - pos.z) < min * min))
                    {
                        Object.DestroyImmediate(p.T.gameObject);
                        thinned++;
                    }
                    else kept.Add(pos);
                }
            }
            return thinned;
        }

        /// <summary>The ripped apartments are colour-coded by name (red/purple/blue/yellow): keep that colour on grey buildings.</summary>
        static Color? BuildingTint(string baseNameOf)
        {
            if (baseNameOf.EndsWith("_red")) return new Color(1f, 0.62f, 0.58f);
            if (baseNameOf.EndsWith("_purple")) return new Color(0.82f, 0.68f, 1f);
            if (baseNameOf.EndsWith("_blue")) return new Color(0.62f, 0.78f, 1f);
            if (baseNameOf.EndsWith("_yellow")) return new Color(1f, 0.88f, 0.55f);
            return null;
        }

        static readonly Dictionary<(Material, Color), Material> s_tinted = new Dictionary<(Material, Color), Material>();

        static Material Tinted(Material mat, Color? tint)
        {
            if (!mat || !tint.HasValue) return mat;
            var key = (mat, tint.Value);
            if (s_tinted.TryGetValue(key, out var done)) return done;
            string path = $"{s_theme.MaterialDir}/{mat.name}_tint{ColorUtility.ToHtmlStringRGB(tint.Value)}.mat";
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!copy) { copy = new Material(mat); AssetDatabase.CreateAsset(copy, path); }
            else copy.CopyPropertiesFromMaterial(mat);
            copy.SetColor("_Color", mat.GetColor("_Color") * tint.Value);
            EditorUtility.SetDirty(copy);
            s_tinted[key] = copy;
            return copy;
        }

        static bool Elongated(Bounds b) => Mathf.Max(b.size.x, b.size.z) > 1.25f * Mathf.Min(b.size.x, b.size.z);

        static int Hash(Vector3 p) => Mathf.RoundToInt(p.x * 7.13f) * 73856093 ^ Mathf.RoundToInt(p.z * 5.71f) * 19349663;

        /// <summary>Components on t and its children that belong to t's rigidbody (not to a nested edible).</summary>
        static List<T> OwnComponents<T>(Transform t) where T : Component
        {
            var rb = t.GetComponent<Rigidbody>();
            return t.GetComponentsInChildren<T>(true).Where(c => c.GetComponentInParent<Rigidbody>(true) == rb).ToList();
        }

        /// <summary>Mesh and skinned renderers that belong to t's rigidbody.</summary>
        static List<Renderer> OwnRenderers(Transform t) =>
            OwnComponents<Renderer>(t).Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToList();

        static Bounds WorldBounds(List<Renderer> rs)
        {
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Mesh bounds in t's local space (tighter than world AABBs for rotated objects).</summary>
        static Bounds LocalBounds(Transform t, List<Renderer> rs)
        {
            bool init = false;
            var b = new Bounds();
            var toLocal = t.worldToLocalMatrix;
            foreach (var r in rs)
            {
                if (!r) continue;
                Bounds mb;
                Matrix4x4 m;
                var mf = r.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh) { mb = mf.sharedMesh.bounds; m = toLocal * r.transform.localToWorldMatrix; }
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh) { mb = smr.sharedMesh.bounds; m = toLocal * r.transform.localToWorldMatrix; }   // bind pose
                else continue;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(corner);
                    if (!init) { b = new Bounds(p, Vector3.zero); init = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>The imported material as a Hole/Master Shader material (shadows, occluder fade, toon shading like the rest of the map).</summary>
        static Material Convert(Material src, string model)
        {
            if (s_theme.AlbedoBesideModel) return AlbedoMaterial(model);
            if (!src) return src;
            if (s_converted.TryGetValue(src, out var done)) return done;
            string pack = model.Split('/')[0];
            string path = $"{s_theme.MaterialDir}/{pack}_{src.name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Hole/Master Shader"));
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = src.mainTexture ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{s_theme.Root}/{pack}/Textures/colormap.png");
            var color = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.color : Color.white;
            color.a = 1f;
            if (s_theme.ColorOverrides.TryGetValue(Path.GetFileNameWithoutExtension(path), out var tint)) color = tint;
            mat.SetColor("_Color", tex ? Color.white : color);
            if (tex)
            {
                mat.SetTexture("_MainTex", tex);
                mat.EnableKeyword("_MS_USE_TEXTURE");
            }
            else mat.DisableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            s_converted[src] = mat;
            return mat;
        }

        static readonly Dictionary<string, Material> s_albedo = new Dictionary<string, Material>();

        /// <summary>One Master Shader material per model, textured with the albedo saved next to its FBX.</summary>
        static Material AlbedoMaterial(string model)
        {
            if (s_albedo.TryGetValue(model, out var done) && done) return done;
            string path = $"{s_theme.MaterialDir}/{Path.GetFileName(model)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Hole/Master Shader"));
                AssetDatabase.CreateAsset(mat, path);
            }
            // Models rebuilt by NeonBakeMeshes have UVs for their own texture only.
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(NeonOptimizeMeshes.BakedTexturePath(Path.GetFileName(model)) ?? $"{s_theme.Root}/{model}_albedo.png");
            if (!tex) Debug.LogError($"[{s_theme.Name}] Missing albedo for {model}");
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", tex);
            if (tex) mat.EnableKeyword("_MS_USE_TEXTURE"); else mat.DisableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            s_albedo[model] = mat;
            return mat;
        }
    }
}
