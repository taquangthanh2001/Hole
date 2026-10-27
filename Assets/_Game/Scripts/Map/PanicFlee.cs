using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// A standing person that runs away from a nearby hole big enough to eat them, then calms down.
    /// </summary>
    public class PanicFlee : MonoBehaviour
    {
        public static bool Enabled = true;
        /// <summary>How far outside the hole's rim people notice it.</summary>
        public static float Range = 5f;
        public static float RunSpeed = 3.2f;

        Edible m_edible;
        MapRuntime m_map;
        Animator m_animator;
        RuntimeAnimatorController m_calm;
        Vector3 m_dir;
        float m_nextCheck, m_runUntil;
        bool m_running;

        public void Init(Edible edible, MapRuntime map)
        {
            m_edible = edible;
            m_map = map;
            edible.Body.interpolation = RigidbodyInterpolation.Interpolate; // runs every physics step: smooth it between steps
            m_animator = GetComponentInChildren<Animator>();
            m_calm = m_animator ? m_animator.runtimeAnimatorController : null;
            m_nextCheck = Time.time + Random.value * 0.3f;
        }

        void FixedUpdate()
        {
            if (!m_edible || m_edible.Current != Edible.State.Idle)
            {
                // Being swallowed (or knocked loose): physics / the fall animation take over.
                if (m_edible && m_edible.Current != Edible.State.Idle) Destroy(this);
                return;
            }

            if (Time.time >= m_nextCheck)
            {
                m_nextCheck = Time.time + 0.2f + Random.value * 0.1f;
                var threat = NearestThreat();
                if (threat)
                {
                    var away = m_edible.Body.position - threat.Position;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                    away.y = 0f;
                    m_dir = away.normalized;
                    m_runUntil = Time.time + 1.2f;
                    if (!m_running) StartRunning();
                }
            }

            if (!m_running) return;
            if (Time.time > m_runUntil) { StopRunning(); return; }

            var pos = m_edible.Body.position;
            // Do not run through buildings, cars or other people: dodge left/right, or stand still if boxed in.
            if (Blocked(pos, m_dir))
            {
                bool found = false;
                foreach (var angle in s_dodges)
                {
                    var alt = Quaternion.Euler(0, angle, 0) * m_dir;
                    if (Blocked(pos, alt) || !m_map.IsOnGround(pos + alt * 0.6f)) continue;
                    m_dir = alt;
                    found = true;
                    break;
                }
                if (!found) return;
            }
            var step = m_dir * RunSpeed * Time.fixedDeltaTime;
            var next = pos + step;
            if (!m_map.IsOnGround(next))
            {
                // Edge of the map: slide along it instead of running into the void.
                var alt = Vector3.Cross(Vector3.up, m_dir);
                if (m_map.IsOnGround(pos + alt * RunSpeed * Time.fixedDeltaTime)) m_dir = alt;
                else if (m_map.IsOnGround(pos - alt * RunSpeed * Time.fixedDeltaTime)) m_dir = -alt;
                else return;
                next = pos + m_dir * RunSpeed * Time.fixedDeltaTime;
            }
            m_edible.Body.MovePosition(next);
            m_edible.Body.MoveRotation(Quaternion.RotateTowards(m_edible.Body.rotation, Quaternion.LookRotation(m_dir), 720f * Time.fixedDeltaTime));
            m_edible.InvalidateBounds();
        }

        static readonly float[] s_dodges = { 45f, -45f, 90f, -90f, 135f, -135f };
        static readonly RaycastHit[] s_hits = new RaycastHit[8];

        bool Blocked(Vector3 pos, Vector3 dir)
        {
            var origin = pos + Vector3.up * 0.9f;
            int n = Physics.SphereCastNonAlloc(origin, 0.3f, dir, s_hits, 0.7f, 1 << GameLayers.OnGround, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = s_hits[i];
                if (h.collider.attachedRigidbody == m_edible.Body) continue;
                if (h.distance <= 0f && h.point == Vector3.zero) continue;
                return true;
            }
            return false;
        }

        Hole NearestThreat()
        {
            var holes = HoleManager.Active ? HoleManager.Active.Holes : null;
            if (holes == null) return null;
            Hole best = null;
            float bestD = float.MaxValue;
            var me = m_edible.Body.position;
            foreach (var h in holes)
            {
                if (!h || !h.Alive || h.Capacity < m_edible.SwallowSize) continue;
                var d = h.Position - me;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < h.Radius + Range && dist < bestD) { bestD = dist; best = h; }
            }
            return best;
        }

        void StartRunning()
        {
            m_running = true;
            var set = CharacterAnimationSet.Current;
            if (m_animator && set) CharacterAnimationSet.Apply(m_animator, CharacterAnimationSet.Pick(set.Run));
        }

        void StopRunning()
        {
            m_running = false;
            if (m_animator && m_calm) CharacterAnimationSet.Apply(m_animator, m_calm);
        }
    }
}
