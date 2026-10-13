using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dev-only: dumps a structural summary of the open scene to Temp/scene_report.txt.
public static class DevSceneAnalyzer
{
    [MenuItem("Tools/Hole Dev/Analyze Open Scene")]
    public static void Analyze()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine($"Scene {scene.path}");
        foreach (var root in scene.GetRootGameObjects())
            Dump(root.transform, 0, 3, sb);

        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
        sb.AppendLine($"\nTotal transforms: {all.Count}");
        sb.AppendLine($"Renderers: {all.Count(t => t.GetComponent<Renderer>())}");
        foreach (var g in all.SelectMany(t => t.GetComponents<Collider>()).GroupBy(c => c.GetType().Name))
            sb.AppendLine($"Collider {g.Key}: {g.Count()} (trigger {g.Count(c => c.isTrigger)})");
        sb.AppendLine($"Rigidbodies: {all.Count(t => t.GetComponent<Rigidbody>())}");
        foreach (var g in all.GroupBy(t => LayerMask.LayerToName(t.gameObject.layer)))
            sb.AppendLine($"Layer '{g.Key}': {g.Count()}");
        sb.AppendLine($"Static objects: {all.Count(t => t.gameObject.isStatic)}");

        // Largest renderers by footprint
        sb.AppendLine("\nTop 40 renderers by bounds size:");
        foreach (var r in all.Select(t => t.GetComponent<Renderer>()).Where(r => r).OrderByDescending(r => r.bounds.size.magnitude).Take(40))
            sb.AppendLine($"  {Path(r.transform)}  size={r.bounds.size}  center={r.bounds.center}  layer={LayerMask.LayerToName(r.gameObject.layer)} col={(r.GetComponent<Collider>() ? r.GetComponent<Collider>().GetType().Name : "-")}");

