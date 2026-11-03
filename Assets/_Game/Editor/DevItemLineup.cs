using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Renders every Neon model of Level 1 next to the original props it replaced (same object, same place in the map)
    /// into Temp/itemcmp/*.png, with Temp/itemcmp/data.tsv for the overview sheet.
    /// </summary>
    public static class DevItemLineup
    {
        const string OldScene = "Assets/Scenes/Levels/Surge/City_Rebalanced_00.unity";
        const string NewScene = "Assets/Scenes/Levels/Surge/City_Rebalanced_00_Neon.unity";
        const string Out = "Temp/itemcmp";
        const int Layer = 31;

        static readonly string[] s_buildingWords =
            { "building", "appartment", "apartment", "house", "tower", "skyscraper", "store", "shop", "office", "hotel", "hospital", "school", "church", "station" };
        static readonly string[] s_neonBuildings = { "Neon_apartment", "Neon_office", "Neon_house", "Neon_cafe", "Neon_shop", "Neon_gas_station", "Neon_apartment_floor", "Neon_office_floor" };
        static readonly string[] s_trees = { "Neon_oak_tree", "Neon_pine_tree" };

        class Item { public Transform Old, New; public string Model, OldKind; public float OldSize, NewSize; }

        [MenuItem("Tools/Hole Dev/Item Lineup Old vs New")]
        static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Lineup] stop play mode first"); return; }
            Directory.CreateDirectory(Out);
            foreach (var f in Directory.GetFiles(Out)) File.Delete(f);
            var newScene = EditorSceneManager.OpenScene(NewScene, OpenSceneMode.Single);
            var oldScene = EditorSceneManager.OpenScene(OldScene, OpenSceneMode.Additive);
            var oldByPath = new Dictionary<string, Transform>();
            foreach (var r in oldScene.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true)) oldByPath[PathOf(t)] = t;

            var items = new List<Item>();
            foreach (var r in newScene.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("Neon_") || t.parent == null || !t.gameObject.activeInHierarchy) continue;
                    var root = t.parent;
                    if (root.Cast<Transform>().Any(c => c.name.StartsWith("Neon_") && c.GetSiblingIndex() < t.GetSiblingIndex())) continue;
                    if (!oldByPath.TryGetValue(PathOf(root), out var old)) continue;
                    var model = t.name;
                    bool newBuilding = s_neonBuildings.Contains(model);
                    float nm = Metric(root);
                    float ns = newBuilding ? nm + 0.65f : s_trees.Contains(model) ? Mathf.Min(nm, 3.4f) : nm;
                    float om = Metric(old);
                    float os = LooksLikeBuilding(old) ? om + 0.65f : om;
                    if (om <= 0f || nm <= 0f) continue;
                    items.Add(new Item { Old = old, New = root, Model = model.Substring(5), OldKind = Clean(old.name), OldSize = os, NewSize = ns });
                }

            var lineRoot = new GameObject("Lineup");
            SceneManagerMove(lineRoot, newScene);
            var camGo = new GameObject("cam");
            var cam = camGo.AddComponent<Camera>();
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.93f, 0.94f, 0.97f);
            cam.orthographic = true;
            cam.transform.rotation = Quaternion.Euler(30f, -45f, 0f);
            var light = new GameObject("light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.cullingMask = 1 << Layer;
            light.intensity = 1.2f;
            light.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
            var rt = new RenderTexture(320, 320, 24);
            cam.targetTexture = rt;

            var sb = new StringBuilder("model\tside\tkind\tcount\tsize\thole\tfile\n");
            int n = 0;
            foreach (var g in items.GroupBy(i => i.Model).OrderBy(g => g.Average(i => i.NewSize)))
            {
                var newRep = Median(g.ToList(), i => i.NewSize);
                var olds = g.GroupBy(i => i.OldKind).OrderByDescending(k => k.Count()).Take(3)
                    .Select(k => (Kind: k.Key, Count: k.Count(), Rep: Median(k.ToList(), i => i.OldSize))).ToList();
                // One scale per row so old and new are seen at their real relative size.
                float scale = new[] { Extent(Whole(newRep.New)) }.Concat(olds.Select(o => Extent(Whole(o.Rep.Old)))).Max();
                string file = $"{n++:00}_new.png";
                Render(cam, rt, Whole(newRep.New), scale, Path.Combine(Out, file));
                sb.Append($"{g.Key}\tnew\t{g.Key}\t{g.Count()}\t{newRep.NewSize:F2}\t{HoleSize(newRep.NewSize)}\t{file}\n");
                int k2 = 0;
                foreach (var o in olds)
                {
                    file = $"{n - 1:00}_old{k2++}.png";
                    Render(cam, rt, Whole(o.Rep.Old), scale, Path.Combine(Out, file));
                    sb.Append($"{g.Key}\told\t{o.Kind}\t{o.Count}\t{o.Rep.OldSize:F2}\t{HoleSize(o.Rep.OldSize)}\t{file}\n");
                }
            }
            File.WriteAllText(Path.Combine(Out, "data.tsv"), sb.ToString());
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(light.gameObject);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(lineRoot);
            EditorSceneManager.CloseScene(oldScene, true);
            Debug.Log($"[Lineup] {items.Count} items, {n} models -> {Out}");
        }

        static void SceneManagerMove(GameObject go, UnityEngine.SceneManagement.Scene s) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);

        /// <summary>
        /// The whole object as seen in the map: an original building is a stack of separate pieces (base, storeys,
        /// roof) standing on the same spot, so its siblings there come along.
        /// </summary>
        static List<Transform> Whole(Transform t)
        {
            var list = new List<Transform> { t };
            if (!t.parent || !LooksLikeBuilding(t)) return list;
            var c = Bounds(t).center;
            foreach (Transform s in t.parent)
            {
                if (s == t || !s.gameObject.activeInHierarchy) continue;
                var sc = Bounds(s).center;
                if (Mathf.Abs(sc.x - c.x) < 1.5f && Mathf.Abs(sc.z - c.z) < 1.5f) list.Add(s);
            }
            return list;
        }

        static void Render(Camera cam, RenderTexture rt, List<Transform> srcs, float scale, string path)
        {
            var copy = new GameObject("copy");
            var origin = srcs[0].position;
            foreach (var src in srcs)
            {
                var c = Object.Instantiate(src.gameObject, copy.transform);
                c.transform.SetPositionAndRotation(src.position - origin + Vector3.up * 1000f, src.rotation);
                c.transform.localScale = src.lossyScale;
            }
            foreach (var t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            var b = Bounds(copy.transform);
            // Ground plate so the size reads against the floor.
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.layer = Layer;
            plate.transform.position = new Vector3(b.center.x, b.min.y - 0.05f, b.center.z);
            plate.transform.localScale = new Vector3(scale * 1.1f, 0.1f, scale * 1.1f);
            plate.GetComponent<Renderer>().sharedMaterial = PlateMaterial();
            cam.orthographicSize = scale * 0.62f;
            var centre = new Vector3(b.center.x, b.min.y + scale * 0.35f, b.center.z);
            cam.transform.position = centre - cam.transform.forward * 500f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 1500f;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(plate);
            Object.DestroyImmediate(copy);
        }

        static Material s_plate;
        static Material PlateMaterial()
        {
            if (s_plate) return s_plate;
            s_plate = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            s_plate.SetColor("_BaseColor", new Color(0.72f, 0.75f, 0.8f));
            return s_plate;
        }

        static Item Median(List<Item> list, System.Func<Item, float> key) => list.OrderBy(key).ElementAt(list.Count / 2);

        static int HoleSize(float swallow)
        {
            for (int s = 1; s < 60; s++) if ((0.9f + 0.31f * (s - 1)) * 2f * 0.95f >= swallow) return s;
            return 60;
        }

        static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (; t; t = t.parent)
            {
                int idx = 0;
                if (t.parent) { for (int i = 0; i < t.GetSiblingIndex(); i++) if (t.parent.GetChild(i).name == t.name) idx++; }
                parts.Add(t.name + "#" + idx);
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        static string Clean(string n)
        {
            n = Regex.Replace(n, @"\(Clone\)|\s*\(\d+\)", "");
            n = Regex.Replace(n, @"[_\s]*\d+$", "");
            return n.Trim();
        }

        static bool LooksLikeBuilding(Transform t)
        {
            for (int d = 0; t && d < 6; d++, t = t.parent)
            {
                var n = t.name.ToLowerInvariant();
                if (s_buildingWords.Any(n.Contains)) return true;
            }
            return false;
        }

        /// <summary>Renderers that make up the object (flat ground patches baked into the prefab do not count).</summary>
        static IEnumerable<Renderer> Parts(Transform t) => t.GetComponentsInChildren<Renderer>(false)
            .Where(r => !(r is ParticleSystemRenderer) && !(r is SpriteRenderer))
            .Where(r => !(r.bounds.size.y < 0.35f && r.bounds.size.x * r.bounds.size.z > 1f));

        static Bounds Bounds(Transform t)
        {
            var rs = Parts(t).ToList();
            if (rs.Count == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static float Metric(Transform t)
        {
            var b = Bounds(t);
            return (b.size.x + b.size.z) * 0.5f;
        }

        static float Extent(List<Transform> ts)
        {
            var b = Bounds(ts[0]);
            foreach (var t in ts) b.Encapsulate(Bounds(t));
            return Mathf.Max(b.size.x, b.size.y, b.size.z, 0.5f);
        }
    }
}
