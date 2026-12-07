using UnityEngine;
using UnityEngine.Rendering;

namespace HoleGame
{
    /// <summary>
    /// Goal icons drawn from the map's own 3D models (no icon art needed): copies the object's meshes far below the
    /// map on a layer only a temporary camera sees, renders them once into a transparent texture and makes a sprite.
    /// The model alone, as built (full mesh, not the lighter LOD copy the map may be drawing, not turned the way the map
    /// placed it), seen from in front so a person or an animal shows its face.
    /// </summary>
    public static class IconRenderer
    {
        const int Layer = 30, Size = 256, ProbeSize = 64;

        /// <summary>Yaw of the camera that looks at a built model's front (the Hyper3D models face this way).</summary>
        public static float FrontYaw = 180f;

        /// <summary>
        /// Camera angles tried for each icon (pitch, yaw from the front, weight): the one showing the most of the model
        /// wins. Since 2026-12-07 every icon is seen from the side, from the front and a little above (the user: some
        /// icons were side views, some from straight above). The old list: (12, 0, 1.3), (15, -25, 1.25),
        /// (15, 25, 1.25), (35, -25, 1.1), (35, 25, 1.1), (60, 0, 1), (88, 0, .95).
        /// </summary>
        static readonly (float pitch, float yaw, float weight)[] Views =
        {
            (15f, 0f, 1f),
        };

        /// <summary>"winter_cabin_08_F2" -> "winter_cabin_08": the floors of one building share it.</summary>
        static string BaseName(string n)
        {
            int i = n.LastIndexOf("_F", System.StringComparison.Ordinal);
            return i > 0 && i + 2 < n.Length && char.IsDigit(n[i + 2]) ? n.Substring(0, i) : n;
        }

        static Texture2D Render(Camera cam, Bounds bounds, float radius, Quaternion rot, int size)
        {
            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.transform.SetPositionAndRotation(bounds.center - rot * Vector3.forward * (radius * 4f), rot);
            cam.orthographicSize = radius * 1.02f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = radius * 8f;
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        /// <summary>Share of the pixels the model covers.</summary>
        static float Coverage(Texture2D tex)
        {
            var px = tex.GetPixels32();
            int n = 0;
            foreach (var c in px) if (c.a > 25) n++;
            return n / (float)px.Length;
        }

        /// <summary>Smallest square round the drawn pixels, plus a margin, kept inside the texture.</summary>
        static Rect OpaqueSquare(Texture2D tex, float margin)
        {
            int w = tex.width, h = tex.height, x0 = w, y0 = h, x1 = -1, y1 = -1;
            var px = tex.GetPixels32();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 25) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return new Rect(0, 0, w, h);
            float side = Mathf.Max(x1 - x0 + 1, y1 - y0 + 1) * (1f + 2f * margin);
            side = Mathf.Min(side, Mathf.Min(w, h));
            float cx = (x0 + x1 + 1) * 0.5f, cy = (y0 + y1 + 1) * 0.5f;
            float sx = Mathf.Clamp(cx - side * 0.5f, 0f, w - side), sy = Mathf.Clamp(cy - side * 0.5f, 0f, h - side);
            return new Rect(Mathf.Floor(sx), Mathf.Floor(sy), Mathf.Floor(side), Mathf.Floor(side));
        }
        static readonly Vector3 Stage = new Vector3(0f, -800f, 0f);
        static readonly int s_night = Shader.PropertyToID("_NightAmount");

