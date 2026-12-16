using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoleGame.EditorTools
{
    /// <summary>Read-only: every renderer lying low on the ground (top under 0.5 m) that is long and thin or flat and wide,
    /// with layer, shader, bounds and path, to find what flickers as a stripe on the ground. Writes Temp/thin_flat.txt.</summary>
    static class DevThinFlat
    {
        [MenuItem("Tools/Hole Dev/Dump Thin Flat Renderers")]
        static void Dump()
        {
            var sb = new StringBuilder();
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r is ParticleSystemRenderer) continue;
                        var b = r.bounds;
                        if (b.max.y > 0.5f || b.min.y < -3f) continue;
                        float lo = Mathf.Min(b.size.x, b.size.z), hi = Mathf.Max(b.size.x, b.size.z);
                        if (hi < 3f) continue;
                        if (r.name.StartsWith("GroundStrip")) continue;
                        string path = r.name; var t = r.transform.parent;
                        for (int k = 0; t && k < 4; k++, t = t.parent) path = t.name + "/" + path;
                        var mat = r.sharedMaterial;
                        sb.AppendLine($"{path} | {r.GetType().Name} on={r.enabled && r.gameObject.activeInHierarchy} layer={r.gameObject.layer} " +
                                      $"shader={(mat ? mat.shader.name : "-")} mat={(mat ? mat.name : "-")} q={(mat ? mat.renderQueue : 0)} " +
                                      $"min=({b.min.x:F2},{b.min.y:F3},{b.min.z:F2}) max=({b.max.x:F2},{b.max.y:F3},{b.max.z:F2})");
                    }
            }
            File.WriteAllText("Temp/thin_flat.txt", sb.ToString());
        }
    }
}
