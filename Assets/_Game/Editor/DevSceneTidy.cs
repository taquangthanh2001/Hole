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
    /// Tidies the generated level scenes after hand editing (2026-12-15), in place: the scenes are the source now, never
    /// reimported over. Nothing moves on screen.
    /// 1. An item whose drawing was dragged away from its root (the mesh picked in the Scene view instead of the item):
    ///    the root (body, collider, the position the game uses) moves to the drawing, its children back by as much.
    /// 2. Item roots with nothing drawn (their model deleted) are removed, and empty folders under the categories.
    /// 3. Pile folders (Pile_n, one pile collapsing together in the game): pivot in the pile's middle on the ground,
    ///    named after what they hold (Pile_12_popcorn_bucket_10), so they are easy to pick, move and copy.
    /// Writes Temp/scene_tidy.txt.
    /// </summary>
    public static class DevSceneTidy
    {
        static readonly string[] Scenes = { "L_Map10_A", "L_Map2_A", "L_Map5_A", "L_Map8_A", "L_Map9_A" };

        [MenuItem("Tools/Hole Dev/Generated Levels/Tidy Scenes (pivots, piles)")]
        static void Run()
        {
            var inv = CultureInfo.InvariantCulture;
            var log = new StringBuilder();
            foreach (var name in Scenes)
            {
                var path = $"Assets/_Game/Levels/Generated/{name}.unity";
                var open = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                bool wasOpen = open.IsValid() && open.isLoaded;
                if (wasOpen && open.isDirty) { log.AppendLine($"{name}: has unsaved edits in the editor, skipped"); continue; }
                var scene = wasOpen ? open : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var falling = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "FallingObjects");
                    var container = falling.childCount == 1 ? falling.GetChild(0) : falling;
                    var items = container.GetComponentsInChildren<Rigidbody>(true).Select(r => r.transform).Where(t => !t.name.StartsWith("wall_")).ToList();

                    // 0. Copies made inside an item (a second model or floor stack under one root): each becomes an item of
                    // its own, a copy of the root (body, collider, level tag) holding only that model, named as the model.
                    int splitItems = 0;
                    foreach (var t in items.ToList())
                    {
                        var kids = t.Cast<Transform>().Where(c => c.GetComponentInChildren<Renderer>(true)).ToList();
                        for (int k = 1; k < kids.Count; k++)
                        {
                            var copy = Object.Instantiate(t.gameObject, t.parent).transform;
                            copy.SetPositionAndRotation(t.position, t.rotation);
                            copy.name = Model(t);
                            // The copy's drawn children in the same order as the original's: keep the k-th only.
                            var copyKids = copy.Cast<Transform>().Where(c => c.GetComponentInChildren<Renderer>(true)).ToList();
                            for (int j = 0; j < copyKids.Count; j++) if (j != k) Object.DestroyImmediate(copyKids[j].gameObject);
                            foreach (Transform c in copy) c.name = Regex.Replace(c.name, @" \(\d+\)$", "");
                            log.AppendLine(string.Format(inv, "  split {0}: its {1} becomes an item of its own", t.name, kids[k].name));
                            items.Add(copy); splitItems++;
                        }
                        for (int k = 1; k < kids.Count; k++) Object.DestroyImmediate(kids[k].gameObject);
                    }

                    // 2. Roots with nothing drawn.
                    int ghosts = 0;
                    foreach (var t in items.ToList())
                        if (t.GetComponentsInChildren<Renderer>(true).Length == 0)
                        {
                            log.AppendLine(string.Format(inv, "  removed {0} at ({1:F1},{2:F1}): nothing drawn", t.name, t.position.x, t.position.z));
                            items.Remove(t); Object.DestroyImmediate(t.gameObject); ghosts++;
                        }

                    // 1. Drawing away from the root. The usual place of the drawing under the root, per model.
                    var drawn = items.ToDictionary(t => t, Drawn);
                    var usual = items.GroupBy(Model).ToDictionary(g => g.Key, g =>
                    {
                        var xs = g.Select(t => t.InverseTransformPoint(drawn[t].center)).ToList();
                        return new Vector3(Median(xs.Select(v => v.x)), 0f, Median(xs.Select(v => v.z)));
                    });
                    int moved = 0;
                    foreach (var t in items)
                    {
                        var b = drawn[t];
                        var want = t.TransformPoint(usual[Model(t)]);
                        var delta = new Vector3(b.center.x - want.x, 0f, b.center.z - want.z);
                        if (delta.magnitude <= Mathf.Max(0.5f, 0.25f * Mathf.Max(b.size.x, b.size.z))) continue;
                        var kids = t.Cast<Transform>().Select(c => (c, c.position)).ToList();
                        t.position += delta;
                        foreach (var (c, p) in kids) c.position = p;
                        log.AppendLine(string.Format(inv, "  moved {0} root by {1:F1} m to its drawing ({2:F1},{3:F1})", t.name, delta.magnitude, t.position.x, t.position.z));
                        moved++;
                    }

                    // 3a. Pieces copied out of a pile and dragged away still share its folder, so the game would collapse
                    // them with a pile metres off. The pile keeps its biggest touching group; another group of two or more
                    // becomes a pile of its own (Pile_<n>b...), a lone piece an ordinary item of its model's category.
                    int split = 0, loose = 0;
                    foreach (var pile in container.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Pile_") && !t.GetComponent<Rigidbody>()).ToList())
                    {
                        var members = pile.Cast<Transform>().Where(c => c.GetComponent<Rigidbody>()).ToList();
                        var groups = Touching(members);
                        if (groups.Count < 2) continue;
                        var num = Regex.Match(pile.name, @"^Pile_(\d+)").Groups[1].Value;
                        char letter = 'b';
                        foreach (var g in groups.Skip(1))
                        {
                            if (g.Count == 1)
                            {
                                var cat = container.Find("Items_" + Model(g[0])) ?? new GameObject("Items_" + Model(g[0])).transform;
                                if (!cat.parent) cat.SetParent(container, false);
                                g[0].SetParent(cat, true);
                                log.AppendLine(string.Format(inv, "  {0}: lone {1} at ({2:F1},{3:F1}) -> {4}", pile.name, g[0].name, g[0].position.x, g[0].position.z, cat.name));
                                loose++;
                                continue;
                            }
                            var np = new GameObject($"Pile_{num}{letter++}").transform;
                            np.SetParent(pile.parent, false);
                            foreach (var m in g) m.SetParent(np, true);
                            log.AppendLine($"  {pile.name}: {g.Count} pieces standing apart -> {np.name}");
                            split++;
                        }
                    }

                    // 3. Piles.
                    int piles = 0;
                    foreach (var pile in container.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Pile_") && !t.GetComponent<Rigidbody>()).ToList())
                    {
                        var members = pile.GetComponentsInChildren<Rigidbody>(true).Select(r => r.transform).ToList();
                        if (members.Count == 0) continue;
                        var bs = members.Select(Drawn).ToList();
                        var all = bs[0]; foreach (var x in bs) all.Encapsulate(x);
                        var kids = pile.Cast<Transform>().Select(c => (c, c.position, c.rotation)).ToList();
                        pile.position = new Vector3(all.center.x, 0f, all.center.z);
                        foreach (var (c, p, r) in kids) c.SetPositionAndRotation(p, r);
                        var m = Regex.Match(pile.name, @"^Pile_(\d+[a-z]?)");
                        var kind = members.GroupBy(Model).OrderByDescending(g => g.Count()).First().Key;
                        if (m.Success) pile.name = $"Pile_{m.Groups[1].Value}_{kind}";
                        piles++;
                    }

                    // Empty folders under the categories (none of the importer's own category folders).
                    int emptied = 0;
                    foreach (Transform cat in container)
                        foreach (var f in cat.Cast<Transform>().Where(f => f.childCount == 0 && !f.GetComponent<Rigidbody>() && f.GetComponents<Component>().Length == 1).ToList())
                        {
                            log.AppendLine($"  removed empty folder {cat.name}/{f.name}");
                            Object.DestroyImmediate(f.gameObject); emptied++;
                        }

                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    log.AppendLine($"{name}: {splitItems} copies inside items made items, {moved} roots moved to their drawing, {ghosts} undrawn roots removed, {emptied} empty folders removed, {piles} piles centred and named, {split} pile parts split off, {loose} lone pieces out of piles");
                }
                catch (System.Exception ex) { log.AppendLine($"ERROR {name} {ex}"); }
                finally { if (!wasOpen) EditorSceneManager.CloseScene(scene, true); }
            }
            File.WriteAllText("Temp/scene_tidy.txt", log.ToString());
            Debug.Log("[SceneTidy] Temp/scene_tidy.txt");
        }

        static string Model(Transform t) => Regex.Replace(t.name, @" \(\d+\)$", "");

        /// <summary>Items in groups whose drawings touch (within 0.6 m), biggest group first.</summary>
        static List<List<Transform>> Touching(List<Transform> items)
        {
            var bs = items.Select(Drawn).ToList();
            var parent = Enumerable.Range(0, items.Count).ToArray();
            int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
            for (int a = 0; a < items.Count; a++)
                for (int c = a + 1; c < items.Count; c++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(bs[a].min.x - bs[c].max.x, bs[c].min.x - bs[a].max.x));
                    float dz = Mathf.Max(0, Mathf.Max(bs[a].min.z - bs[c].max.z, bs[c].min.z - bs[a].max.z));
                    if (dx * dx + dz * dz < 0.36f) parent[Find(a)] = Find(c);
                }
            return Enumerable.Range(0, items.Count).GroupBy(Find).Select(g => g.Select(i => items[i]).ToList()).OrderByDescending(g => g.Count).ToList();
        }

        static Bounds Drawn(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static float Median(IEnumerable<float> v) { var s = v.OrderBy(x => x).ToList(); return s[s.Count / 2]; }
    }
}
