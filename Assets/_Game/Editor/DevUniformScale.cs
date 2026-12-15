using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Items whose model is stretched or squashed (a drawn child, at any depth, of the item root with an uneven scale, e.g. dragged on
    /// one axis by hand) in the 5 level scenes. "Check" only lists them in Temp/uniform_scale.txt; "Fix" gives each such
    /// child its largest axis on all three (the model keeps its footprint and gets back its own shape), then fits the
    /// root's BoxCollider to the model again. Open scenes with unsaved changes are skipped.
    /// </summary>
    static class DevUniformScale
    {
        static readonly string[] Scenes = { "L_Map10_A", "L_Map2_A", "L_Map5_A", "L_Map8_A", "L_Map9_A" };

        [MenuItem("Tools/Hole Dev/Generated Levels/Uneven Model Scale Check")]
        static void Check() => Run(false);

        [MenuItem("Tools/Hole Dev/Generated Levels/Uneven Model Scale Fix")]
        static void Fix() => Run(true);

        static void Run(bool fix)
        {
            var sb = new StringBuilder();
            foreach (var name in Scenes)
            {
                var path = $"Assets/_Game/Levels/Generated/{name}.unity";
                var scene = EditorSceneManager.GetSceneByPath(path);
                bool wasOpen = scene.isLoaded;
                if (wasOpen && scene.isDirty && fix) { sb.AppendLine($"{name}: SKIPPED (open with unsaved changes)"); continue; }
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                int n = 0;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var tag in root.GetComponentsInChildren<ItemLevelTag>(true))
                {
                    var item = tag.transform;
                    foreach (var c in item.GetComponentsInChildren<Transform>(true).Where(t => t != item).ToList())
                    {
                        if (!c.GetComponentInChildren<Renderer>(true)) continue;
                        var s = c.localScale;
                        float max = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                        float min = Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                        if (min <= 0f || max / min < 1.01f) continue;
                        n++;
                        sb.AppendLine($"{name}\t{item.name}\t{c.name}\tscale={s:F2}\tat=({item.position.x:F1},{item.position.z:F1})");
                        if (!fix) continue;
                        c.localScale = new Vector3(Mathf.Sign(s.x), Mathf.Sign(s.y), Mathf.Sign(s.z)) * max;
                        var box = item.GetComponent<BoxCollider>();
                        if (box)
                        {
                            var b = LocalMeshBounds(item);
                            box.center = b.center;
                            box.size = b.size;
                        }
                    }
                }
                sb.AppendLine($"{name}: {n} uneven{(fix ? " fixed" : "")}");
                if (fix && n > 0) EditorSceneManager.SaveScene(scene);
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
            System.IO.File.WriteAllText("Temp/uniform_scale.txt", sb.ToString());
        }

        // Same as GeneratedLevelImporter.LocalMeshBounds: the model's box in the root's space.
        static Bounds LocalMeshBounds(Transform root)
        {
            var toLocal = root.worldToLocalMatrix;
            Bounds b = default;
            bool any = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var m = toLocal * mf.transform.localToWorldMatrix;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }
    }
}
