using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Size-up flash on the ground (reference video): a warm cream glow that blooms out around the rim and fades.
    /// One additive quad under the hole (Hole/Light Pool shader, so the hole itself stays black through it).
    /// </summary>
    public class SizeUpGlow : MonoBehaviour
    {
        public static Color GlowColor = new Color(1f, 0.9f, 0.6f);
        public const float Peak = 1.1f;
        static float Life => GameplayVFXProfile.I.SizeUp.GlowSeconds;

        static Material s_mat;
        static readonly int s_color = Shader.PropertyToID("_Color");
        static readonly int s_intensity = Shader.PropertyToID("_Intensity");
        static readonly int s_inner = Shader.PropertyToID("_Inner");

        Hole m_hole;
        Transform m_quad;
        MeshRenderer m_renderer;
        MaterialPropertyBlock m_block;
        float m_start;

        public static void Play(Hole hole)
        {
            if (!hole) return;
            var glow = hole.GetComponent<SizeUpGlow>();
            if (!glow) glow = hole.gameObject.AddComponent<SizeUpGlow>();
            glow.Begin(hole);
        }

        void Begin(Hole hole)
        {
            m_hole = hole;
            if (!m_quad && !Build()) return;
            m_start = Time.time;
            m_renderer.enabled = true;
            enabled = true;
            Update();
        }

        bool Build()
        {
            if (!s_mat)
            {
                var shader = Shader.Find("Hole/Light Pool");
                if (!shader) { Debug.LogWarning("[SizeUpGlow] Hole/Light Pool shader missing"); return false; }
                s_mat = new Material(shader) { name = "SizeUpGlow" };
            }
            var go = new GameObject("SizeUpGlow");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = NightMode.GroundQuad;
            m_renderer = go.AddComponent<MeshRenderer>();
            m_renderer.sharedMaterial = s_mat;
            m_renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_renderer.receiveShadows = false;
            m_block = new MaterialPropertyBlock();
            m_quad = go.transform;
            return true;
        }

        void Update()
        {
            float t = (Time.time - m_start) / Life;
            if (t >= 1f || !m_hole || !m_hole.Alive)
            {
                if (m_renderer) m_renderer.enabled = false;
                enabled = false;
                return;
            }
            // Quick bloom out, then a slow fade while it keeps spreading.
            float spread = 1f - (1f - t) * (1f - t);
            float fade = t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / 0.9f;
            float size = m_hole.Radius * Mathf.Lerp(1.5f, 2.6f, spread);
            m_quad.localPosition = Vector3.up * 0.05f;
            m_quad.localScale = new Vector3(size, 1f, size);
            m_block.SetColor(s_color, GlowColor);
            m_block.SetFloat(s_intensity, Peak * fade);
            m_block.SetFloat(s_inner, m_hole.Radius * 1.05f / size);
            m_renderer.SetPropertyBlock(m_block);
        }
    }
}
