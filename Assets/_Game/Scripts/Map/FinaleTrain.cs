using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// The toy train of the round's finale (asked 2026-12-03, Map 10 level 1 first). It drives a loop of the road all
    /// round, out of reach (no collider, no Edible). GameManager arms it once the goal is reached and the round is 2 minutes
    /// old (only the "CATCH THE TRAIN!" banner says so). When the player's hole touches the engine, the hole stops and an endless train runs along the
    /// road into it for StreamSeconds, each car worth more than the last; then the round is won.
    /// Model: Sketchfab "Toy Train" by studio.permeated, CC BY 4.0 (credit the author).
    /// </summary>
    public class FinaleTrain : MonoBehaviour
    {
        [Tooltip("The loop it drives (world, y ignored), in the driving direction.")]
        public List<Vector3> Points = new List<Vector3>();
        public float Speed = 4f;
        [Tooltip("Front to back: engine, then the cars. Their model is real size at Scale 1, front towards +Z.")]
        public GameObject[] Cars = new GameObject[0];
        public float Scale = 2f;
        public float Gap = .5f;
        [Tooltip("The cars run this high over the ground: on the rails' top (FinaleRails builds them).")]
        public float RideHeight = 0f;
        public float StreamSeconds = 10f;
        public int FirstPoints = 5, PointsStep = 1;
        [Tooltip("Once armed the train grows at its end, out of sight, up to this long (metres): it reads as endless.")]
        public float MaxLength = 420f;
        [Tooltip("Before it is armed the train gains a car every GrowEvery seconds (out of sight), up to GrowMaxLength metres.")]
        public float GrowEvery = 6f, GrowMaxLength = 220f;
        [Tooltip("Caught: the cars speed up from the train's own speed to this (m/s) over StreamSeconds.")]
        public float StreamTopSpeed = 45f;

        public bool Armed { get; private set; }
        public bool Streaming { get; private set; }

        readonly List<Transform> m_cars = new List<Transform>();
        readonly List<float> m_back = new List<float>();     // distance from the engine's front to each car's middle
        readonly List<float> m_len = new List<float>();
        int m_base, m_next = 1;                              // cars of the train itself; the next car type to add at the end
        float[] m_cum;
        float m_total, m_s, m_y, m_growT;

        void Start() => Build();

        /// <summary>A fresh round: the train back on the road, nothing armed, at the map's ground height.</summary>
        public void ResetRound(float groundY)
        {
            StopAllCoroutines();
            Streaming = Armed = false;
            m_y = groundY;
            // Back to the train itself: the cars added at its end and those of an earlier finale go (the track stays).
            for (int i = m_cars.Count - 1; i >= m_base && i >= 0; i--) { if (m_cars[i]) Destroy(m_cars[i].gameObject); m_cars.RemoveAt(i); m_back.RemoveAt(i); m_len.RemoveAt(i); }
            foreach (Transform c in transform) if (!m_cars.Contains(c) && c.name != "Rails") Destroy(c.gameObject);
            m_next = 1;
            m_growT = 0f;
            if (m_cum != null)
                for (int i = 0; i < m_cars.Count; i++)
                    if (!m_cars[i]) m_cars[i] = Spawn(Cars[i]);
                    else m_cars[i].localScale = Vector3.one * Scale;
            Build();
            if (m_cum != null) Drive(0f);
        }

        void Build()
        {
            if (m_cum != null || Points.Count < 3 || Cars.Length == 0) return;
            m_cum = new float[Points.Count + 1];
            for (int i = 0; i < Points.Count; i++) m_cum[i + 1] = m_cum[i] + Flat(Points[(i + 1) % Points.Count] - Points[i]).magnitude;
            m_total = m_cum[Points.Count];
            float back = 0f;
            foreach (var prefab in Cars)
            {
                if (!prefab) continue;
                float len = Length(prefab);
                var t = Spawn(prefab);
                m_cars.Add(t);
                m_back.Add(back + len / 2f);
                m_len.Add(len);
                back += len + Gap;
            }
            m_base = m_cars.Count;
            m_s = UnityEngine.Random.Range(0f, m_total);
            Drive(0f);
        }

        Transform Spawn(GameObject prefab)
        {
            var t = Instantiate(prefab, transform).transform;
            t.localScale = Vector3.one * Scale;
            foreach (var c in t.GetComponentsInChildren<Collider>()) Destroy(c);
            return t;
        }

        float Length(GameObject prefab)
        {
            var mf = prefab.GetComponentInChildren<MeshFilter>();
            return (mf && mf.sharedMesh ? mf.sharedMesh.bounds.size.z : 2f) * Scale;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Point and heading at distance s along the loop.</summary>
        void Sample(float s, out Vector3 pos, out Vector3 dir)
        {
            s = Mathf.Repeat(s, m_total);
            int lo = 0, hi = Points.Count;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (m_cum[mid] <= s) lo = mid; else hi = mid; }
            var a = Points[lo]; var b = Points[(lo + 1) % Points.Count];
            float seg = Mathf.Max(1e-4f, m_cum[lo + 1] - m_cum[lo]);
            pos = Vector3.Lerp(a, b, (s - m_cum[lo]) / seg); pos.y = m_y + RideHeight;
            var ahead = Points[(lo + 2) % Points.Count];
            dir = Flat(Vector3.Lerp(b - a, ahead - b, Mathf.Clamp01((s - m_cum[lo]) / seg - .5f))).normalized;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
        }

        void Place(Transform t, float s)
        {
            Sample(s, out var p, out var d);
            Sample(s + 1.5f, out var p2, out _);
            Sample(s - 1.5f, out var p0, out _);
            var dir = Flat(p2 - p0); if (dir.sqrMagnitude < 1e-6f) dir = d;
            t.SetPositionAndRotation(p, Quaternion.LookRotation(dir.normalized, Vector3.up));
        }

        void Drive(float dt)
        {
            m_s += Speed * dt;
            for (int i = 0; i < m_cars.Count; i++) if (m_cars[i]) Place(m_cars[i], m_s - m_back[i]);
        }

        void Update()
        {
            if (m_cum == null || Streaming) return;
            Drive(Time.deltaTime);
            if (Armed) Extend();                 // only the "CATCH THE TRAIN!" banner shows it, no markers (asked 2026-12-03)
            else Grow(Time.deltaTime);
        }

        /// <summary>Before it is armed: a car more every GrowEvery seconds (asked 2026-12-04, the train looked short),
        /// added at its end only while nobody sees the end; one waiting for that is added as soon as it can be.</summary>
        void Grow(float dt)
        {
            if (Cars.Length < 2 || TailBack >= Mathf.Min(GrowMaxLength, m_total * .8f)) return;
            m_growT += dt;
            if (m_growT >= GrowEvery && TryAddCar()) m_growT -= GrowEvery;
        }

        /// <summary>From the engine's front to the end of the last car.</summary>
        float TailBack => m_cars.Count == 0 ? 0f : m_back[m_cars.Count - 1] + m_len[m_cars.Count - 1] / 2f;

        /// <summary>Is the point in the camera's view (margin: how far past the screen's edges still counts)?</summary>
        static bool InView(Vector3 p, float margin)
        {
            var cam = Camera.main;
            if (!cam) return false;
            var v = cam.WorldToViewportPoint(p);
            return v.z > 0f && v.x > -margin && v.x < 1f + margin && v.y > -margin && v.y < 1f + margin;
        }

        GameObject NextCar()
        {
            var prefab = Cars[m_next];
            m_next = Cars.Length > 1 ? m_next % (Cars.Length - 1) + 1 : 0;
            return prefab;
        }

        /// <summary>Armed: the train grows at its end while nobody sees the end, so it reads as endless.</summary>
        void Extend()
        {
            if (Cars.Length < 2) return;
            for (int k = 0; k < 3 && TailBack < Mathf.Min(MaxLength, m_total * .8f); k++)
                if (!TryAddCar()) return;
        }

        /// <summary>The next car at the train's end, if that spot is out of sight.</summary>
        bool TryAddCar()
        {
            var prefab = Cars[m_next]; float len = Length(prefab), back = TailBack + Gap;
            Sample(m_s - back, out var a, out _);
            Sample(m_s - back - len, out var b, out _);
            if (InView(a, .15f) || InView(b, .15f)) return false;
            NextCar();
            var t = Spawn(prefab);
            m_cars.Add(t); m_len.Add(len); m_back.Add(back + len / 2f);
            Place(t, m_s - m_back[m_cars.Count - 1]);
            return true;
        }

        // ---------------------------------------------------------------- armed: catchable (the banner says so)

        public void Arm(Hole player)
        {
            Build();
            if (m_cum == null) return;
            Debug.Log($"[Train] armed: {m_cars.Count} cars, {TailBack:F0} m long");
            Armed = true;
        }

        /// <summary>Where the engine is (TrainArrow points there).</summary>
        public Vector3 EnginePosition => m_cars.Count > 0 && m_cars[0] ? m_cars[0].position : transform.position;

        /// <summary>A point on the road this far ahead of the engine (dev: put the hole in the train's way).</summary>
        public Vector3 AheadOfEngine(float metres)
        {
            Build();
            if (m_cum == null) return transform.position;
            Sample(m_s + metres, out var p, out _);
            return p;
        }

        /// <summary>Does the hole reach the engine? Only the engine starts the finale (asked 2026-12-03).</summary>
        public bool Touches(Hole h)
        {
            if (!Armed || Streaming || !h || m_cars.Count == 0 || !m_cars[0]) return false;
            return Flat(m_cars[0].position - h.Position).magnitude < h.Radius + .8f * Scale;
        }

        // ---------------------------------------------------------------- the endless train into the hole

        /// <param name="onCar">A car went in: where, and its points.</param>
        /// <param name="onDone">The last car is in.</param>
        public void StartStream(Hole hole, Action<Vector3, int> onCar, Action onDone)
        {
            if (Streaming) return;
            Debug.Log($"[Train] caught: {m_cars.Count} cars, {TailBack:F0} m long");
            Streaming = true;
            Armed = false;
            StartCoroutine(Stream(hole, onCar, onDone));
        }

        IEnumerator Stream(Hole hole, Action<Vector3, int> onCar, Action onDone)
        {
            if (m_cars.Count > 0 && m_cars[0]) m_cars[0].localScale = Vector3.one * Scale;
            var centre = hole.Position; centre.y = m_y;
            // Where the road passes the hole: the cars run along it up to there, then dive into the hole.
            float sHole = 0f, bd = float.MaxValue;
            for (float s = 0f; s < m_total; s += .5f)
            {
                Sample(s, out var p, out _);
                float d = Flat(p - centre).sqrMagnitude;
                if (d < bd) { bd = d; sHole = s; }
            }
            // The cars in the queue: their distance to the hole along the road (the real train first, in its order).
            var queue = new List<(Transform t, float left, float len)>();
            float lead = Mathf.Repeat(sHole - m_s, m_total);
            if (lead > m_total / 2f) lead = 0f;                          // already past: start right at the hole
            for (int i = 0; i < m_cars.Count; i++)
                if (m_cars[i]) queue.Add((m_cars[i], lead + m_back[i], m_len[i]));
            int points = FirstPoints;
            float t0 = Time.time, tail = lead + TailBack, doneAt = -1f;
            bool scoring = true;
            // Endless: the queue runs on until the round is reset. The win comes after StreamSeconds while cars still
            // flow, so the end of the train is never seen; cars join its end only out of sight, further out as the camera
            // pulls back with the growing hole.
            while (true)
            {
                float k = Mathf.Clamp01((Time.time - t0) / StreamSeconds);
                // Faster and faster (asked 2026-12-04): from its own speed when caught up to StreamTopSpeed.
                float speed = Mathf.Lerp(Speed, StreamTopSpeed, Mathf.Pow(k, 1.6f));
                float step = speed * Time.deltaTime;
                tail -= step;
                for (int g = 0; g < 8 && tail < m_total * .8f; g++)
                {
                    // The end, a little past where it is now: still near the screen means add a car behind it.
                    Sample(sHole - tail, out var end, out _);
                    if (tail > 30f && !InView(end, .6f)) break;
                    var prefab = NextCar();
                    float len = Length(prefab);
                    var t = Spawn(prefab);
                    queue.Add((t, tail + Gap + len / 2f, len));
                    tail += Gap + len;
                    Place(t, sHole - queue[queue.Count - 1].left);
                }
                // A car drops once its middle is past the hole's rim (asked 2026-12-15: they rode the hidden rails over the
                // opening to the middle and were pulled to the centre, a line of cars across the hole). The rim moves out as the hole grows.
                float rim = RimBefore(sHole, centre, hole ? hole.Radius * .9f : 1f);
                for (int i = 0; i < queue.Count; i++)
                {
                    var q = queue[i];
                    q.left -= step;
                    queue[i] = q;
                    if (q.left > rim) Place(q.t, sHole - q.left);
                }
                while (queue.Count > 0 && queue[0].left <= rim)
                {
                    var q = queue[0];
                    queue.RemoveAt(0);
                    StartCoroutine(Sink(q.t, q.t.forward * speed));
                    if (scoring) { onCar?.Invoke(q.t.position, points); points += PointsStep; }
                }
                if (scoring && Time.time - t0 >= StreamSeconds) { scoring = false; doneAt = Time.time + .4f; }
                if (doneAt > 0f && Time.time >= doneAt) { doneAt = -1f; onDone?.Invoke(); }
                yield return null;
            }
        }

        /// <summary>How far before sHole (along the road) the road enters the hole's mouth of this radius: the cars drop from there.</summary>
        float RimBefore(float sHole, Vector3 centre, float radius)
        {
            float r2 = radius * radius, left = 0f;
            for (float l = .25f; l < m_total / 2f; l += .25f)
            {
                Sample(sHole - l, out var p, out _);
                if (Flat(p - centre).sqrMagnitude > r2) break;
                left = l;
            }
            return left;
        }

        /// <summary>Off the rim: the car keeps its run (slowed by the air), gravity pulls it down and its nose tips over,
        /// so it plunges in where it went over the edge instead of being drawn to the centre.</summary>
        IEnumerator Sink(Transform t, Vector3 velocity)
        {
            var rot = t.rotation;
            float pitch = 0f, vy = 0f, life = 0f;
            float g = 28f * Scale / 2f;
            while (life < 2.5f && t)
            {
                float dt = Time.deltaTime;
                life += dt;
                velocity *= Mathf.Exp(-2.2f * dt);
                vy -= g * dt;
                t.position += velocity * dt + Vector3.up * (vy * dt);
                pitch = Mathf.Min(80f, pitch + (40f + 120f * life) * dt);
                t.rotation = rot * Quaternion.Euler(pitch, 0f, 0f);
                if (t.position.y < m_y - 14f * Scale) break;
                yield return null;
            }
            if (t) Destroy(t.gameObject);
        }

#if UNITY_EDITOR
        /// <summary>Scene view, out of play: the cars are only made in play, so the loop is drawn in yellow and the train
        /// shown at its start, to find it on the map.</summary>
        void OnDrawGizmos()
        {
            if (Application.isPlaying || Points.Count < 3) return;
            Gizmos.color = new Color(1f, .82f, .15f);
            for (int i = 0; i < Points.Count; i++)
                Gizmos.DrawLine(Points[i] + Vector3.up * .3f, Points[(i + 1) % Points.Count] + Vector3.up * .3f);
            float back = 0f;

            foreach (var prefab in Cars)
            {
                var mf = prefab ? prefab.GetComponentInChildren<MeshFilter>() : null;
                if (!mf || !mf.sharedMesh) continue;
                float len = mf.sharedMesh.bounds.size.z * Scale;
                // Walk back along the loop from point 0 to the car's middle.
                float want = back + len / 2f, s = 0f;
                Vector3 a = Points[0], b = Points[Points.Count - 1];
                for (int k = Points.Count - 1; k > 0; k--)
                {
                    a = Points[(k + 1) % Points.Count]; b = Points[k];
                    float d = Flat(b - a).magnitude;
                    if (s + d >= want) break;
                    s += d;
                }
                var p = Vector3.Lerp(a, b, Mathf.Clamp01((want - s) / Mathf.Max(1e-4f, Flat(b - a).magnitude)));
                var dir = Flat(a - b); if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
                // With its own material (a gizmo mesh would be one flat colour), for the Scene view's camera only.
                var mat = mf.GetComponent<MeshRenderer>() ? mf.GetComponent<MeshRenderer>().sharedMaterial : null;
                var m = Matrix4x4.TRS(p, Quaternion.LookRotation(dir.normalized, Vector3.up), Vector3.one * Scale) *
                        Matrix4x4.TRS(mf.transform.localPosition, mf.transform.localRotation, mf.transform.localScale);
                if (mat && Camera.current) Graphics.DrawMesh(mf.sharedMesh, m, mat, 0, Camera.current);
                else { Gizmos.color = Color.white; Gizmos.matrix = m; Gizmos.DrawMesh(mf.sharedMesh); Gizmos.matrix = Matrix4x4.identity; }
                back += len + Gap;
            }
        }
#endif
    }
}
