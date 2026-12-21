using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Top-down pictures of a level scene, one per layer of objects, to find what draws a stray shape.
    /// Temp/scene_shot.txt: first line the scene path, then lines "label|name prefix,name prefix" (objects whose own or
    /// parent's name starts with a prefix are drawn; "*" = everything). Writes Temp/sceneshot/&lt;label&gt;.png and
    /// Temp/scene_shot_log.txt. The scene is opened additively and closed again.
    /// </summary>
    public static class DevSceneShot
    {
        const int Size = 2048;

        [MenuItem("Tools/Hole Dev/Scene Layer Shots")]
        static void Run()
        {
            var lines = File.ReadAllLines("Temp/scene_shot.txt").Where(l => l.Trim().Length > 0).ToArray();
            var log = new StringBuilder();
            var already = EditorSceneManager.GetSceneByPath(lines[0].Trim());
            bool opened = !(already.IsValid() && already.isLoaded);
            var scene = opened ? EditorSceneManager.OpenScene(lines[0].Trim(), OpenSceneMode.Additive) : already;
            // Other open scenes stay out of the picture.
            var others = Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(UnityEngine.SceneManagement.SceneManager.GetSceneAt)
                .Where(s => s != scene && s.isLoaded).SelectMany(s => s.GetRootGameObjects()).SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).Where(r => r.enabled).ToList();
            foreach (var r in others) r.enabled = false;
            var camGo = new GameObject("ShotCamera");
            try
            {
                var rends = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                log.AppendLine($"bounds {b}");
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.z);
                var centre = b.center;
                // Optional Temp/scene_shot_area.txt "cx cz half": a closer square instead of the whole scene.
                if (File.Exists("Temp/scene_shot_area.txt"))
                {
                    var a = File.ReadAllText("Temp/scene_shot_area.txt").Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    centre = new Vector3(a[0], b.center.y, a[1]);
                    cam.orthographicSize = a[2];
                    log.AppendLine($"area {a[0]} {a[1]} half {a[2]}");
                }
                cam.transform.SetPositionAndRotation(new Vector3(centre.x, b.max.y + 50f, centre.z), Quaternion.Euler(90f, 0f, 0f));
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = b.size.y + 200f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                Directory.CreateDirectory("Temp/sceneshot");
                foreach (var line in lines.Skip(1))
                {
                    var parts = line.Split('|');
                    var prefixes = parts[1].Split(',').Select(s => s.Trim()).ToArray();
                    var states = rends.Select(r => r.enabled).ToArray();
                    int shown = 0;
                    foreach (var r in rends)
                    {
                        bool on = prefixes.Contains("*") || Matches(r.transform, prefixes);
                        r.enabled = on;
                        if (on) shown++;
                    }
                    var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
                    cam.targetTexture = rt;
                    var req = new RenderPipeline.StandardRequest { destination = rt };
                    if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prev;
                    cam.targetTexture = null;
                    RenderTexture.ReleaseTemporary(rt);
                    File.WriteAllBytes($"Temp/sceneshot/{parts[0]}.png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    for (int i = 0; i < rends.Length; i++) rends[i].enabled = states[i];
                    log.AppendLine($"{parts[0]}: {shown} renderers");
                }
                // Objects named in the "list" line: positions, to find one on the map.
                foreach (var r in rends.Where(r => r.name.StartsWith("rails") || r.name.StartsWith("GroundStrip")).Take(0)) log.AppendLine(r.name);
            }
            catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
            finally
            {
                Object.DestroyImmediate(camGo);
                foreach (var r in others) if (r) r.enabled = true;
                if (opened) EditorSceneManager.CloseScene(scene, true);
                File.WriteAllText("Temp/scene_shot_log.txt", log.ToString());
            }
        }

        static bool Matches(Transform t, string[] prefixes)
        {
            for (; t; t = t.parent)
                foreach (var p in prefixes) if (p.Length > 0 && t.name.StartsWith(p)) return true;
            return false;
        }
    }
}
