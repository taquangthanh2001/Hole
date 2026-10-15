using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// A route drawn in the Level Designer: its CP_### children are the points, in order. MapRuntime spawns
    /// cars or people that drive/walk along it. Lives under Arena/Movables/CarPaths or CharacterPaths.
    /// </summary>
    public class RouteSettings : MonoBehaviour
    {
        public enum RouteKind { Cars, People }

        public RouteKind Kind = RouteKind.Cars;
        [Tooltip("On: drive round in a loop (last point back to the first). Off: go to the end, turn around, come back.")]
        public bool Loop = true;
        [Tooltip("Metres per second. Cars ~5.5, walking people ~1.4, running ~3.")]
        public float Speed = 5.5f;
        [Min(1)] public int Count = 3;
        [Tooltip("Cars stop when a hole that can eat them is close in front.")]
        public bool BrakeForHoles = true;
        [Tooltip("What travels on this route. Empty = random cars/people already in the map.")]
        public List<GameObject> Prefabs = new List<GameObject>();

        public List<Vector3> Points() =>
            transform.Cast<Transform>().Where(c => c.name.StartsWith("CP")).OrderBy(c => c.name).Select(c => c.position).ToList();

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            var pts = Points();
            if (pts.Count == 0) return;
            var col = Kind == RouteKind.Cars ? new Color(1f, 0.6f, 0.1f) : new Color(0.2f, 0.8f, 1f);
            UnityEditor.Handles.color = col;
            int segments = Loop ? pts.Count : pts.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                var a = pts[i] + Vector3.up * 0.15f;
                var b = pts[(i + 1) % pts.Count] + Vector3.up * 0.15f;
                UnityEditor.Handles.DrawAAPolyLine(5f, a, b);
                // Arrow heads every few metres show the direction of travel.
                var dir = (b - a);
                float len = dir.magnitude;
                if (len < 0.01f) continue;
                dir /= len;
                var side = Vector3.Cross(Vector3.up, dir) * 0.6f;
                for (float d = Mathf.Min(2f, len * 0.5f); d < len; d += 4f)
                {
                    var tip = a + dir * d;
                    UnityEditor.Handles.DrawAAPolyLine(5f, tip - dir * 1f + side, tip, tip - dir * 1f - side);
                }
            }
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(pts[0] + Vector3.up * 0.2f, 0.45f);
            Gizmos.color = Color.red;
            if (pts.Count > 1) Gizmos.DrawSphere(pts[pts.Count - 1] + Vector3.up * 0.2f, 0.35f);
            var label = $"{(Kind == RouteKind.Cars ? "Cars" : "People")} · {(Loop ? "loop" : "back & forth")} · {Speed:0.#} m/s · x{Count}";
            if (Prefabs.Count > 0) label += $" · {Prefabs.Count} types";
            UnityEditor.Handles.Label(pts[0] + Vector3.up * 1.5f, $"{name}\n{label}", UnityEditor.EditorStyles.whiteBoldLabel);
        }
#endif
    }
}
