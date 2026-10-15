using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Tilted top-down camera that follows the player hole and zooms out as it grows.
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        public float Pitch = 52f;
        public float BaseDistance = 23f;
        public float DistancePerRadius = 6.5f;
        public float FollowSharpness = 8f;
        public float ZoomSharpness = 2.5f;
        [Tooltip("Shift the look point forward so the hole sits a bit below screen centre.")]
        public float LookAhead = 1.1f;

        public Hole Target { get; set; }
        float m_distance;
        Vector3 m_focus;

        public void Snap()
        {
            if (!Target) return;
            m_focus = Target.Position;
            m_distance = DesiredDistance();
            Apply();
        }

        float DesiredDistance() => BaseDistance + Target.Radius * DistancePerRadius;

        void LateUpdate()
        {
            if (!Target) return;
            float dt = Time.deltaTime;
            m_focus = Vector3.Lerp(m_focus, Target.Position, 1f - Mathf.Exp(-FollowSharpness * dt));
            m_distance = Mathf.Lerp(m_distance, DesiredDistance(), 1f - Mathf.Exp(-ZoomSharpness * dt));
            Apply();
        }

        void Apply()
        {
            var rot = Quaternion.Euler(Pitch, 0, 0);
            var look = m_focus + Vector3.forward * (LookAhead + m_distance * 0.06f);
            transform.SetPositionAndRotation(look - rot * Vector3.forward * m_distance, rot);
        }

        /// <summary>Orbit for the home screen.</summary>
        public void Orbit(Vector3 center, float distance, float angle)
        {
            var rot = Quaternion.Euler(45f, angle, 0);
            transform.SetPositionAndRotation(center - rot * Vector3.forward * distance, rot);
        }
    }
}
