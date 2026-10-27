using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Test swap of the ripped Level 1 props for Kenney CC0 models (Assets/Art/Kenney).
    /// Works on a copy of the map scene and points Level 1 at the copy; "Restore" points it back.
    /// Each swapped object keeps its GameObject, Rigidbody and place in the map: only the visuals are replaced
    /// (fitted to the old footprint) and the colliders are rebuilt around the new mesh.
    /// Characters (VAT animated) and props without a Kenney counterpart are left as they are.
    /// </summary>
    public static class KenneySwap
    {
        const string SourceScene = "Assets/Scenes/Maps/S_Diego_City001.unity";
        const string TestScene = "Assets/Scenes/Maps/S_Diego_City001_Kenney.unity";
        const string KenneyRoot = "Assets/Art/Kenney";
        const string MaterialDir = KenneyRoot + "/Materials";
        const string LevelsPath = "Assets/_Game/Data/Levels.asset";
        const int LevelIndex = 0;

        class Rule
        {
            public string[] Prefixes;
            public string[] Models;    // paths under Assets/Art/Kenney, without .fbx
            public bool Stretch;       // fit each axis (hedges, fences) instead of a uniform scale
            public bool Building;      // swallow the floors/roof stacked on it and replace the whole stack
            public bool FitHeight;     // scale to the old height (poles, trees: their footprint is an arm or a canopy)
        }

        static Rule R(string prefix, params string[] models) => new Rule { Prefixes = prefix.Split('|'), Models = models };
        static Rule H(string prefix, params string[] models) => new Rule { Prefixes = prefix.Split('|'), Models = models, FitHeight = true };

        static readonly Rule[] Rules =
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
        };

        /// <summary>Kenney's teal greens clash with the lime ground of the ripped maps: pull foliage to the map's palette.</summary>
        static readonly Dictionary<string, Color> ColorOverrides = new Dictionary<string, Color>
        {
            { "nature-kit_leafsGreen", new Color(0.36f, 0.76f, 0.24f) },
            { "nature-kit_grass", new Color(0.45f, 0.82f, 0.28f) },
            { "furniture-kit_plant", new Color(0.36f, 0.76f, 0.24f) },
        };

        static readonly Dictionary<Material, Material> s_converted = new Dictionary<Material, Material>();

        [MenuItem("Tools/Hole Game/Kenney Test/Build Level 1 With Kenney Models")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Kenney] Stop play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AssetDatabase.DeleteAsset(TestScene);
            if (!AssetDatabase.CopyAsset(SourceScene, TestScene)) { Debug.LogError("[Kenney] Cannot copy " + SourceScene); return; }
            s_converted.Clear();
            s_tinted.Clear();
            if (!AssetDatabase.IsValidFolder(MaterialDir)) AssetDatabase.CreateFolder(KenneyRoot, "Materials");

            var scene = EditorSceneManager.OpenScene(TestScene, OpenSceneMode.Additive);
            var bodies = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Rigidbody>(true)).ToList();
            var removed = new HashSet<Rigidbody>();
            var counts = new Dictionary<string, int>();
            int skipped = 0;
            foreach (var rb in bodies)
            {
                if (!rb || removed.Contains(rb)) continue;
                string baseName = BaseName(rb.name);
                var rule = Rules.FirstOrDefault(r => r.Prefixes.Any(p => baseName.StartsWith(p)));
                if (rule == null) { skipped++; continue; }
                if (Swap(rb, rule, bodies, removed))
                    counts[rule.Prefixes[0]] = counts.TryGetValue(rule.Prefixes[0], out var n) ? n + 1 : 1;
            }
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.SaveAssets();

            PointLevel(Path.GetFileNameWithoutExtension(TestScene));
            Debug.Log($"[Kenney] {TestScene}: swapped {counts.Values.Sum()} objects ({string.Join(", ", counts.Select(kv => kv.Key + " " + kv.Value))}), " +
                      $"removed {removed.Count} stacked building pieces, left {skipped} as they were. Level {LevelIndex + 1} now uses the Kenney copy.");
        }

        [MenuItem("Tools/Hole Game/Kenney Test/Restore Level 1 Original")]
        public static void Restore()
        {
            PointLevel(Path.GetFileNameWithoutExtension(SourceScene));
            Debug.Log($"[Kenney] Level {LevelIndex + 1} uses the original map again ({SourceScene}).");
        }

        static void PointLevel(string sceneName)
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            db.Levels[LevelIndex].SceneName = sceneName;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            // The map is loaded by name, so the copy must be in the build too.
            var path = sceneName == Path.GetFileNameWithoutExtension(TestScene) ? TestScene : SourceScene;
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != path)) { scenes.Add(new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }

        static string BaseName(string name)
        {
            int i = name.IndexOf(" (");
            return i > 0 ? name.Substring(0, i) : name;
        }

        static bool Swap(Rigidbody rb, Rule rule, List<Rigidbody> all, HashSet<Rigidbody> removed)
        {
            var t = rb.transform;
            var oldRenderers = OwnComponents<MeshRenderer>(t);
            if (oldRenderers.Count == 0) return false;
            var old = LocalBounds(t, oldRenderers);

            if (rule.Building)
            {
                // Floors and roof stacked on this base become part of the one Kenney building.
                var foot = WorldBounds(oldRenderers);
                foreach (var other in all)
                {
                    if (!other || other == rb || removed.Contains(other) || !BaseName(other.name).StartsWith("city_appartments_M_")) continue;
                    var parts = OwnComponents<MeshRenderer>(other.transform);
                    if (parts.Count == 0) continue;
                    var c = WorldBounds(parts).center;
                    if (c.x < foot.min.x || c.x > foot.max.x || c.z < foot.min.z || c.z > foot.max.z || c.y < foot.min.y) continue;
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

            int n = rule.Models.Length;
            string model = rule.Models[(Hash(t.position) % n + n) % n];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{KenneyRoot}/{model}.fbx");
            if (!prefab) { Debug.LogError("[Kenney] Missing model " + model); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, t.gameObject.scene);
            go.name = "Kenney_" + Path.GetFileName(model);
            go.transform.SetParent(t, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var newRenderers = go.GetComponentsInChildren<MeshRenderer>(true).ToList();
            var tint = rule.Building ? BuildingTint(baseNameOf: BaseName(rb.name)) : (Color?)null;
            foreach (var r in newRenderers) r.sharedMaterials = r.sharedMaterials.Select(m => Tinted(Convert(m, model), tint)).ToArray();

            // Line the long side up with the old object's (Kenney models face +Z, the ripped ones vary).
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
                scale = Vector3.one * u;
            }
            go.transform.localScale = scale;
            nb = LocalBounds(t, newRenderers);
            go.transform.localPosition += new Vector3(old.center.x - nb.center.x, old.min.y - nb.min.y, old.center.z - nb.center.z);
            nb = LocalBounds(t, newRenderers);

            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = nb.center;
            box.size = Vector3.Max(nb.size, Vector3.one * 0.1f);
            return true;
        }

        /// <summary>The ripped apartments are colour-coded by name (red/purple/blue/yellow): keep that colour on the grey Kenney buildings.</summary>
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
            string path = $"{MaterialDir}/{mat.name}_tint{ColorUtility.ToHtmlStringRGB(tint.Value)}.mat";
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

        static Bounds WorldBounds(List<MeshRenderer> rs)
        {
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Mesh bounds in t's local space (tighter than world AABBs for rotated objects).</summary>
        static Bounds LocalBounds(Transform t, List<MeshRenderer> rs)
        {
            bool init = false;
            var b = new Bounds();
            var toLocal = t.worldToLocalMatrix;
            foreach (var r in rs)
            {
                var mf = r ? r.GetComponent<MeshFilter>() : null;
                if (!mf || !mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                var m = toLocal * r.transform.localToWorldMatrix;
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

        /// <summary>The imported Kenney material as a Hole/Master Shader material (shadows, occluder fade, toon shading like the rest of the map).</summary>
        static Material Convert(Material src, string model)
        {
            if (!src) return src;
            if (s_converted.TryGetValue(src, out var done)) return done;
            string pack = model.Split('/')[0];
            string path = $"{MaterialDir}/{pack}_{src.name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Hole/Master Shader"));
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = src.mainTexture ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{KenneyRoot}/{pack}/Textures/colormap.png");
            var color = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.color : Color.white;
            color.a = 1f;
            if (ColorOverrides.TryGetValue(Path.GetFileNameWithoutExtension(path), out var tint)) color = tint;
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
    }
}
