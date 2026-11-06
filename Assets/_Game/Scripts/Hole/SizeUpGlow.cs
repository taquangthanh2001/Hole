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
        static float Peak => GameplayVFXProfile.I.SizeUp.GlowPeak;
        static Material s_ringMat;
        static readonly int s_ring = Shader.PropertyToID("_Ring");
        static readonly int s_width = Shader.PropertyToID("_Width");
        Transform m_ringQuad;
        MeshRenderer m_ringRenderer;
        MaterialPropertyBlock m_ringBlock;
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
            if (m_ringRenderer) m_ringRenderer.enabled = true;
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
            if (!s_ringMat)
            {
                var ringShader = Shader.Find("Hole/Shockwave");
                if (ringShader) s_ringMat = new Material(ringShader) { name = "SizeUpShockwave" };
            }
            if (s_ringMat)
            {
                var ring = new GameObject("SizeUpShockwave");
                ring.transform.SetParent(transform, false);
                ring.AddComponent<MeshFilter>().sharedMesh = NightMode.GroundQuad;
                m_ringRenderer = ring.AddComponent<MeshRenderer>();
                m_ringRenderer.sharedMaterial = s_ringMat;
                m_ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_ringRenderer.receiveShadows = false;
                m_ringBlock = new MaterialPropertyBlock();
                m_ringQuad = ring.transform;
            }
            return true;
        }

        /// <summary>Spreads out fast from the rim and thins away, on the ground around the hole.</summary>
        void UpdateRing()
        {
            if (!m_ringRenderer || !m_ringRenderer.enabled) return;
            var size = GameplayVFXProfile.I.SizeUp;
            float t = (Time.time - m_start) / size.ShockwaveSeconds;
            if (t >= 1f || !m_hole || !m_hole.Alive)
            {
                m_ringRenderer.enabled = false;
                return;
            }
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            float reach = m_hole.Radius * size.ShockwaveReach;
            float radius = Mathf.Lerp(m_hole.Radius * 1.25f, reach, ease);
            float quad = reach * 1.2f;
            m_ringQuad.localPosition = Vector3.up * 0.06f;
            m_ringQuad.localScale = new Vector3(quad, 1f, quad);
            m_ringBlock.SetColor(s_color, GlowColor);
            m_ringBlock.SetFloat(s_intensity, size.ShockwaveBrightness * (1f - t));
            m_ringBlock.SetFloat(s_ring, radius / quad);
            m_ringBlock.SetFloat(s_width, Mathf.Lerp(0.09f, 0.03f, t));
            m_ringRenderer.SetPropertyBlock(m_ringBlock);
        }

        void Update()
        {
            UpdateRing();
            float t = (Time.time - m_start) / Life;
            if (t >= 1f || !m_hole || !m_hole.Alive)
            {
                if (m_renderer) m_renderer.enabled = false;
                if (m_ringRenderer && m_ringRenderer.enabled) return;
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
