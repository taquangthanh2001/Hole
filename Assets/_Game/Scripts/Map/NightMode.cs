using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Night version of a map without real-time lights (mobile friendly):
    /// - Hole/Master Shader and Hole/Water dim everything to a blue night tint through two globals, while bright
    ///   saturated colours (neon trims, lit windows, lamp heads) keep their brightness as if they glowed;
    /// - every street lamp gets a warm light pool on the ground (one additive quad, removed when the lamp falls);
    /// - the camera clears to a night sky colour, and the sun / ambient go to dim moonlight for the few ripped
    ///   materials that use real lighting (the 5 km URP/Lit grass backdrop under some maps).
    /// Costs a few shader instructions and one transparent quad per lamp; no extra shader variants.
    /// </summary>
    public static class NightMode
    {
        public static Color Tint = new Color(0.30f, 0.34f, 0.62f);
        public static Color Sky = new Color(0.05f, 0.06f, 0.16f);
        public static Color LampColor = new Color(1f, 0.78f, 0.42f);
        public static float PoolRadius = 4f;
        public static Color Moon = new Color(0.55f, 0.65f, 1f), Ambient = new Color(0.10f, 0.12f, 0.24f);
        public const float MoonIntensity = 0.25f;

        static readonly int s_amount = Shader.PropertyToID("_NightAmount");
        static readonly int s_tint = Shader.PropertyToID("_NightTint");
        static readonly Dictionary<Edible, GameObject> s_pools = new Dictionary<Edible, GameObject>();
        static Material s_poolMat;
        static Mesh s_quad;
        static Camera s_camera;
        static CameraClearFlags s_oldFlags;
        static Color s_oldBackground;
        static bool s_hooked;
        static Light s_sun;
        static float s_oldSunIntensity;
        static Color s_oldSunColor, s_oldAmbient;
        static UnityEngine.Rendering.AmbientMode s_oldAmbientMode;

        public static bool Active { get; private set; }

        public static void Apply(MapRuntime map, Camera cam, bool night)
        {
            Clear();
            if (!night || map == null) return;
            Active = true;
            Shader.SetGlobalFloat(s_amount, 1f);
            Shader.SetGlobalColor(s_tint, Tint);
            if (cam)
            {
                s_camera = cam;
                s_oldFlags = cam.clearFlags;
                s_oldBackground = cam.backgroundColor;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Sky;
            }
            if (!s_hooked) { Edible.FallingStarted += OnFalling; s_hooked = true; }
            s_sun = RenderSettings.sun;
            if (s_sun)
            {
                s_oldSunIntensity = s_sun.intensity;
                s_oldSunColor = s_sun.color;
                s_sun.intensity = MoonIntensity;
                s_sun.color = Moon;
            }
            s_oldAmbientMode = RenderSettings.ambientMode;
            s_oldAmbient = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;

            int pools = 0;
            foreach (var e in map.Edibles)
                if (e && e.gameObject.activeInHierarchy && e.Current == Edible.State.Idle && IsLamp(e) && AddPool(e, map.GroundY)) pools++;
            Debug.Log($"[Night] on: {pools} lamp light pools");
        }

        public static void Clear()
        {
            Shader.SetGlobalFloat(s_amount, 0f);
            if (s_camera)
            {
                s_camera.clearFlags = s_oldFlags;
                s_camera.backgroundColor = s_oldBackground;
                s_camera = null;
            }
            foreach (var p in s_pools.Values) if (p) Object.Destroy(p);
            s_pools.Clear();
            if (Active)
            {
                if (s_sun) { s_sun.intensity = s_oldSunIntensity; s_sun.color = s_oldSunColor; }
                RenderSettings.ambientMode = s_oldAmbientMode;
                RenderSettings.ambientLight = s_oldAmbient;
            }
            s_sun = null;
            Active = false;
        }

        static bool IsLamp(Edible e)
        {
            var n = e.name.ToLowerInvariant();
            if (n.Contains("streetlight") || n.Contains("lightpost") || n.Contains("lamp") || n.Contains("light_post")) return true;
            foreach (Transform c in e.transform) if (c.name.Contains("street_lamp")) return true;
            return false;
        }

        static bool AddPool(Edible e, float groundY)
        {
            if (s_pools.ContainsKey(e)) return false;
            if (!s_poolMat)
            {
                var shader = Shader.Find("Hole/Light Pool");
                if (!shader) { Debug.LogWarning("[Night] Hole/Light Pool shader missing"); return false; }
                s_poolMat = new Material(shader) { name = "LampPool" };
                s_poolMat.SetColor("_Color", LampColor);
            }
            var b = e.WorldBounds();
            // Scene root in the map scene (unloads with it); lamps stand still until they fall, which removes it.
            var go = new GameObject("LampPool");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, e.gameObject.scene);
            float scale = PoolRadius * Mathf.Clamp(b.size.y / 3.5f, 0.7f, 1.6f);
            go.transform.SetPositionAndRotation(new Vector3(b.center.x, groundY + 0.04f, b.center.z), Quaternion.identity);
            go.transform.localScale = new Vector3(scale, 1f, scale);
            go.AddComponent<MeshFilter>().sharedMesh = GroundQuad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = s_poolMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            s_pools[e] = go;
            return true;
        }

        /// <summary>A lamp that starts falling into a hole takes its light with it.</summary>
        static void OnFalling(Edible e)
        {
            if (s_pools.TryGetValue(e, out var go))
            {
                if (go) Object.Destroy(go);
                s_pools.Remove(e);
            }
        }

        /// <summary>Flat 2x2 quad facing up, UV 0..1 (also the size-up glow).</summary>
        public static Mesh GroundQuad => s_quad ? s_quad : s_quad = BuildQuad();

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "LampPoolQuad" };
            m.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateBounds();
            return m;
        }
    }
}
