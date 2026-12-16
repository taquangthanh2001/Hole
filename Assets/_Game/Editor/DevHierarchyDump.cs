using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>Dev: the 5 level scenes' hierarchy down to the item folders (names, child counts, item-tag counts) in Temp/hierarchy.txt.</summary>
    public static class DevHierarchyDump
    {
        [MenuItem("Tools/Hole Dev/Generated Levels/Hierarchy Dump")]
        static void Run()
        {
            var sb = new StringBuilder();
            foreach (var name in new[] { "L_Map10_A", "L_Map9_A", "L_Map2_A", "L_Map5_A", "L_Map8_A" })
            {
                var path = $"Assets/_Game/Levels/Generated/{name}.unity";
                var s = EditorSceneManager.GetSceneByPath(path);
                bool open = s.IsValid() && s.isLoaded;
                if (!open) s = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                sb.AppendLine("== " + name);
                foreach (var r in s.GetRootGameObjects()) Walk(r.transform, 0, sb);
                if (!open) EditorSceneManager.CloseScene(s, true);
            }
            File.WriteAllText("Temp/hierarchy.txt", sb.ToString());
        }

        static void Walk(Transform t, int depth, StringBuilder sb)
        {
            bool isItem = t.GetComponent<ItemLevelTag>();
            int tags = t.GetComponentsInChildren<ItemLevelTag>(true).Length;
            var comps = string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name} [{t.childCount}] tags={tags} {(t.gameObject.activeSelf ? "" : "INACTIVE ")}{(isItem ? "ITEM " : "")}{comps} pos={t.position:F1} rot={t.eulerAngles:F0} scale={t.localScale:F2}");
            if (isItem) { if (t.parent && t.parent.name.StartsWith("Building_") && t.GetSiblingIndex() < 2) foreach (Transform c in t) sb.AppendLine($"{new string(' ', depth * 2 + 2)}- {c.name} [{c.childCount}] {string.Join(",", c.GetComponents<Component>().Where(x => x && !(x is Transform)).Select(x => x.GetType().Name))}"); return; }
            if (t.parent && t.parent.name.EndsWith("_FallingObjects"))
            {
                // A category folder: what its children are.
                var groups = t.Cast<Transform>().GroupBy(c => c.GetComponent<ItemLevelTag>() ? "item" : c.name.StartsWith("Pile_") ? "pile(" + c.GetComponentsInChildren<ItemLevelTag>(true).Length + ")" : "other:" + c.name);
                sb.AppendLine($"{new string(' ', depth * 2 + 2)}{string.Join("  ", groups.OrderBy(g => g.Key).Select(g => g.Key + " x" + g.Count()))}");
                var pile = t.Cast<Transform>().FirstOrDefault(c => c.name.StartsWith("Pile_"));
                if (pile) { sb.AppendLine($"{new string(' ', depth * 2 + 2)}e.g. {pile.name} pos={pile.position:F1} kids: {string.Join(" | ", pile.Cast<Transform>().Take(4).Select(c => c.name + " " + c.localPosition.ToString("F1") + (c.GetComponent<ItemLevelTag>() ? " L" + c.GetComponent<ItemLevelTag>().Level : "")))}"); }
                var item = t.GetComponentInChildren<ItemLevelTag>(true);
                if (item) Walk(item.transform, depth + 1, sb);
                return;
            }
            if (depth >= 5) return;
            // Long lists: first 3 children and the last one.
            int n = t.childCount;
            for (int i = 0; i < n; i++)
            {
                if (n > 6 && i == 3 && !t.name.EndsWith("_FallingObjects")) { sb.AppendLine($"{new string(' ', depth * 2 + 2)}... {n - 4} more"); i = n - 2; continue; }
                Walk(t.GetChild(i), depth + 1, sb);
            }
        }
    }
}