        // Prefab sources histogram
        sb.AppendLine("\nTop prefab sources:");
        foreach (var g in all.Where(t => PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
                     .GroupBy(t => AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)))
                     .OrderByDescending(g => g.Count()).Take(60))
            sb.AppendLine($"  {g.Count(),4}  {g.Key}");

        var b = new Bounds();
        bool init = false;
        foreach (var r in all.Select(t => t.GetComponent<Renderer>()).Where(r => r))
        {
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }
        sb.AppendLine($"\nScene bounds: {b}");

        File.WriteAllText("Temp/scene_report.txt", sb.ToString());
        Debug.Log("[DevSceneAnalyzer] wrote Temp/scene_report.txt");
    }

    [MenuItem("Tools/Hole Dev/Deep Dump Arena")]
    public static void DeepDump()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        var arena = scene.GetRootGameObjects().Select(r => r.transform.Find("Arena")).FirstOrDefault(a => a);
        foreach (Transform section in arena)
        {
            sb.AppendLine($"=== {section.name}");
            int maxD = section.name == "FallingObjects" ? 2 : 5;
            Dump(section, 0, maxD, sb);
        }

        // Detailed sample of a few falling objects
        var falling = arena.Find("FallingObjects");
        sb.AppendLine("\n=== Rigidbody samples");
        foreach (var rb in falling.GetComponentsInChildren<Rigidbody>(true).Take(6))
        {
            sb.AppendLine($"{Path(rb.transform)} mass={rb.mass} kin={rb.isKinematic} grav={rb.useGravity} interp={rb.interpolation} constraints={rb.constraints}");
            foreach (var c in rb.GetComponentsInChildren<Collider>(true))
                sb.AppendLine($"   col {c.GetType().Name} on {c.name} trig={c.isTrigger} bounds={c.bounds.size}");
            foreach (var r in rb.GetComponentsInChildren<Renderer>(true))
                sb.AppendLine($"   rend {r.name} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name : "null"))}");
        }

        var ground = arena.Find("Ground");
        sb.AppendLine("\n=== Ground details");
        foreach (var t in ground.GetComponentsInChildren<Transform>(true))
        {
            var r = t.GetComponent<Renderer>(); var c = t.GetComponent<Collider>();
            sb.AppendLine($"{Path(t)} L={LayerMask.LayerToName(t.gameObject.layer)} rend={(r ? r.bounds.size + " " + string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name : "null")) : "-")} col={(c ? c.GetType().Name + " " + c.bounds.size : "-")}");
        }

        sb.AppendLine("\n=== All non-rigidbody colliders");
        foreach (var c in arena.GetComponentsInChildren<Collider>(true).Where(c => !c.attachedRigidbody))
            sb.AppendLine($"{Path(c.transform)} {c.GetType().Name} trig={c.isTrigger} L={LayerMask.LayerToName(c.gameObject.layer)} b={c.bounds.center}/{c.bounds.size}");

        sb.AppendLine("\n=== Falling object names histogram");
        foreach (var g in falling.GetComponentsInChildren<Rigidbody>(true)
                     .GroupBy(rb => System.Text.RegularExpressions.Regex.Replace(rb.name, @"[\s_\(\)\d]+(copy)?[\s_\(\)\d]*$", ""))
                     .OrderByDescending(g => g.Count()))
        {
            var b = g.First().GetComponentsInChildren<Renderer>().Select(r => r.bounds).DefaultIfEmpty().Aggregate((a, x) => { a.Encapsulate(x); return a; });
            sb.AppendLine($"  {g.Count(),4}  {g.Key}  size={b.size}");
        }

        File.WriteAllText("Temp/arena_report.txt", sb.ToString());
        Debug.Log("[DevSceneAnalyzer] wrote Temp/arena_report.txt");
    }

    [MenuItem("Tools/Hole Dev/Survey All Maps")]
    public static void SurveyMaps()
    {
        var sb = new StringBuilder();
        var groundMats = new HashSet<string>();
        foreach (var path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var arena = roots.Select(r => r.transform.Find("Arena")).FirstOrDefault(a => a);
            if (!arena) { sb.AppendLine($"{path}: NO ARENA (roots: {string.Join(",", roots.Select(r => r.name))})"); continue; }
            var fo = arena.Find("FallingObjects");
            var ground = arena.Find("Ground");
            var gc = arena.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GroundCollider");
            var rbs = fo ? fo.GetComponentsInChildren<Rigidbody>(true) : new Rigidbody[0];
            var spawns = arena.Find("SpawnPoints")?.GetComponentsInChildren<Transform>(true).Length ?? 0;
            var gcb = gc ? gc.GetComponent<Collider>()?.bounds : null;
            int missingMesh = arena.GetComponentsInChildren<MeshFilter>(true).Count(m => !m.sharedMesh);
            var cats = fo ? string.Join(",", fo.GetChild(0).Cast<Transform>().Select(c => $"{c.name}:{c.GetComponentsInChildren<Rigidbody>(true).Length}")) : "";
            sb.AppendLine($"{path}\n   rb={rbs.Length} spawns={spawns} groundCol={(gcb.HasValue ? gcb.Value.ToString() : "NONE")} missingMesh={missingMesh}\n   cats={cats}");
            if (ground)
                foreach (var r in ground.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) if (m) groundMats.Add(AssetDatabase.GetAssetPath(m) + " | " + m.shader.name);
        }
        sb.AppendLine("\nGround materials:");
        foreach (var m in groundMats) sb.AppendLine("  " + m);
        File.WriteAllText("Temp/maps_report.txt", sb.ToString());
        Debug.Log("[DevSceneAnalyzer] wrote Temp/maps_report.txt");
    }

    static void Dump(Transform t, int depth, int maxDepth, StringBuilder sb)
    {
        var comps = string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
        sb.AppendLine($"{new string(' ', depth * 2)}{t.name} [{t.childCount}] L={LayerMask.LayerToName(t.gameObject.layer)} pos={t.position} {comps}");
        if (depth >= maxDepth) return;
        var groups = t.Cast<Transform>().GroupBy(c => System.Text.RegularExpressions.Regex.Replace(c.name, @"[\s_\(\)\d]+$", ""));
        foreach (var g in groups)
        {
            if (g.Count() > 3)
            {
                sb.AppendLine($"{new string(' ', (depth + 1) * 2)}{g.Key} x{g.Count()}");
                Dump(g.First(), depth + 1, Mathf.Min(maxDepth, depth + 2), sb);
            }
            else foreach (var c in g) Dump(c, depth + 1, maxDepth, sb);
        }
    }

    static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;
}
