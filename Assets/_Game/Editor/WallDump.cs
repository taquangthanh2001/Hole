using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// The edge walls of the open generated scene: dump them (unsaved edits included) and move them to the layout json
    /// without importing the whole level again (2026-12-03, walls moved out onto the shore).
    /// </summary>
    static class WallDump
    {
        [MenuItem("Tools/Hole Dev/Dump Walls")]
        static void Dump()
        {
            var sb = new StringBuilder();
            var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            sb.AppendLine($"# {s.path} dirty={s.isDirty}");
            foreach (var t in Roots())
            {
                var p = t.position;
                sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1:F3} {2:F3} {3:F3} {4:F2} {5}",
                    t.GetInstanceID(), p.x, p.y, p.z, t.eulerAngles.y, t.parent ? t.parent.name : "-"));
            }
            File.WriteAllText("Temp/walls_live.txt", sb.ToString());
            Debug.Log("[WallDump] Temp/walls_live.txt");
        }

        static List<Transform> Roots() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name.StartsWith("wall_") && t.GetComponent<Rigidbody>()).ToList();

        [System.Serializable] class Item { public string prefabId; public float x, y, z, yaw, length, width; }
        [System.Serializable] class Level { public Item[] items; }

        [MenuItem("Tools/Hole Dev/Generated Levels/Walls From Json (open scene)")]
        static void WallsFromJson()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var file = JsonFor(scene.name);
            if (file == null) { Debug.LogWarning("[Walls] no layout json for " + scene.name); return; }
            var want = JsonUtility.FromJson<Level>(File.ReadAllText(file)).items.Where(i => i.prefabId.StartsWith("wall_")).ToList();
            var have = Roots();
            if (want.Count != have.Count) { Debug.LogWarning($"[Walls] {have.Count} walls in the scene, {want.Count} in {file}: import the level instead"); return; }
            // Both in order round the island, then the turn of the list that puts each piece nearest its new place.
            float A(float x, float z) => Mathf.Atan2(z, x);
            want = want.OrderBy(i => A(i.x, i.z)).ToList();
            have = have.OrderBy(t => A(t.position.x, t.position.z)).ToList();
            int n = want.Count, best = 0; float bestCost = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                float cost = 0f;
                for (int i = 0; i < n; i++) { var w = want[(i + k) % n]; cost += (new Vector3(w.x, 0, w.z) - Flat(have[i].position)).sqrMagnitude; }
                if (cost < bestCost) { bestCost = cost; best = k; }
            }
            for (int i = 0; i < n; i++)
            {
                var w = want[(i + best) % n]; var t = have[i];
                Undo.RecordObject(t, "Walls from json");
                t.SetPositionAndRotation(new Vector3(w.x, w.y, w.z), Quaternion.Euler(0f, -w.yaw, 0f));
                // The model under it: length along its long side, height and thickness from width (as the importer).
                foreach (Transform c in t)
                {
                    if (!c.GetComponentInChildren<Renderer>()) continue;
                    Undo.RecordObject(c, "Walls from json");
                    float was = c.localScale.x;
                    c.localScale = new Vector3(w.length, w.width, w.width);
                    if (t.TryGetComponent<BoxCollider>(out var box) && was > 0f)
                    {
                        Undo.RecordObject(box, "Walls from json");
                        box.size = new Vector3(box.size.x * w.length / was, box.size.y, box.size.z);
                        box.center = new Vector3(box.center.x * w.length / was, box.center.y, box.center.z);
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Walls] {n} walls moved from {file}, mean move {Mathf.Sqrt(bestCost / n):F2} m");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        internal static string JsonFor(string sceneName)
        {
            // L_Map10_A -> map10_*/A_Natural/unity_level.json
            var m = System.Text.RegularExpressions.Regex.Match(sceneName, @"^L_Map(\d+[a-z]?)_([A-Z])$");
            if (!m.Success) return null;
            var root = "Docs/LevelData/LayoutDemo";
            var dir = Directory.GetDirectories(root, $"map{m.Groups[1].Value}_*").FirstOrDefault();
            var file = dir == null ? null : Path.Combine(dir, m.Groups[2].Value == "A" ? "A_Natural" : m.Groups[2].Value, "unity_level.json");
            return file != null && File.Exists(file) ? file : null;
        }
    }
}
