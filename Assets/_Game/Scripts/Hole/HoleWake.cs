using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// A hole sailing on the sea (reference video): two foam ribbons trail behind its sides and spread out, and a
    /// pale foam ring hugs the rim. Off when the hole is over land. Two TrailRenderers and one additive quad.
    /// </summary>
    public class HoleWake : MonoBehaviour
    {
        public static Color WakeColor = new Color(0.85f, 0.95f, 1f, 0.6f);
        public static Color FoamColor = new Color(0.55f, 0.8f, 1f);
        public const float TrailSeconds = 1.6f, FoamIntensity = 0.45f;

        static Material s_trailMat, s_foamMat;
        static readonly int s_intensity = Shader.PropertyToID("_Intensity");
        static readonly int s_inner = Shader.PropertyToID("_Inner");
        static readonly int s_color = Shader.PropertyToID("_Color");

        Hole m_hole;
        TrailRenderer m_left, m_right;
        Transform m_foam;
        MeshRenderer m_foamRenderer;
        MaterialPropertyBlock m_block;
        Vector3 m_last, m_side = Vector3.right;
        float m_foamAmount;
        bool m_wasEmitting;
        Vector3 m_leftAt, m_rightAt;

        public static void Attach(Hole hole)
        {
            if (!hole || hole.GetComponent<HoleWake>()) return;
            hole.gameObject.AddComponent<HoleWake>().Build(hole);
        }

        void Build(Hole hole)
        {
            m_hole = hole;
            m_last = hole.Position;
            m_leftAt = m_rightAt = hole.Position;
            if (!s_trailMat)
            {
                var shader = Shader.Find("Hole/Wake");
                if (shader) s_trailMat = new Material(shader) { name = "HoleWake" };
                var pool = Shader.Find("Hole/Light Pool");
                if (pool) s_foamMat = new Material(pool) { name = "HoleWakeFoam" };
            }
            if (!s_trailMat || !s_foamMat) { Debug.LogWarning("[HoleWake] wake shaders missing"); enabled = false; return; }
            m_left = Trail("WakeL");
            m_right = Trail("WakeR");

            var go = new GameObject("WakeFoam");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = NightMode.GroundQuad;
            m_foamRenderer = go.AddComponent<MeshRenderer>();
            m_foamRenderer.sharedMaterial = s_foamMat;
            m_foamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_foamRenderer.receiveShadows = false;
            m_foamRenderer.enabled = false;
            m_foam = go.transform;
            m_block = new MaterialPropertyBlock();
        }

        TrailRenderer Trail(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            // Lie flat on the water: the ribbon faces along the transform's Z, which points down.
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = s_trailMat;
            t.alignment = LineAlignment.TransformZ;
            t.textureMode = LineTextureMode.Stretch;
            t.time = TrailSeconds;
            t.minVertexDistance = 0.4f;
            t.numCapVertices = 2;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.receiveShadows = false;
            // Narrow at the hole, fanning out and fading behind it like a bow wave.
            t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.6f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            t.colorGradient = g;
            t.emitting = false;
            return t;
        }

        void LateUpdate()
        {
            if (!m_hole) return;
            var p = m_hole.transform.position;
            var step = p - m_last;
            step.y = 0f;
            m_last = p;
            // Respawn / teleport: no ribbon across the map.
            if (step.sqrMagnitude > 25f) { m_left.Clear(); m_right.Clear(); }

            float speed = Time.deltaTime > 0f ? step.magnitude / Time.deltaTime : 0f;
            if (speed > 0.5f) m_side = Vector3.Slerp(m_side, Vector3.Cross(Vector3.up, step.normalized), Mathf.Min(1f, Time.deltaTime * 10f));

            float r = m_hole.Radius;
            bool onWater = m_hole.Alive && WaterShore.Sea && WaterShore.DistanceToLand(p) > r * 0.6f;
            bool emit = onWater && speed > 1f;
            // A trail always reaches its object, emitting or not: following the hole onto land drew a straight white band
            // from the shore to the hole, and two lines by its rim (user video 2026-12-16, "sọc trắng"). Off the water the
            // ribbons stay where they last were and fade there; back on it they start afresh.
            if (emit)
            {
                // A short stop on the water keeps the ribbon; coming back from land starts a new one (no band across).
                if (!m_wasEmitting && (p - m_leftAt).sqrMagnitude > r * r * 4f) { m_left.Clear(); m_right.Clear(); }
                var up = Vector3.up * 0.06f;
                m_leftAt = p + m_side * (r * 0.9f) + up;
                m_rightAt = p - m_side * (r * 0.9f) + up;
                m_left.widthMultiplier = m_right.widthMultiplier = 0.35f + r * 0.3f;
            }
            // Children of the hole: put back every frame, or they would ride along with it.
            m_left.transform.position = m_leftAt;
            m_right.transform.position = m_rightAt;
            m_left.emitting = m_right.emitting = emit;
            m_wasEmitting = emit;

            m_foamAmount = Mathf.MoveTowards(m_foamAmount, onWater ? 1f : 0f, Time.deltaTime * 3f);
            m_foamRenderer.enabled = m_foamAmount > 0.01f;
            if (m_foamRenderer.enabled)
            {
                float size = r * 1.5f;
                m_foam.localPosition = Vector3.up * 0.05f;
                m_foam.localScale = new Vector3(size, 1f, size);
                m_block.SetColor(s_color, FoamColor);
                m_block.SetFloat(s_intensity, FoamIntensity * m_foamAmount);
                m_block.SetFloat(s_inner, r * 1.02f / size);
                m_foamRenderer.SetPropertyBlock(m_block);
            }
        }
    }
}
