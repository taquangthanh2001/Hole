using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoleGame
{
    /// <summary>
    /// High-angle perspective camera on the player hole: fixed pitch and yaw, follows translation only, zooms out as the
    /// hole grows. Also drives camera shake and keeps the shadow distance matched to the zoom.
    /// Values come from the reference video, see Docs/GameplayReconstruction/JoystickCamera/Analysis.md.
    /// </summary>
    public class HoleCameraController : MonoBehaviour
    {
        [Header("View")]
        [Tooltip("Degrees down from the horizon.")]
        public float Pitch = 49f;
        [Tooltip("Degrees around the vertical. Never changes with the stick.")]
        public float Yaw = 40f;
        [Tooltip("Vertical field of view.")]
        public float FieldOfView = 75f;
        [Tooltip("Where the hole rests on screen, as fractions from the bottom left.")]
        public Vector2 ScreenTarget = new Vector2(0.5f, 0.49f);

        [Header("Zoom")]
        [Tooltip("Camera distance at radius 0. This pair keeps the visible street width of the earlier camera.")]
        public float BaseDistance = 12.8f;
        [Tooltip("Zoom-out per metre of hole radius.")]
        public float DistancePerRadius = 6.9f;
        public bool ZoomWithSize = true;
        public float ZoomSharpness = 2.5f;

        [Header("Follow")]
        [Tooltip("Seconds of lag behind the hole (time constant).")]
        public float FollowDamping = 0.07f;
        [Tooltip("Share of the screen width/height the hole may move in before the camera follows; 0 = none.")]
        public Vector2 DeadZone = Vector2.zero;
        [Tooltip("Seconds of travel the camera looks ahead of a moving hole; 0 = none (reference).")]
        public float LeadSeconds = 0f;
        [Tooltip("How fast the look-ahead swings to a new heading.")]
        public float LeadSharpness = 4f;

        [Header("Shadows")]
        [Tooltip("Shadow distance = camera distance x this (the far edge of the screen is further than the focus).")]
        public float ShadowDistanceFactor = 2.4f;
        [Tooltip("Cap on the shadow distance: past this the shadow pass draws most of the map for little visible gain.")]
        public float MaxShadowDistance = 70f;

        public Hole Target { get; set; }

        /// <summary>Set by the level intro: 1 and 0 are the gameplay view.</summary>
        public float DistanceScale { get; set; } = 1f;
        public float PitchOffset { get; set; }

        /// <summary>Ground direction that reads as "up" on screen. Use it to place things above or below a hole on screen.</summary>
        public static Vector3 ScreenUp { get; private set; } = Vector3.forward;
        /// <summary>Ground direction that reads as "right" on screen.</summary>
        public static Vector3 ScreenRight { get; private set; } = Vector3.right;

        /// <summary>Hole position minus camera focus while following, for the debug overlay.</summary>
        public Vector3 TrackingError => Target ? Target.Position - m_focus : Vector3.zero;

        float m_distance;
        Vector3 m_focus, m_lead;
        float m_shake, m_shakeTime, m_shakeDuration;
        Camera m_camera;
        UniversalRenderPipelineAsset m_pipeline;
        float m_originalShadowDistance = -1f;

        void Awake()
        {
            m_camera = GetComponent<Camera>();
            m_pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (m_pipeline) m_originalShadowDistance = m_pipeline.shadowDistance;
            UpdateAxes();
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
            if (!GameplayVFXProfile.I.Feedback.CameraShake) return;
            if (strength < m_shake * (1f - m_shakeTime / Mathf.Max(m_shakeDuration, 0.01f))) return;
            m_shake = strength;
            m_shakeDuration = duration;
            m_shakeTime = 0f;
        }

        float DesiredDistance() => BaseDistance + (ZoomWithSize ? Target.Radius : 1f) * DistancePerRadius;

        void UpdateAxes()
        {
            var yaw = Quaternion.Euler(0f, Yaw, 0f);
            ScreenUp = yaw * Vector3.forward;
            ScreenRight = yaw * Vector3.right;
        }

        void LateUpdate()
        {
            if (!Target) return;
            float dt = Time.deltaTime;
            UpdateAxes();
            m_lead = LeadSeconds > 0f
                ? Vector3.Lerp(m_lead, Target.Velocity * LeadSeconds, 1f - Mathf.Exp(-LeadSharpness * dt))
                : Vector3.zero;
            var error = Target.Position + m_lead - m_focus;
            error.y = Target.Position.y - m_focus.y;
            if (DeadZone != Vector2.zero) error = ApplyDeadZone(error);
            m_focus += error * (FollowDamping > 0f ? 1f - Mathf.Exp(-dt / FollowDamping) : 1f);
            m_distance = Mathf.Lerp(m_distance, DesiredDistance(), 1f - Mathf.Exp(-ZoomSharpness * dt));
            Apply();
        }

        /// <summary>Takes off the part of the error that stays inside the dead zone, measured along the screen axes.</summary>
        Vector3 ApplyDeadZone(Vector3 error)
        {
            float tan = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfHeight = m_distance * tan;
            float halfWidth = halfHeight * (m_camera ? m_camera.aspect : 0.5f);
            float x = Vector3.Dot(error, ScreenRight), z = Vector3.Dot(error, ScreenUp);
            x = Mathf.MoveTowards(x, 0f, DeadZone.x * halfWidth);
            z = Mathf.MoveTowards(z, 0f, DeadZone.y * halfHeight);
            return ScreenRight * x + ScreenUp * z + Vector3.up * error.y;
        }

        void Apply()
        {
            if (m_camera) m_camera.fieldOfView = FieldOfView;
            var rot = Quaternion.Euler(Pitch + PitchOffset, Yaw, 0f);
            // The ray through the screen target: the focus sits on it, at the zoom distance.
            float tan = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float aspect = m_camera ? m_camera.aspect : 0.5f;
            var ray = new Vector3((ScreenTarget.x * 2f - 1f) * tan * aspect, (ScreenTarget.y * 2f - 1f) * tan, 1f);
            var pos = m_focus - rot * ray * (m_distance * DistanceScale);
            if (m_shake > 0f && m_shakeTime < m_shakeDuration)
            {
                m_shakeTime += Time.unscaledDeltaTime;
                float k = 1f - m_shakeTime / m_shakeDuration;
                float t = Time.unscaledTime * 38f;
                var offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, 0f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f;
                pos += rot * offset * (m_shake * k * k * (1f + m_distance * 0.04f));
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
