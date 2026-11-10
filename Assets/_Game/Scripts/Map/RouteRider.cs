using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// A placed item that drives or walks a route of its own (generated levels): MapRuntime gives it a PathMover when
    /// the map loads. Unlike RouteSettings it does not spawn anything, so the item counts of the level stay as set.
    /// </summary>
    public class RouteRider : MonoBehaviour
    {
        [Tooltip("Route points in world space (height is ignored).")]
        public List<Vector3> Points = new List<Vector3>();
        [Tooltip("Index of the point the rider starts on.")]
        public int StartIndex;
        [Tooltip("Metres per second.")]
        public float Speed = 5f;
        [Tooltip("On: drive round (last point back to the first). Off: to the end, turn around, come back.")]
        public bool Loop = true;
        [Tooltip("Extra turn (degrees) when the model's nose points the other way along its long side.")]
        public float YawOffset;
        [Tooltip("Stop when a hole that can eat it is close in front.")]
        public bool BrakeForHoles = true;

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (Points.Count < 2) return;
            Gizmos.color = new Color(1f, .6f, .1f);
            int n = Loop ? Points.Count : Points.Count - 1;
            for (int i = 0; i < n; i++) Gizmos.DrawLine(Points[i] + Vector3.up * .2f, Points[(i + 1) % Points.Count] + Vector3.up * .2f);
        }
#endif
    }
}
