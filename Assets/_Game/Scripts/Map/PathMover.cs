using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Moves an idle edible (car / pedestrian) along a polyline. Stops for good as soon as a hole grabs it.
    /// </summary>
    public class PathMover : MonoBehaviour
    {
        List<Vector3> m_points;
        bool m_loop;
        float m_speed;
        int m_index;
        int m_dir = 1;
        Edible m_edible;
        Rigidbody m_body;
        float m_yawOffset;
        float m_height;
        float m_current;   // current speed (eases to 0 while braking)
        bool m_brake;
        float m_blockedFor;
        float m_passUntil;       // movers are driven through until then (a jam broken, see FixedUpdate)
        PathMover m_blocker;     // the mover in front it waits for, if any
        /// <summary>Waiting for another mover (not for a hole, a wall or a prop).</summary>
        public bool WaitingForMover => m_blocker && m_current <= 0f;
        static readonly RaycastHit[] s_hits = new RaycastHit[16];
        /// <summary>What stopped it last (for the dev dump), empty while driving.</summary>
        public string BlockedBy { get; private set; } = "";
        public float CurrentSpeed => m_current;
        /// <summary>On a route of its own (a road kept clear): wait only for other movers, not for what stands by the road.</summary>
        public bool OnlyMovers { get; set; }

        /// <summary>
        /// Something solid right in front (building, prop, another car or person)? Movers never drive through things.
        /// </summary>
        bool Blocked(Vector3 dir, out bool byMover)
        {
            byMover = false;
            var b = m_edible.WorldBounds();
            float width = Mathf.Min(b.size.x, b.size.z);
            float r = Mathf.Max(0.2f, width * 0.35f);
            float half = Mathf.Max(b.extents.x, b.extents.z);
            var origin = new Vector3(b.center.x, b.min.y + Mathf.Min(1f, b.size.y * 0.5f), b.center.z);
            float dist = Mathf.Max(0.1f, half - r + 0.4f + m_speed * 0.2f);
            int n = Physics.SphereCastNonAlloc(origin, r, dir, s_hits, dist, 1 << GameLayers.OnGround, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            BlockedBy = "";
            m_blocker = null;
            bool passMovers = Time.time < m_passUntil;
            for (int i = 0; i < n; i++)
            {
                var hit = s_hits[i];
                var rb = hit.collider.attachedRigidbody;
                if (rb == m_body) continue;
                if (hit.distance <= 0f && hit.point == Vector3.zero) continue; // already overlapping at start: ignore
                var mover = rb ? rb.GetComponent<PathMover>() : null;
                if (OnlyMovers && !mover) continue;
                if (mover && passMovers) continue;
                // Low things on the road (speed bumps, kerb pieces) are driven over, not waited for.
                if (hit.collider.bounds.max.y < b.min.y + 0.6f) continue;
                blocked = true;
                BlockedBy = (rb ? rb.name : hit.collider.name) + " @" + hit.point.ToString("F1");
                if (mover) { byMover = true; m_blocker = mover; }
            }
            return blocked;
        }

        /// <summary>
        /// loop: null = guess from the shape (ends close together). start: a point on the segment that ends at
        /// startIndex + 1 (default: exactly on point startIndex). brake: stop for holes that could eat it.
        /// </summary>
        public void Init(Edible edible, List<Vector3> points, float speed, int startIndex, float yawOffset,
                         bool? loop = null, Vector3? start = null, bool brake = false)
        {
            m_edible = edible;
            m_body = edible.Body;
            m_body.interpolation = RigidbodyInterpolation.Interpolate; // moved every physics step: smooth it between steps
            m_points = points;
            m_speed = m_current = speed;
            m_loop = loop ?? Vector3.Distance(points[0], points[points.Count - 1]) < 8f;
            m_index = Mathf.Clamp(startIndex, 0, points.Count - 1);
            m_yawOffset = yawOffset;
            m_brake = brake;
            m_height = transform.position.y;
            var p = start ?? points[m_index];
            transform.position = new Vector3(p.x, m_height, p.z);
            m_body.position = transform.position;
            Advance();
            // Face the first target straight away.
            var to = m_points[m_index] - transform.position;
            to.y = 0;
            if (to.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(to.normalized) * Quaternion.Euler(0, m_yawOffset, 0);
                m_body.rotation = transform.rotation;
            }
        }

        /// <summary>Following who waits for whom leads back here, and no mover of that ring has a lower id.</summary>
        bool LowestInWaitingRing()
        {
            int id = GetInstanceID();
            var m = m_blocker;
            for (int i = 0; i < 24 && m; i++)
            {
                if (m == this) return true;
                if (!m.WaitingForMover || m.GetInstanceID() < id) return false;
                m = m.m_blocker;
            }
            return false;
        }

        /// <summary>A hole close in front that can swallow this mover.</summary>
        bool HoleAhead(Vector3 pos, Vector3 heading)
        {
            var hm = HoleManager.Active;
            if (!hm) return false;
            foreach (var h in hm.Holes)
            {
                if (!h || !h.Alive || h.Capacity < m_edible.SwallowSize) continue;
                var d = h.Position - pos;
                d.y = 0;
                float dist = d.magnitude;
                if (dist < h.Radius + 6f && dist > 0.01f && Vector3.Dot(d / dist, heading) > 0.35f) return true;
            }
            return false;
        }

        void Advance()
        {
            m_index += m_dir;
            if (m_index >= m_points.Count)
            {
                if (m_loop) m_index = 0;
                else { m_dir = -1; m_index = m_points.Count - 2; }
            }
            else if (m_index < 0)
            {
                m_dir = 1;
                m_index = 1;
            }
        }

        void FixedUpdate()
        {
            if (m_edible.Current != Edible.State.Idle)
            {
                Destroy(this);
                return;
            }
            var target = m_points[m_index];
            target.y = m_height;
            var pos = m_body.position;
            var to = target - pos;
            to.y = 0;
            bool hasDir = to.sqrMagnitude > 0.001f;
            bool obstacle = false, byMover = false;
            if (hasDir) obstacle = Blocked(to.normalized, out byMover);
            if (obstacle)
            {
                m_current = 0f;
                m_blockedFor += Time.fixedDeltaTime;
                // On a back-and-forth route: turn around instead of waiting forever (face to face with another
                // mover, or a route that runs up against something).
                if (!m_loop && m_blockedFor > 2.5f)
                {
                    m_dir = -m_dir;
                    m_index = Mathf.Clamp(m_index + m_dir, 0, m_points.Count - 1);
                    m_blockedFor = 0f;
                }
                // A jam on loops (2026-12-07, the park's bumper cars stuck in the middle crossing, each waiting for the
                // next one round): in a ring of movers all waiting for each other, the one with the lowest id drives
                // through the others for a moment. A queue behind a car that waits for something else (a hole in front)
                // is no ring and keeps waiting.
                else if (m_loop && byMover && m_blockedFor > 1.5f && LowestInWaitingRing())
                {
                    m_passUntil = Time.time + 1.5f;
                    m_blockedFor = 0f;
                }
            }
            else
            {
                m_blockedFor = 0f;
                bool stop = m_brake && hasDir && HoleAhead(pos, to.normalized);
                m_current = Mathf.MoveTowards(m_current, stop ? 0f : m_speed, m_speed * 2f * Time.fixedDeltaTime);
            }
            float step = m_current * Time.fixedDeltaTime;
            if (to.magnitude <= step)
            {
                pos = target;
                Advance();
            }
            else pos += to.normalized * step;

            if (to.sqrMagnitude > 0.001f)
            {
                var want = Quaternion.LookRotation(to.normalized) * Quaternion.Euler(0, m_yawOffset, 0);
                m_body.MoveRotation(Quaternion.RotateTowards(m_body.rotation, want, 240f * Time.fixedDeltaTime));
            }
            m_body.MovePosition(pos);
            m_edible.InvalidateBounds();
        }
    }
}
