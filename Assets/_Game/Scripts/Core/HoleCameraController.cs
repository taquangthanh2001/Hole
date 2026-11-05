using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoleGame
{
    /// <summary>
    /// Tilted top-down camera that follows the player hole and zooms out as it grows.
    /// Also drives camera shake and keeps the shadow distance matched to the zoom.
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        public float Pitch = 52f;
        public float BaseDistance = 26f;
        [Tooltip("Zoom-out per metre of hole radius: keeps a grown hole at roughly a third of the screen width.")]
        public float DistancePerRadius = 14f;
        public float FollowSharpness = 8f;
        [Tooltip("Seconds of travel the camera looks ahead of a moving hole, so more of what is coming is on screen.")]
        public float LeadSeconds = 0.45f;
        [Tooltip("How fast the look-ahead swings to a new heading (lower = calmer when reversing).")]
        public float LeadSharpness = 4f;
        public float ZoomSharpness = 2.5f;
        [Tooltip("Shift the look point forward so the hole sits a bit below screen centre.")]
        public float LookAhead = 1.1f;
        [Tooltip("Shadow distance = camera distance x this (the far edge of the screen is further than the focus).")]
        public float ShadowDistanceFactor = 1.9f;
        [Tooltip("Cap on the shadow distance: past this the shadow pass draws most of the map for little visible gain.")]
        public float MaxShadowDistance = 130f;

        public Hole Target { get; set; }
        float m_distance;
        Vector3 m_focus, m_lead;
        float m_shake, m_shakeTime, m_shakeDuration;
        UniversalRenderPipelineAsset m_pipeline;
        float m_originalShadowDistance = -1f;

        void Awake()
        {
            m_pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (m_pipeline) m_originalShadowDistance = m_pipeline.shadowDistance;
        }

        void OnDestroy()
        {
            // The pipeline is an asset: put its value back so play mode does not leave it changed.
            if (m_pipeline && m_originalShadowDistance > 0f) m_pipeline.shadowDistance = m_originalShadowDistance;
        }

        public void Snap()
        {
            if (!Target) return;
            m_focus = Target.Position;
            m_lead = Vector3.zero;
            m_distance = DesiredDistance();
            Apply();
        }

        /// <summary>Short positional shake (big swallow, kill, being eaten). Stronger calls override weaker ones.</summary>
        public void Shake(float strength, float duration = 0.25f)
        {
            if (strength < m_shake * (1f - m_shakeTime / Mathf.Max(m_shakeDuration, 0.01f))) return;
            m_shake = strength;
            m_shakeDuration = duration;
            m_shakeTime = 0f;
        }

        float DesiredDistance() => BaseDistance + Target.Radius * DistancePerRadius;

        void LateUpdate()
        {
            if (!Target) return;
            float dt = Time.deltaTime;
            // Look ahead along the hole's motion: the hole sits a little behind the centre while it runs.
            m_lead = Vector3.Lerp(m_lead, Target.Velocity * LeadSeconds, 1f - Mathf.Exp(-LeadSharpness * dt));
            m_focus = Vector3.Lerp(m_focus, Target.Position + m_lead, 1f - Mathf.Exp(-FollowSharpness * dt));
            m_distance = Mathf.Lerp(m_distance, DesiredDistance(), 1f - Mathf.Exp(-ZoomSharpness * dt));
            Apply();
        }

        void Apply()
        {
            var rot = Quaternion.Euler(Pitch, 0, 0);
            var look = m_focus + Vector3.forward * (LookAhead + m_distance * 0.06f);
            var pos = look - rot * Vector3.forward * m_distance;
            if (m_shake > 0f && m_shakeTime < m_shakeDuration)
            {
                m_shakeTime += Time.unscaledDeltaTime;
                float k = 1f - m_shakeTime / m_shakeDuration;
                float t = Time.unscaledTime * 38f;
                var offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, 0f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f;
                pos += rot * offset * (m_shake * k * k * (1f + m_distance * 0.02f));
            }
            transform.SetPositionAndRotation(pos, rot);
            if (m_pipeline) m_pipeline.shadowDistance = Mathf.Clamp(m_distance * ShadowDistanceFactor, 40f, MaxShadowDistance);
        }

        /// <summary>Orbit for the home screen.</summary>
        public void Orbit(Vector3 center, float distance, float angle)
        {
            var rot = Quaternion.Euler(45f, angle, 0);
            transform.SetPositionAndRotation(center - rot * Vector3.forward * distance, rot);
            if (m_pipeline) m_pipeline.shadowDistance = Mathf.Max(40f, distance * 1.8f);
        }
    }
}
