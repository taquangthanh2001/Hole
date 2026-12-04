using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// A ferris wheel that turns (asked 2026-12-04): on the stand (Frame), the Wheel child turns about its hub, and the
    /// cabins go round with it, hanging upright from their top. Built by ThemeFixBuilder (Build Ferris Wheel). Once the
    /// map has cut the wheel into parts the cabins are edibles of their own (the frame's DropOnFall); each stops when it
    /// starts to fall, and everything stops when the wheel does.
    /// </summary>
    public class FerrisSpin : MonoBehaviour
    {
        public Transform Wheel;
        [Tooltip("The hub's axis in this transform's space.")]
        public Vector3 Axis = Vector3.forward;
        public float DegreesPerSecond = 14f;

        /// <summary>Frames to wait for the map to cut the wheel into parts before turning the cabins as children.</summary>
        const int WaitFrames = 30;

        Edible m_main;
        // t: what moves (a cut-off cabin is a whole copy of the wheel with only its cabin left, its root at the stand's
        // foot); hang: from t to the point the cabin hangs from (its top), which goes round the hub.
        readonly List<(Transform t, Vector3 hang, Edible e)> m_cabins = new List<(Transform, Vector3, Edible)>();
        bool m_collected;
        int m_waited;

        bool Collect()
        {
            m_main = GetComponentInParent<Edible>();
            bool cut = m_main && m_main.DropOnFall != null;
            if (!cut && ++m_waited < WaitFrames) return false;
            m_collected = true;
            if (cut)
                foreach (var c in m_main.DropOnFall)
                {
                    if (!c) continue;
                    Transform seat = null;
                    foreach (var t in c.GetComponentsInChildren<Transform>(false))
                        if (t.name.StartsWith("Cabin")) { seat = t; break; }
                    if (seat) { m_cabins.Add((c.transform, Top(seat) - c.transform.position, c)); c.Carried = true; }
                }
            else if (transform.parent)
                foreach (Transform t in transform.parent)
                    if (t != transform && t.name.StartsWith("Cabin")) m_cabins.Add((t, Top(t) - t.position, null));
            return true;
        }

        static Vector3 Top(Transform seat)
        {
            var rs = seat.GetComponentsInChildren<Renderer>(false);
            if (rs.Length == 0) return seat.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return new Vector3(b.center.x, b.max.y, b.center.z);
        }

        void Update()
        {
            if (!Wheel) return;
            if (!m_collected && !Collect()) return;
            if (m_main && m_main.Current != Edible.State.Idle) return;
            float deg = DegreesPerSecond * Time.deltaTime;
            Wheel.localRotation = Quaternion.AngleAxis(deg, Axis) * Wheel.localRotation;
            var turn = Quaternion.AngleAxis(deg, transform.TransformDirection(Axis));
            var hub = Wheel.position;
            for (int i = 0; i < m_cabins.Count; i++)
            {
                var (t, hang, e) = m_cabins[i];
                if (!t || (e && e.Current != Edible.State.Idle)) continue;
                var p = t.position + hang;
                t.position += hub + turn * (p - hub) - p;
            }
        }
    }
}
