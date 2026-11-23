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
            }
            sb.AppendLine($"total points {live.Sum(e => e.Points)}, without walls {live.Where(e => !e.name.StartsWith("wall_")).Sum(e => e.Points)}");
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
