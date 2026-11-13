using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Dev test: watches every swallow while the game plays and writes to Temp/stuck_watch.txt how long things take to
    /// drop, which ones hang in the opening (with what they touch) and which get put back on the ground.
    /// </summary>
    public static class StuckWatchTool
    {
        static bool s_on;
        static float s_next, s_start;
        static readonly List<float> s_times = new List<float>();
        static readonly List<string> s_slow = new List<string>();
        static readonly List<string> s_stuck = new List<string>();
        static readonly List<string> s_putBack = new List<string>();
        static readonly Dictionary<Edible, float> s_falling = new Dictionary<Edible, float>();
        static readonly Dictionary<Edible, int> s_snapped = new Dictionary<Edible, int>();
        static readonly Dictionary<Edible, string> s_lastSeen = new Dictionary<Edible, string>();
        static readonly Collider[] s_hits = new Collider[64];
        static int s_eaten, s_jams;
        /// <summary>Per fall: closest the middle came to the hole centre (share of the radius), lowest bottom, time spent stalled with the middle over the gap.</summary>
        class Fall { public float minMid = 9f, minY = 9f, stalled, startMid = -1f, sinkMid = -1f; public string contacts = ""; }
        /// <summary>Falls that started at the edge (middle past 0.6 r): where the middle was when it went under the ground.</summary>
        static readonly List<float> s_edgeSink = new List<float>();
        static readonly Dictionary<Edible, Fall> s_info = new Dictionary<Edible, Fall>();
        static readonly List<float> s_stallTimes = new List<float>();

        internal class ContactProbe : MonoBehaviour
        {
            public readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
            void OnCollisionStay(Collision c)
            {
                var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
                if (!hm) return;
                var col = c.collider;
                string who;
                if (col.attachedRigidbody && hm.Map.ByBody.TryGetValue(col.attachedRigidbody, out var o)) who = $"{o.name}({o.Current})";
                else who = $"{col.name}[{LayerMask.LayerToName(col.gameObject.layer)}]";
                var me = GetComponent<Edible>();
                if (me && me.PassesRimOf)
                {
                    var mine = c.GetContact(0).thisCollider;
                    bool listed = me.Colliders != null && System.Array.IndexOf(me.Colliders, mine) >= 0;
                    bool ownWall = me.PassesRimOf.Walls != null && System.Array.IndexOf(me.PassesRimOf.Walls, col) >= 0;
                    bool ign = Physics.GetIgnoreCollision(mine, col);
                    who = $"AFTERPASS:{who} listed {listed} ownWall {ownWall} ign {ign} v {me.WallKey}/{me.PassesRimOf.WallsVersion} mineActive {mine.enabled}";
                }
                Seen.TryGetValue(who, out var k);
                Seen[who] = k + 1;
            }
            public string Text() => string.Join(", ", Seen.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + "x" + kv.Value));
        }

        [MenuItem("Tools/Hole Dev/Stuck Watch Start")]
        static void StartWatch()
        {
            s_times.Clear(); s_slow.Clear(); s_stuck.Clear(); s_putBack.Clear(); s_falling.Clear(); s_snapped.Clear(); s_lastSeen.Clear(); s_info.Clear(); s_stallTimes.Clear(); s_jams = 0; s_edgeSink.Clear();
            s_eaten = 0;
            s_start = Time.time;
            if (!s_on)
            {
                SwallowEventDispatcher.SwallowCompleted += OnDone;
                EditorApplication.update += Tick;
                s_on = true;
            }
            File.WriteAllText("Temp/stuck_watch.txt", "watching\n");
        }

        /// <summary>Old rim rule (any middle over the gap passes the edge) to compare with the new one.</summary>
        [MenuItem("Tools/Hole Dev/Rim Rule Old")]
        static void RimOld() => HoleManager.PassOutside = 0.5f;

        [MenuItem("Tools/Hole Dev/Rim Rule New")]
        static void RimNew() => HoleManager.PassOutside = 0.25f;

        [MenuItem("Tools/Hole Dev/Stuck Watch Report")]
        static void Report()
        {
            var sb = new StringBuilder();
            var t = s_times.OrderBy(x => x).ToList();
            float P(float q) => t.Count == 0 ? 0 : t[Mathf.Min(t.Count - 1, (int)(t.Count * q))];
            sb.AppendLine($"secs {Time.time - s_start:F0} swallowed {t.Count} (player {s_eaten}) fall p50 {P(0.5f):F2} p90 {P(0.9f):F2} p99 {P(0.99f):F2} max {(t.Count > 0 ? t[t.Count - 1] : 0):F2}  >1.5s {t.Count(x => x > 1.5f)}  >3s {t.Count(x => x > 3f)}");
            int hanging = s_falling.Keys.Count(e => e && e.Current == Edible.State.Falling && Time.time - e.FallStartTime > 3f);
            sb.AppendLine($"still falling after 3 s right now: {hanging}   put back on the ground: {s_putBack.Count}   stuck snapshots: {s_stuck.Count}");
            var st = s_stallTimes.OrderBy(x => x).ToList();
            sb.AppendLine($"stalled with the middle over the gap: {st.Count} falls, total {st.Sum():F1}s, p90 {(st.Count > 0 ? st[(int)(st.Count * 0.9f)] : 0):F2}s max {(st.Count > 0 ? st[st.Count - 1] : 0):F2}s   put back although the middle was well inside (<0.7 r): {s_jams}");
            var es = s_edgeSink.OrderBy(x => x).ToList();
            sb.AppendLine($"small items falling from the edge: {es.Count}, sank straight down through the rim (let past the walls with over 25% of it outside the black): {es.Count(x => x > 0.25f)}");
            sb.AppendLine("--- slow swallows (>1.5 s)");
            foreach (var s in s_slow.Take(60)) sb.AppendLine(s);
            sb.AppendLine("--- stuck (falling > 2 s, snapshot at 2/4/8 s)");
            foreach (var s in s_stuck.Take(40)) sb.AppendLine(s);
            sb.AppendLine("--- put back on the ground");
            foreach (var s in s_putBack.Take(60)) sb.AppendLine(s);
            File.WriteAllText("Temp/stuck_watch.txt", sb.ToString());
        }

        static void OnDone(Edible e, Hole h, float secs)
        {
            s_times.Add(secs);
            if (h && h.IsPlayer) s_eaten++;
            if (secs > 1.5f) s_slow.Add($"{secs:F2}s {e.name} lvl {e.ItemLevel} fit {e.FitSize:F1} h {e.WorldBounds().size.y:F1} by {(h ? (h.IsPlayer ? "player" : "bot") + " size " + h.SizeLevel + " r " + h.Radius.ToString("F1") : "-")}  last: {(s_lastSeen.TryGetValue(e, out var l) ? l : "-")}");
            if (s_info.TryGetValue(e, out var f) && f.stalled > 0.2f) s_stallTimes.Add(f.stalled);
            Forget(e);
        }

        static void Forget(Edible e)
        {
            s_falling.Remove(e);
            s_snapped.Remove(e);
            s_lastSeen.Remove(e);
            s_info.Remove(e);
            if (e && e.TryGetComponent<ContactProbe>(out var p)) Object.Destroy(p);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                if (s_on) { SwallowEventDispatcher.SwallowCompleted -= OnDone; EditorApplication.update -= Tick; s_on = false; }
                return;
            }
            if (Time.time < s_next) return;
            s_next = Time.time + 0.05f;
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (!hm || hm.Map == null) return;
            float g = hm.Map.GroundY;

            foreach (var e in hm.Map.Edibles)
            {
                if (!e) continue;
                bool falling = e.Current == Edible.State.Falling;
                if (falling)
                {
                    if (!s_falling.TryGetValue(e, out var since) || since != e.FallStartTime) { s_falling[e] = e.FallStartTime; s_snapped[e] = 0; s_info[e] = new Fall(); }
                    float age = Time.time - e.FallStartTime;
                    var fi = s_info[e];
                    var bb = e.WorldBounds();
                    if (e.Owner)
                    {
                        var m = bb.center - e.Owner.Position; m.y = 0;
                        float ratio = m.magnitude / Mathf.Max(0.01f, e.Owner.Radius);
                        fi.minMid = Mathf.Min(fi.minMid, ratio);
                        if (fi.startMid < 0f) fi.startMid = ratio;
                        if (fi.sinkMid < 0f && bb.center.y < g)
                        {
                            fi.sinkMid = ratio;
                            // Share of its width still outside the opening when it went under: only a piece let through the
                            // walls can sink like that (otherwise the edge holds that part up and it tips in).
                            float half = Mathf.Max(bb.extents.x, bb.extents.z);
                            float outside = Mathf.Clamp01((m.magnitude + half - e.Owner.Radius) / (2f * half));
                            if (fi.startMid > 0.6f && e.FitSize <= e.Owner.Radius) s_edgeSink.Add(e.PassesRimOf ? outside : 0f);
                        }
                        fi.minY = Mathf.Min(fi.minY, bb.min.y - g);
                        if (ratio < 1f && bb.center.y > g && e.Body.linearVelocity.y > -0.5f && age > 0.15f)
                        {
                            fi.stalled += 0.05f;
                            if (!e.GetComponent<ContactProbe>()) e.gameObject.AddComponent<ContactProbe>();
                        }
                    }
                    var probe = e.GetComponent<ContactProbe>();
                    if (probe) fi.contacts = probe.Text();
                    if (age > 0.3f) s_lastSeen[e] = Describe(e, g, age) + $" minMid {fi.minMid:F2} stalled {fi.stalled:F1} contacts {fi.contacts}";
                    int snaps = s_snapped[e];
                    float due = snaps == 0 ? 2f : snaps == 1 ? 4f : snaps == 2 ? 8f : float.MaxValue;
                    if (age > due) { s_stuck.Add($"[{snaps}] " + Describe(e, g, age) + " | touches " + Touching(e)); s_snapped[e] = snaps + 1; }
                }
                else if (s_falling.ContainsKey(e))
                {
                    if (e.Current == Edible.State.Loose && s_info.TryGetValue(e, out var fi2))
                    {
                        if (fi2.minMid < 0.7f) { s_jams++; s_putBack.Insert(0, $"JAM minMid {fi2.minMid:F2} minY {fi2.minY:F1} {e.name} lvl {e.ItemLevel} after {Time.time - s_falling[e]:F1}s  last: {(s_lastSeen.TryGetValue(e, out var l) ? l : "-")}"); }
                        else s_putBack.Add($"graze minMid {fi2.minMid:F2} {e.name} lvl {e.ItemLevel} after {Time.time - s_falling[e]:F1}s");
                    }
                    Forget(e);
                }
            }
        }

        static string Describe(Edible e, float g, float age)
        {
            var b = e.WorldBounds();
            var h = e.Owner;
            var rb = e.Body;
            string hole = "-";
            if (h)
            {
                var mid = b.center - h.Position; mid.y = 0;
                float dx = Mathf.Max(b.min.x - h.Position.x, 0f, h.Position.x - b.max.x);
                float dz = Mathf.Max(b.min.z - h.Position.z, 0f, h.Position.z - b.max.z);
                hole = $"{(h.IsPlayer ? "P" : "B")}{h.SizeLevel} r {h.Radius:F1} mid {mid.magnitude:F1} gap {Mathf.Sqrt(dx * dx + dz * dz):F1} holeVel {h.Velocity.magnitude:F1}";
            }
            float tilt = Vector3.Angle(e.transform.up, Vector3.up);
            return $"{e.name} lvl {e.ItemLevel} age {age:F1} fit {e.FitSize:F1} size {b.size:F1} y {b.min.y - g:F1}..{b.max.y - g:F1} c {b.center.y - g:F1} vel {rb.linearVelocity.magnitude:F1}/{rb.linearVelocity.y:F1} ang {rb.angularVelocity.magnitude:F1} tilt {tilt:F0} kin {rb.isKinematic} sleep {rb.IsSleeping()} rim {(e.PassesRimOf ? "pass" : "touch")} hole {hole}";
        }

        static string Touching(Edible e)
        {
            var b = e.WorldBounds();
            int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * 0.25f, s_hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var hm = GameManager.Instance.DebugHoles;
            var parts = new List<string>();
            var seen = new HashSet<Object>();
            for (int i = 0; i < n; i++)
            {
                var c = s_hits[i];
                var rb = c.attachedRigidbody;
                if (rb == e.Body) continue;
                if (rb && hm.Map.ByBody.TryGetValue(rb, out var o))
                {
                    if (!seen.Add(o)) continue;
                    var ob = o.WorldBounds();
                    bool can = e.Owner && e.Owner.CanSwallow(o);
                    parts.Add($"{o.name}({o.Current} lvl {o.ItemLevel} can {can} y {ob.min.y - hm.Map.GroundY:F1}..{ob.max.y - hm.Map.GroundY:F1})");
                }
                else
                {
                    if (!seen.Add(c)) continue;
                    parts.Add($"{c.name}[{LayerMask.LayerToName(c.gameObject.layer)}{(rb ? " rb" : "")}]");
                }
                if (parts.Count >= 8) break;
            }
            return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
        }
    }
}
