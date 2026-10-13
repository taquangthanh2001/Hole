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

        public void Init(Edible edible, List<Vector3> points, float speed, int startIndex, float yawOffset)
        {
            m_edible = edible;
            m_body = edible.Body;
            m_points = points;
            m_speed = speed;
            m_loop = Vector3.Distance(points[0], points[points.Count - 1]) < 8f;
            m_index = Mathf.Clamp(startIndex, 0, points.Count - 1);
            m_yawOffset = yawOffset;
            m_height = transform.position.y;
            var p = points[m_index];
            transform.position = new Vector3(p.x, m_height, p.z);
            m_body.position = transform.position;
            Advance();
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
            float step = m_speed * Time.fixedDeltaTime;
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
