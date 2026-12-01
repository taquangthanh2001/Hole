using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>While playing: items, points and growth table of the loaded map, per item level, in Temp/points_dump.txt.</summary>
    static class DevPointsDump
    {
        [MenuItem("Tools/Hole Dev/Dump Item Points")]
        static void Dump()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.DebugHoles == null || gm.DebugHoles.Map == null) { Debug.LogError("[Points] no map loaded"); return; }
            var sb = new StringBuilder($"{gm.DebugLevelName}\nlevel\tmodels\tpieces\tpoints each\tpoints total\n");
            var live = gm.DebugHoles.Map.Edibles.Where(e => e && e.gameObject.activeInHierarchy).ToList();
            foreach (var g in live.GroupBy(e => e.name.StartsWith("wall_") ? "wall" : e.ItemLevel.ToString()).OrderBy(g => g.Key == "wall" ? 999 : int.Parse(g.Key)))
            {
                // One item = one root object (floors of a building are pieces of one item).
                var models = g.Select(e => ModelOf(e)).Distinct().ToList();
                var each = string.Join("/", g.Select(e => e.Points).Distinct().OrderBy(p => p));
                sb.AppendLine($"{g.Key}\t{string.Join(",", models)}\t{g.Count()}\t{each}\t{g.Sum(e => e.Points)}");
                // Longest side seen from above, per model: smallest..largest (hole size checks).
                foreach (var mg in g.GroupBy(e => ModelOf(e)))
                {
                    var s = mg.Select(e => { var b = e.WorldBounds(); return Mathf.Max(b.size.x, b.size.z); }).OrderBy(v => v).ToList();
                    sb.AppendLine($"\t  {mg.Key}: side {s[0]:F2}..{s[s.Count - 1]:F2} m, fit {mg.Max(e => e.FitSize):F2} m");
                }
            }
            sb.AppendLine($"total points {live.Sum(e => e.Points)}, without walls {live.Where(e => !e.name.StartsWith("wall_")).Sum(e => e.Points)}");
            // Each model's collider footprint in its own root frame: x / z extents and the centre's offset from the pivot.
            foreach (var mg in live.GroupBy(e => ModelOf(e)))
            {
                var e = mg.First(); var t = e.transform; Bounds lb = default; bool any = false;
                foreach (var c in e.Colliders)
                {
                    if (!c) continue; var b = c.bounds;   // world AABB of each collider, corners back into the root frame
                    if (c is BoxCollider bc)
                        for (int k = 0; k < 8; k++)
                        {
                            var p = t.InverseTransformPoint(bc.transform.TransformPoint(bc.center + Vector3.Scale(bc.size * .5f, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1))));
                            if (!any) { lb = new Bounds(p, Vector3.zero); any = true; } else lb.Encapsulate(p);
                        }
                }
                if (any) sb.AppendLine($"  frame {mg.Key}: x {lb.size.x * t.lossyScale.x:F2} m, z {lb.size.z * t.lossyScale.z:F2} m, centre offset ({lb.center.x * t.lossyScale.x:F2}, {lb.center.z * t.lossyScale.z:F2}) m, yaw {t.eulerAngles.y:F0}");
            }
            // Layout check: separate objects whose colliders sink into each other (parts of one model left out).
            var solid = live.Where(e => !e.name.StartsWith("wall_") && e.ItemLevel >= 2).ToList();
            int overlaps = 0; var worst = new List<string>();
            for (int i = 0; i < solid.Count; i++)
                for (int j = i + 1; j < solid.Count; j++)
                {
                    var a = solid[i]; var b = solid[j];
                    if (ModelOf(a).StartsWith("ferris_wheel_10") && ModelOf(b).StartsWith("ferris_wheel_10") && Vector3.Distance(a.transform.position, b.transform.position) < 20f) continue;
                    if (!a.WorldBounds().Intersects(b.WorldBounds())) continue;
                    float deepest = 0f;
                    foreach (var ca in a.Colliders) foreach (var cb in b.Colliders)
                        if (ca && cb && ca.enabled && cb.enabled && Physics.ComputePenetration(ca, ca.transform.position, ca.transform.rotation, cb, cb.transform.position, cb.transform.rotation, out _, out float dist))
                            deepest = Mathf.Max(deepest, dist);
                    if (deepest > 0.25f) { overlaps++; if (worst.Count < 12) worst.Add($"{ModelOf(a)}~{ModelOf(b)} {deepest:F2} m at {a.transform.position.x:F0},{a.transform.position.z:F0}"); }
                }
            sb.AppendLine($"overlapping pairs (level 2+, deeper than 0.25 m): {overlaps}" + (worst.Count > 0 ? "\n  " + string.Join("\n  ", worst) : ""));
            sb.Append("growth (points to reach size 1..):");
            for (int s = 1; s <= 21; s++) sb.Append(' ').Append(Hole.XpForLevel(s) == int.MaxValue ? "max" : Hole.XpForLevel(s).ToString());
            File.WriteAllText("Temp/points_dump.txt", sb.ToString());
            Debug.Log("[Points] " + sb);
        }

        static string ModelOf(Edible e)
        {
            var n = e.name;
            int cut = n.IndexOf("_Floor");
            if (cut > 0) n = n.Substring(0, cut);
            cut = n.IndexOf(" (");
            return cut > 0 ? n.Substring(0, cut) : n;
        }
    }
}