        /// <summary>Icon of an edible (and the rest of its group, so a building floor shows the whole building).</summary>
        public static Sprite For(Edible e)
        {
            if (!e) return null;
            var root = new GameObject("IconStage");
            root.transform.position = Stage;
            // The model in its own axes: the edible root's position and turn taken off.
            var toModel = Matrix4x4.TRS(e.transform.position, e.transform.rotation, Vector3.one).inverse;
            // A building floor shows the whole building (its other floors); never what stands on or against it (a
            // group can hold those too: a Santa came out sitting in a gift box).
            var parts = new System.Collections.Generic.List<Edible> { e };
            // Only a floor brings the rest of its building: a pile (popcorn, gift boxes, snowballs) shows one piece, the
            // goal is about one item (asked 2026-12-04).
            bool floor = System.Text.RegularExpressions.Regex.IsMatch(e.name, @"_F\d+$");
            if (floor && e.Group != null)
                foreach (var m in e.Group.Members)
                    if (m && m != e && BaseName(m.name) == BaseName(e.name)) parts.Add(m);
            // A ride shows what hangs on it (a ferris wheel's cabins, a carousel's horses: cut off as edibles of their own).
            if (e.DropOnFall != null)
                foreach (var d in e.DropOnFall) if (d && d.Current == Edible.State.Idle) parts.Add(d);
            // A ride shows what hangs on it (a ferris wheel's cabins, a carousel's horses: cut off as edibles of their own,
            // asked 2026-12-04).
            if (e.DropOnFall != null)
                foreach (var d in e.DropOnFall) if (d && d.Current == Edible.State.Idle) parts.Add(d);
            Bounds bounds = default;
            bool any = false;
            foreach (var part in parts)
            {
                if (!part) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>(true))
                {
                    Mesh mesh = null;
                    if (r is MeshRenderer mr && mr.TryGetComponent<MeshFilter>(out var mf)) mesh = ModelLods.FullOf(mf.sharedMesh);
                    else if (r is SkinnedMeshRenderer smr) { mesh = new Mesh(); smr.BakeMesh(mesh, true); }
                    if (!mesh) continue;
                    var copy = new GameObject(r.name);
                    copy.layer = Layer;
                    copy.transform.SetParent(root.transform, false);
                    // Same pose relative to the object, moved to the stage.
                    var m = toModel * (r is SkinnedMeshRenderer ? Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one) : r.transform.localToWorldMatrix);
                    copy.transform.SetPositionAndRotation(m.GetPosition() + Stage, m.rotation);
                    copy.transform.localScale = m.lossyScale;
                    copy.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var cr = copy.AddComponent<MeshRenderer>();
                    cr.sharedMaterials = r.sharedMaterials;
                    cr.shadowCastingMode = ShadowCastingMode.Off;
                    cr.receiveShadows = false;
                    var b = cr.bounds;
                    if (!any) { bounds = b; any = true; } else bounds.Encapsulate(b);
                }
            }
            if (!any) { Object.Destroy(root); return null; }

            var camGo = new GameObject("IconCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.orthographic = true;
            float radius = bounds.extents.magnitude;
            float night = Shader.GetGlobalFloat(s_night);
            Shader.SetGlobalFloat(s_night, 0f);

            // The angle it is easiest to recognise from: the one showing the most of it (a seashell or a coin lying
            // flat is a sliver from the side, a Santa is a red dot from above). Three-quarter views get a small edge.
            Quaternion best = Quaternion.Euler(15f, FrontYaw, 0f);
            float bestScore = -1f;
            if (Views.Length == 1) best = Quaternion.Euler(Views[0].pitch, FrontYaw + Views[0].yaw, 0f);
            else foreach (var (pitch, yaw, weight) in Views)
            {
                var rot = Quaternion.Euler(pitch, FrontYaw + yaw, 0f);
                var probe = Render(cam, bounds, radius, rot, ProbeSize);
                float score = Coverage(probe) * weight;
                Object.Destroy(probe);
                if (score > bestScore) { bestScore = score; best = rot; }
            }
            var tex = Render(cam, bounds, radius, best, Size);
            Shader.SetGlobalFloat(s_night, night);
            // Hidden at once: Destroy waits for the end of the frame, and the next icon drawn in the same frame (the
            // second goal) showed this model too.
            root.SetActive(false);
            Object.Destroy(camGo);
            Object.Destroy(root);
            tex.name = "Icon_" + e.name;

            // Crop to the drawn pixels so the model fills the icon instead of a corner of it.
            var rect = OpaqueSquare(tex, 0.06f);
            return Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
