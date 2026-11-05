#if UNITY_EDITOR
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Editor-only movement test (Tools/Hole Dev/Movement Probe): drives the player hole with scripted joystick input
    /// (start, stop, reverse, 90° turn, circle, half stick) at size 1 and size 8, and writes per-frame hole speed and
    /// on-screen drift to Temp/movement_probe.csv plus a summary to the console.
    /// </summary>
    public class MovementProbe : MonoBehaviour
    {
        GameManager m_gm;
        Hole m_hole;
        Camera m_cam;
        readonly StringBuilder m_csv = new StringBuilder("size,phase,t,inX,inY,posX,posZ,speed,dirDeg,viewX,viewY\n");
        readonly StringBuilder m_summary = new StringBuilder();
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Run()
        {
            var go = new GameObject("MovementProbe");
            go.AddComponent<MovementProbe>();
        }

        IEnumerator Start()
        {
            m_gm = GameManager.Instance;
            m_hole = m_gm.DebugHoles.Player;
            m_cam = Camera.main;
            foreach (int size in new[] { 1, 8 })
            {
                if (size > 1) { m_hole.ForceLevel(size); yield return Phase(size, "grow", 2.5f, _ => Vector2.zero); }
                float max = m_hole.MoveSpeed;
                m_summary.AppendLine($"--- size {m_hole.SizeLevel}: radius {m_hole.Radius:0.00} m, top speed {max:0.00} m/s ({max / (m_hole.Radius * 2f):0.0} hole widths/s)");
                yield return Phase(size, "rest", 0.6f, _ => Vector2.zero);
                var rest = View();

                var accel = new Track(); yield return Phase(size, "accel", 1.2f, _ => Vector2.right, accel);
                m_summary.AppendLine($"start: 90% speed after {accel.TimeTo(0.9f * max) * 1000f:0} ms; hole on screen after 1.2 s of running: {(View().x - rest.x) * 100f:+0.0;-0.0}% of width from rest (+ = ahead of centre, - = behind it, more road visible)");
                m_summary.AppendLine($"screen speed: the world scrolls {max / ViewWidth() * 100f:0}% of the screen width per second");
                var stop = new Track(); yield return Phase(size, "stop", 0.8f, _ => Vector2.zero, stop);
                m_summary.AppendLine($"stop: under 10% speed after {stop.TimeBelow(0.1f * max) * 1000f:0} ms, slides {stop.Distance:0.00} m ({stop.Distance / (m_hole.Radius * 2f):0.00} hole widths)");

                yield return Phase(size, "run", 0.6f, _ => Vector2.right);
                var rev = new Track(); yield return Phase(size, "reverse", 0.8f, _ => Vector2.left, rev);
                m_summary.AppendLine($"reverse: moving the new way at 90% after {rev.TimeToDir(Vector2.left, 0.9f * max) * 1000f:0} ms");

                yield return Phase(size, "run", 0.6f, _ => Vector2.right);
                var turn = new Track(); yield return Phase(size, "turn90", 0.8f, _ => Vector2.up, turn);
                m_summary.AppendLine($"90° turn: on the new heading (within 10°) after {turn.TimeToHeading(90f, 10f) * 1000f:0} ms");

                var circle = new Track(); yield return Phase(size, "circle", 3f, t => new Vector2(Mathf.Cos(t * Mathf.PI), Mathf.Sin(t * Mathf.PI)), circle);
                m_summary.AppendLine($"circle (stick turning 90°/s): mean speed {circle.MeanSpeed / max * 100f:0}% of top");

                var half = new Track(); yield return Phase(size, "halfstick", 1.2f, _ => new Vector2(0.5f, 0f), half);
                m_summary.AppendLine($"half stick (0.5): steady speed {half.LastSpeed / max * 100f:0}% of top");
                yield return Phase(size, "rest", 0.5f, _ => Vector2.zero);
            }
            m_gm.DebugInputOverride = null;
            File.WriteAllText("Temp/movement_probe.csv", m_csv.ToString());
            File.WriteAllText("Temp/movement_probe.txt", m_summary.ToString());
            Debug.Log("[MovementProbe]\n" + m_summary);
            Destroy(gameObject);
        }

        Vector2 View() => m_cam.WorldToViewportPoint(m_hole.Position);

        /// <summary>World width the screen shows at the hole's distance.</summary>
        float ViewWidth()
        {
            float d = Vector3.Distance(m_cam.transform.position, m_hole.Position);
            return 2f * d * Mathf.Tan(m_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * m_cam.aspect;
        }

        static float Drift(Vector2 rest, Vector2 view) => Mathf.Abs(view.x - rest.x) * 100f;

        class Track
        {
            public readonly System.Collections.Generic.List<(float t, float speed, Vector2 vel)> S = new System.Collections.Generic.List<(float, float, Vector2)>();
            public float Distance;
            public Vector2 MaxView;
            float m_maxDrift = -1f;
            public void Add(float t, Vector2 vel, float step, Vector2 view, Vector2 rest)
            {
                S.Add((t, vel.magnitude, vel));
                Distance += step;
                float d = Mathf.Abs(view.x - rest.x);
                if (d > m_maxDrift) { m_maxDrift = d; MaxView = view; }
            }
            public float TimeTo(float speed) { foreach (var s in S) if (s.speed >= speed) return s.t; return float.NaN; }
            public float TimeBelow(float speed) { foreach (var s in S) if (s.speed <= speed) return s.t; return float.NaN; }
            public float TimeToDir(Vector2 dir, float speed) { foreach (var s in S) if (Vector2.Dot(s.vel, dir) >= speed) return s.t; return float.NaN; }
            public float TimeToHeading(float deg, float tol)
            {
                foreach (var s in S)
                    if (s.speed > 0.5f && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(s.vel.y, s.vel.x) * Mathf.Rad2Deg, deg)) <= tol) return s.t;
                return float.NaN;
            }
            public float MeanSpeed { get { float sum = 0; foreach (var s in S) sum += s.speed; return S.Count > 0 ? sum / S.Count : 0; } }
            public float LastSpeed => S.Count > 0 ? S[S.Count - 1].speed : 0;
        }

        Vector2 m_rest;

        IEnumerator Phase(int size, string name, float seconds, System.Func<float, Vector2> input, Track track = null)
        {
            if (name == "rest") m_rest = View();
            var last = m_hole.Position;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                var stick = input(t);
                m_gm.DebugInputOverride = stick;
                yield return null;
                var p = m_hole.Position;
                var d = new Vector2(p.x - last.x, p.z - last.z);
                last = p;
                // Along the screen axes, the same axes as the stick.
                var ground = new Vector3(d.x, 0f, d.y) / Mathf.Max(Time.deltaTime, 1e-4f);
                var vel = new Vector2(Vector3.Dot(ground, HoleCameraController.ScreenRight), Vector3.Dot(ground, HoleCameraController.ScreenUp));
                var view = View();
                track?.Add(t + Time.deltaTime, vel, d.magnitude, view, m_rest);
                m_csv.Append(string.Format(Inv, "{0},{1},{2:0.000},{3:0.00},{4:0.00},{5:0.000},{6:0.000},{7:0.000},{8:0},{9:0.0000},{10:0.0000}\n",
                    size, name, t, stick.x, stick.y, p.x, p.z, vel.magnitude, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg, view.x, view.y));
            }
        }
    }
}
#endif
