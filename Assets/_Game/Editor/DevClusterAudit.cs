using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Read-only audit of the generated levels as they stand in their scenes (2026-12-15, before grouping clusters for
    /// hand editing). Per scene: the hierarchy under FallingObjects (folders, their pivots), every item's pivot against
    /// the middle of what it draws, and clusters (items of one model whose footprints touch or nearly touch). Writes
    /// Temp/cluster_audit.txt; nothing in the scenes is changed (opened additively, closed without saving).
    /// </summary>
    public static class DevClusterAudit
    {
        static readonly string[] Scenes = { "L_Map10_A", "L_Map2_A", "L_Map5_A", "L_Map8_A", "L_Map9_A" };
        const float Near = 0.6f;   // footprints closer than this (m) count as one cluster

        [MenuItem("Tools/Hole Dev/Cluster Audit")]
        static void Run()
        {
            var inv = CultureInfo.InvariantCulture;
            var log = new StringBuilder();
            foreach (var name in Scenes)
            {
                var path = $"Assets/_Game/Levels/Generated/{name}.unity";
                // A scene the editor already has open is read as it is (unsaved edits included) and left open.
                var open = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                bool wasOpen = open.IsValid() && open.isLoaded;
                var scene = wasOpen ? open : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var roots = scene.GetRootGameObjects();
                    var falling = roots.SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "FallingObjects");
                    log.AppendLine($"######## {name} open-in-editor={wasOpen} unsaved={scene.isDirty}");
                    if (!falling) { log.AppendLine("no FallingObjects"); continue; }
                    var container = falling.childCount == 1 ? falling.GetChild(0) : falling;
                    // Folders: categories and anything between them and the items.
                    foreach (Transform cat in container)
                    {
                        var items = cat.GetComponentsInChildren<Rigidbody>(true).Select(r => r.transform).ToList();
                        int direct = cat.Cast<Transform>().Count(c => c.GetComponent<Rigidbody>());
                        int sub = cat.childCount - direct;
                        log.AppendLine(string.Format(inv, "CAT {0} items={1} directItems={2} subFolders={3} pivot=({4:F1},{5:F1},{6:F1})",
                            cat.name, items.Count, direct, sub, cat.position.x, cat.position.y, cat.position.z));
                        foreach (Transform f in cat)
                        {
                            if (f.GetComponent<Rigidbody>()) continue;
                            if (!f.name.StartsWith("Pile_"))
                                foreach (Transform c in f)
                                    log.AppendLine(string.Format(inv, "    IN {0}: {1} at ({2:F1},{3:F1}) renderers={4} body={5} children={6}", f.name, c.name,
                                        c.position.x, c.position.z, c.GetComponentsInChildren<Renderer>(true).Length, (bool)c.GetComponent<Rigidbody>(), c.childCount));
                            var members = f.GetComponentsInChildren<Rigidbody>(true).Select(r => r.transform).ToList();
                            var mid = members.Count > 0 ? new Vector3(members.Average(m => m.position.x), 0, members.Average(m => m.position.z)) : Vector3.zero;
                            log.AppendLine(string.Format(inv, "  FOLDER {0} members={1} kinds={2} pivot=({3:F1},{4:F1}) membersMiddle=({5:F1},{6:F1}) off={7:F1}",
                                f.name, members.Count, string.Join("+", members.Select(m => m.name).Distinct()), f.position.x, f.position.z, mid.x, mid.z,
                                Vector3.Distance(new Vector3(f.position.x, 0, f.position.z), mid)));
                            // A pile whose pieces stand apart (some dragged away from it): where each one is.
                            if (f.name.StartsWith("Pile_") && members.Count > 0 && members.Max(m => Vector3.Distance(new Vector3(m.position.x, 0, m.position.z), mid)) > 4f)
                                foreach (var m in members)
                                    log.AppendLine(string.Format(inv, "    SPREAD {0}: {1} at ({2:F1},{3:F1},{4:F1})", f.name, m.name, m.position.x, m.position.y, m.position.z));
                        }
                    }
                    // Items: pivot against the drawn middle.
                    var all = container.GetComponentsInChildren<Rigidbody>(true).Select(r => r.transform).Where(t => !t.name.StartsWith("wall_")).ToList();
                    var info = new List<(Transform t, Bounds b, float off)>();
                    foreach (var t in all)
                    {
                        var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
                        if (rs.Length == 0) { log.AppendLine($"NORENDER {t.name} {Path(t)}"); continue; }
                        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                        float off = Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(b.center.x, b.center.z));
                        info.Add((t, b, off));
                    }
                    log.AppendLine($"ITEMS {info.Count}");
                    // Items holding more than one drawn child (copies made inside an item instead of beside it).
                    foreach (var t in all)
                    {
                        var kids = t.Cast<Transform>().Where(c => c.GetComponentInChildren<Renderer>(true)).ToList();
                        if (kids.Count > 1)
                            log.AppendLine(string.Format(inv, "MULTI {0}: {1}", Path(t), string.Join("; ", kids.Select(c =>
                            { var r = c.GetComponentsInChildren<Renderer>(true); var bb = r[0].bounds; foreach (var x in r) bb.Encapsulate(x.bounds);
                              return string.Format(inv, "{0}@({1:F1},{2:F1})", c.name, bb.center.x, bb.center.z); }))));
                    }
                    // Parts of one item drawn apart (one LOD mesh dragged, the others left at the root).
                    foreach (var t in all)
                    {
                        var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToList();
                        if (rs.Count < 2) continue;
                        var cs = rs.Select(r => new Vector2(r.bounds.center.x, r.bounds.center.z)).ToList();
                        float spread = 0f;
                        foreach (var x in cs) foreach (var y in cs) spread = Mathf.Max(spread, Vector2.Distance(x, y));
                        float size = rs.Max(r => Mathf.Max(r.bounds.size.x, r.bounds.size.z));
                        if (spread > Mathf.Max(0.5f, 0.5f * size))
                            log.AppendLine(string.Format(inv, "APART {0} spread={1:F1} m: {2}", Path(t), spread,
                                string.Join("; ", rs.Select(r => string.Format(inv, "{0}@({1:F1},{2:F1}) lp=({3:F1},{4:F1})", r.name, r.bounds.center.x, r.bounds.center.z, r.transform.localPosition.x, r.transform.localPosition.z)))));
                    }
                    // The model moved off its item root (the root keeps the body, collider and position the game uses).
                    var away = info.Where(i => i.off > Mathf.Max(0.5f, 0.25f * Mathf.Max(i.b.size.x, i.b.size.z))).ToList();
                    log.AppendLine($"OFFSET items whose drawing is away from their root: {away.Count}");
                    foreach (var g in away.GroupBy(i => System.Text.RegularExpressions.Regex.Replace(i.t.name, @" \(\d+\)$", "")))
                    {
                        var moved = g.Select(i => i.t.Cast<Transform>().Where(c => c.GetComponentInChildren<Renderer>(true)).Select(c => new Vector2(c.localPosition.x, c.localPosition.z).magnitude).DefaultIfEmpty(0f).Max()).ToList();
                        var box = g.Select(i => i.t.GetComponent<BoxCollider>()).Where(c => c).Select(c => new Vector2(c.center.x, c.center.z).magnitude).DefaultIfEmpty(0f).Max();
                        log.AppendLine(string.Format(inv, "  {0}: {1} items, off {2:F1}-{3:F1} m, model child moved up to {4:F1} m, collider centre off root up to {5:F1} m, copies named (n): {6}",
                            g.Key, g.Count(), g.Min(i => i.off), g.Max(i => i.off), moved.Max(), box, g.Count(i => i.t.name.EndsWith(")"))));
                    }
                    var names = info.GroupBy(i => System.Text.RegularExpressions.Regex.Replace(i.t.name, @" \(\d+\)$", ""));
                    log.AppendLine("COUNTS " + string.Join(" ", names.Select(g => $"{g.Key}={g.Count()}(copies {g.Count(i => i.t.name.EndsWith(")"))})")));
                    // Pivot offsets by model: worst and typical, relative to the model's size.
                    foreach (var g in info.GroupBy(i => i.t.name).OrderByDescending(g => g.Max(i => i.off / Mathf.Max(0.3f, Mathf.Max(i.b.size.x, i.b.size.z)))))
                    {
                        var worst = g.OrderByDescending(i => i.off).First();
                        float size = Mathf.Max(worst.b.size.x, worst.b.size.z);
                        if (worst.off < 0.15f && worst.off / size < 0.15f) continue;
                        log.AppendLine(string.Format(inv, "PIVOT {0} n={1} worstOff={2:F2}m size={3:F2}m ({4:P0}) medianOff={5:F2} at=({6:F1},{7:F1}) drawn=({8:F1},{9:F1}) {10}",
                            g.Key, g.Count(), worst.off, size, worst.off / size, g.Select(i => i.off).OrderBy(x => x).ElementAt(g.Count() / 2),
                            worst.t.position.x, worst.t.position.z, worst.b.center.x, worst.b.center.z, Path(worst.t)));
                    }
                    // Clusters: items of one model whose footprints are within Near of each other.
                    foreach (var g in info.GroupBy(i => i.t.name))
                    {
                        var list = g.ToList(); int n = list.Count;
                        var parent = Enumerable.Range(0, n).ToArray();
                        int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
                        for (int a = 0; a < n; a++)
                            for (int c = a + 1; c < n; c++)
                            {
                                var A = list[a].b; var C = list[c].b;
                                float dx = Mathf.Max(0, Mathf.Max(A.min.x - C.max.x, C.min.x - A.max.x));
                                float dz = Mathf.Max(0, Mathf.Max(A.min.z - C.max.z, C.min.z - A.max.z));
                                if (dx * dx + dz * dz < Near * Near) parent[Find(a)] = Find(c);
                            }
                        var clusters = Enumerable.Range(0, n).GroupBy(Find).Where(c => c.Count() >= 2).ToList();
                        if (clusters.Count == 0) continue;
                        int inPile = clusters.Count(c => c.All(i => list[i].t.parent.name.StartsWith("Pile_")));
                        log.AppendLine(string.Format(inv, "CLUSTER {0} items={1} clusters={2} sizes=[{3}] alreadyInPileFolders={4} stacked={5}",
                            g.Key, n, clusters.Count, string.Join(",", clusters.Select(c => c.Count()).OrderByDescending(x => x)), inPile,
                            clusters.Count(c => c.Any(i => list[i].t.position.y > 0.05f))));
                    }
                }
                catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
                finally { if (!wasOpen) EditorSceneManager.CloseScene(scene, true); }
            }
            File.WriteAllText("Temp/cluster_audit.txt", log.ToString());
            Debug.Log("[ClusterAudit] Temp/cluster_audit.txt");
        }

        static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;
    }
}
