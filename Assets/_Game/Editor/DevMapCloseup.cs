using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// While playing: the loaded island alone, big, with no sea (transparent background), framed tight on the map.
    /// Writes Temp/map_top.png (straight down) and Temp/map_angle.png (slanted like the game camera), 4096 px on the long side.
    /// </summary>
    public static class DevMapCloseup
    {
        const int LongSide = 4096;
        const float Margin = 14f;

        [MenuItem("Tools/Hole Dev/Capture Map Only (Big)")]
        static void Capture()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.DebugHoles == null || gm.DebugHoles.Map == null) { Debug.LogError("[MapShot] no map loaded"); return; }
            var live = gm.DebugHoles.Map.Edibles.Where(e => e && e.gameObject.activeInHierarchy).ToList();
            if (live.Count == 0) { Debug.LogError("[MapShot] no edibles"); return; }
            var b = live[0].WorldBounds();
            foreach (var e in live) b.Encapsulate(e.WorldBounds());
            b.Expand(new Vector3(Margin * 2f, 0f, Margin * 2f));

            // Hide the sea so only the island is left.
            var hidden = new List<Renderer>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.enabled && r.sharedMaterial && r.sharedMaterial.shader.name == "Hole/Water") { r.enabled = false; hidden.Add(r); }

            var main = Camera.main;
            var go = new GameObject("MapShotCamera");
            var cam = go.AddComponent<Camera>();
            if (main) cam.CopyFrom(main);
            cam.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.orthographic = true;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 5000f;
            float shadow = QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = 0f;
            try
            {
                Shoot(cam, b, Quaternion.Euler(90f, 0f, 0f), "Temp/map_top.png");
                Shoot(cam, b, Quaternion.Euler(52f, 40f, 0f), "Temp/map_angle.png");
            }
            finally
            {
                QualitySettings.shadowDistance = shadow;
                foreach (var r in hidden) if (r) r.enabled = true;
                Object.DestroyImmediate(go);
            }
            Debug.Log($"[MapShot] {gm.DebugLevelName}: Temp/map_top.png, Temp/map_angle.png");
        }

        /// <summary>Orthographic shot from <paramref name="rot"/>, sized so the 8 corners of the bounds just fit.</summary>
        static void Shoot(Camera cam, Bounds b, Quaternion rot, string path)
        {
            var inv = Quaternion.Inverse(rot);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var p = inv * (c - b.center);
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            float w = max.x - min.x, h = max.y - min.y;
            int pw = w >= h ? LongSide : Mathf.RoundToInt(LongSide * w / h);
            int ph = w >= h ? Mathf.RoundToInt(LongSide * h / w) : LongSide;
            var mid = (min + max) * 0.5f;
            var centre = b.center + rot * new Vector3(mid.x, mid.y, 0f);
            cam.transform.SetPositionAndRotation(centre - rot * Vector3.forward * 1500f, rot);
            cam.orthographicSize = h * 0.5f;
            cam.aspect = (float)pw / ph;

            var rt = new RenderTexture(pw, ph, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
