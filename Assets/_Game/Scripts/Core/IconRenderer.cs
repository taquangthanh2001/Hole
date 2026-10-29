using UnityEngine;
using UnityEngine.Rendering;

namespace HoleGame
{
    /// <summary>
    /// Goal icons drawn from the map's own 3D models (no icon art needed): copies the object's meshes far below the
    /// map on a layer only a temporary camera sees, renders them once into a transparent texture and makes a sprite.
    /// </summary>
    public static class IconRenderer
    {
        const int Layer = 30, Size = 160;
        static readonly Vector3 Stage = new Vector3(0f, -800f, 0f);
        static readonly int s_night = Shader.PropertyToID("_NightAmount");

        /// <summary>Icon of an edible (and the rest of its group, so a building floor shows the whole building).</summary>
        public static Sprite For(Edible e)
        {
            if (!e) return null;
            var root = new GameObject("IconStage");
            root.transform.position = Stage;
            var anchor = e.WorldBounds().center;
            var parts = e.Group != null ? e.Group.Members : new System.Collections.Generic.List<Edible> { e };
            Bounds bounds = default;
            bool any = false;
            foreach (var part in parts)
            {
                if (!part) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>(true))
                {
                    Mesh mesh = null;
                    if (r is MeshRenderer mr && mr.TryGetComponent<MeshFilter>(out var mf)) mesh = mf.sharedMesh;
                    else if (r is SkinnedMeshRenderer smr) { mesh = new Mesh(); smr.BakeMesh(mesh, true); }
                    if (!mesh) continue;
                    var copy = new GameObject(r.name);
                    copy.layer = Layer;
                    copy.transform.SetParent(root.transform, false);
                    // Same pose relative to the object, moved to the stage.
                    var m = r is SkinnedMeshRenderer ? Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one) : r.transform.localToWorldMatrix;
                    copy.transform.SetPositionAndRotation(m.GetPosition() - anchor + Stage, m.rotation);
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

            var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("IconCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.orthographic = true;
            cam.targetTexture = rt;
            // Three-quarter view from above, like the game camera.
            var rot = Quaternion.Euler(28f, -35f, 0f);
            float radius = bounds.extents.magnitude;
            cam.transform.SetPositionAndRotation(bounds.center - rot * Vector3.forward * (radius * 4f), rot);
            cam.orthographicSize = radius * 0.95f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = radius * 8f;

            float night = Shader.GetGlobalFloat(s_night);
            Shader.SetGlobalFloat(s_night, 0f);
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();
            Shader.SetGlobalFloat(s_night, night);

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Icon_" + e.name, wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(camGo);
            Object.Destroy(root);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
