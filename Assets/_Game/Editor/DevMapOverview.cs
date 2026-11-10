using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// While playing: renders the whole loaded map from above (Temp/overview_top.png) and at a slant like the game camera
    /// (Temp/overview_angle.png), framed on the edible objects, plus their count and footprint in Temp/overview_stats.txt.
    /// </summary>
    public static class DevMapOverview
    {
        const int Width = 2400, Height = 1600;

        [MenuItem("Tools/Hole Dev/Capture Map Overview")]
        static void Capture()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.DebugHoles == null || gm.DebugHoles.Map == null) { Debug.LogError("[Overview] no map loaded"); return; }
            var map = gm.DebugHoles.Map;
            var live = map.Edibles.Where(e => e && e.gameObject.activeInHierarchy).ToList();
            if (live.Count == 0) { Debug.LogError("[Overview] no edibles"); return; }
            var b = live[0].WorldBounds();
            foreach (var e in live) b.Encapsulate(e.WorldBounds());
            b.Expand(new Vector3(20f, 0f, 20f));

            var main = Camera.main;
            var go = new GameObject("OverviewCamera");
            var cam = go.AddComponent<Camera>();
            if (main) cam.CopyFrom(main);
            cam.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.47f, .67f, .88f);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 5000f;
            float aspect = (float)Width / Height;
            float shadow = QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = 0f;

            // Straight down, north up.
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(b.extents.z, b.extents.x / aspect) * 1.03f;
            go.transform.SetPositionAndRotation(new Vector3(b.center.x, 800f, b.center.z), Quaternion.Euler(90f, 0f, 0f));
            Save(cam, "Temp/overview_top.png");

            // Slanted like the game camera (pitch 49, yaw 40), far enough to hold the whole map.
            cam.orthographic = false;
            cam.fieldOfView = 30f;
            // Temp/overview_angle.txt ("pitch yaw") overrides the game camera's angle, e.g. "55 0" to match a front-facing concept image.
            float pitch = 52f, yaw = 40f;
            if (File.Exists("Temp/overview_angle.txt"))
            {
                var p = File.ReadAllText("Temp/overview_angle.txt").Trim().Split(' ');
                pitch = float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture); yaw = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
            }
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            float radius = new Vector2(b.extents.x, b.extents.z).magnitude;
            float dist = radius / Mathf.Sin(cam.fieldOfView * .5f * Mathf.Deg2Rad) * .95f;
            go.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * dist, rot);
            Save(cam, "Temp/overview_angle.png");

            QualitySettings.shadowDistance = shadow;
            Object.DestroyImmediate(go);
            float foot = live.Sum(e => { var w = e.WorldBounds(); return w.size.x * w.size.z; });
            float area = (b.size.x - 40f) * (b.size.z - 40f);
            File.WriteAllText("Temp/overview_stats.txt",
                $"{gm.DebugLevelName}: {live.Count} edible pieces over {b.size.x - 40f:F0} x {b.size.z - 40f:F0} m ({area:F0} m2 box), {live.Count / area * 100f:F2} per 100 m2, footprints cover {foot / area:P0} of the box\n");
            Debug.Log("[Overview] " + File.ReadAllText("Temp/overview_stats.txt"));
        }

        static void Save(Camera cam, string path)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = (float)Width / Height;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
