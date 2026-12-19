using System.Collections.Generic;
using System.Globalization;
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
    /// Size of one kind of item inside one map only (the model and the other maps stay as they are), asked 2026-12-16.
    /// "Dump" lists every item kind of the 5 level scenes in Temp/map_items.txt: scene, key (root name without its number),
    /// item level, count, scale, size in metres. "Apply" reads Temp/map_item_scale.txt, one line per change:
    /// "scene|key|level or *|factor" (e.g. "L_Map9_A|fairytale_castle|*|1.4"; "=1.4" sets that scale instead), multiplies each matching item root's scale
    /// in place (position kept, it stands on the same spot) and saves the scene; result and the items the grown ones now
    /// touch in Temp/map_item_scale_log.txt. Open scenes with unsaved changes are skipped.
    /// </summary>
    static class DevMapItemScale
    {
        static readonly string[] Scenes = { "L_Map10_A", "L_Map2_A", "L_Map5_A", "L_Map8_A", "L_Map9_A" };

        static string Key(Transform t) => Regex.Replace(t.name, @"[\s_]*(\(\d+\)|\d+)$", "");

        [MenuItem("Tools/Hole Dev/Generated Levels/Map Item Sizes Dump")]
        static void Dump()
        {
            var sb = new StringBuilder();
            foreach (var name in Scenes)
                WithScene(name, false, scene =>
                {
                    foreach (var g in Items(scene).GroupBy(t => (Key(t), t.GetComponent<ItemLevelTag>().Level)).OrderBy(g => g.Key.Item1).ThenBy(g => g.Key.Item2))
                    {
                        var t = g.First();
                        var size = WorldBounds(t).size;
                        sb.AppendLine($"{name}\t{g.Key.Item1}\tL{g.Key.Item2}\tx{g.Count()}\tscale={t.localScale.x:F2}\tsize={size.x:F1}x{size.y:F1}x{size.z:F1}\tmesh={t.GetComponentInChildren<MeshFilter>(true)?.sharedMesh?.name}");
                    }
                    return false;
                });
            File.WriteAllText("Temp/map_items.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Generated Levels/Map Item Sizes Apply")]
        static void Apply()
        {
            var rules = File.ReadAllLines("Temp/map_item_scale.txt").Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#"))
                .Select(l => l.Split('|')).ToList();
            var sb = new StringBuilder();
            foreach (var name in Scenes)
            {
                var mine = rules.Where(r => r[0] == name).ToList();
                if (mine.Count == 0) continue;
                WithScene(name, true, scene =>
                {
                    var all = Items(scene).ToList();
                    var hits = new List<(Transform t, float f)>();
                    var taken = new HashSet<Transform>();
                    foreach (var r in mine)
                    {
                        // "=1.8" sets the scale itself (2026-12-19), "1.8" multiplies it.
                        bool absolute = r[3].StartsWith("=");
                        float f = float.Parse(r[3].TrimStart('='), CultureInfo.InvariantCulture);
                        var hit = all.Where(t => (Key(t) == r[1] || t.name == r[1] || t.name.StartsWith(r[1] + " ")) && (r[2] == "*" || "L" + t.GetComponent<ItemLevelTag>().Level == r[2] || t.GetComponent<ItemLevelTag>().Level.ToString() == r[2])).ToList();
                        hit = hit.Where(t => taken.Add(t)).ToList();   // two rules naming one item: the first wins
                        hits.AddRange(hit.Select(t => (t, absolute ? f / t.localScale.x : f)));
                        sb.AppendLine($"{name}\t{r[1]}\t{r[2]}\t{(absolute ? "=" : "x")}{f}\t{hit.Count} items");
                    }
                    // Only touches the growing makes are reported (items placed against each other on purpose were so before).
                    var before = hits.ToDictionary(h => h.t, h => new HashSet<Transform>(Touching(h.t, all)));
                    foreach (var (t, f) in hits) { Undo.RecordObject(t, "Map item size"); t.localScale *= f; }
                    int newTouches = 0;
                    foreach (var (t, _) in hits)
                    {
                        var touch = Touching(t, all).Where(o => !before[t].Contains(o)).Select(o => o.name).ToList();
                        if (touch.Count == 0) continue;
                        newTouches++;
                        sb.AppendLine($"  now touches\t{t.name} at ({t.position.x:F1},{t.position.z:F1}): {string.Join(", ", touch.Take(8))}{(touch.Count > 8 ? $" +{touch.Count - 8}" : "")}");
                    }
                    sb.AppendLine($"{name}: {newTouches} grown items touch something new");
                    return hits.Count > 0;
                });
            }
            File.WriteAllText("Temp/map_item_scale_log.txt", sb.ToString());
        }

        /// <summary>Writes a copy of every open scene with unsaved changes to Temp/unsaved_&lt;name&gt;.unity (the scene stays as it is),
        /// to see what an unsaved scene holds before touching it.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Copy Unsaved Scenes To Temp")]
        static void CopyUnsaved()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var sc = EditorSceneManager.GetSceneAt(i);
                sb.AppendLine($"{sc.path} loaded={sc.isLoaded} dirty={sc.isDirty}");
                if (sc.isLoaded && sc.isDirty) EditorSceneManager.SaveScene(sc, $"Temp/unsaved_{sc.name}.unity", true);
            }
            File.WriteAllText("Temp/unsaved_scenes.txt", sb.ToString());
        }

        static IEnumerable<Transform> Items(UnityEngine.SceneManagement.Scene scene) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ItemLevelTag>(true)).Select(t => t.transform);

        /// <summary>Other items whose box overlaps this one's footprint (heights ignored), 0.2 m of slack.</summary>
        static IEnumerable<Transform> Touching(Transform t, List<Transform> all)
        {
            var b = WorldBounds(t);
            b.Expand(new Vector3(-0.4f, 1000f, -0.4f));
            return all.Where(o => o != t && !o.IsChildOf(t) && !t.IsChildOf(o) && b.Intersects(WorldBounds(o)));
        }

        static Bounds WorldBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToList();
            if (rs.Count == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Opens the scene if needed, runs body (true = save), closes it again.</summary>
        static void WithScene(string name, bool write, System.Func<UnityEngine.SceneManagement.Scene, bool> body)
        {
            var path = $"Assets/_Game/Levels/Generated/{name}.unity";
            var scene = EditorSceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (wasOpen && write && scene.isDirty) { Debug.LogWarning($"[MapItemScale] {name} skipped: unsaved changes"); return; }
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            if (body(scene) && write) EditorSceneManager.SaveScene(scene);
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
