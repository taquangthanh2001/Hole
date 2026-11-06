#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Editor test (Tools/Hole Dev/Swallow Audit): on every level a very big hole visits each item until nothing more can
    /// be eaten, then lists what is left: floating with nothing under it, standing up on something it cannot be eaten
    /// from, or on the ground. One line per level in Temp/swallow_audit.txt, the items in Temp/swallow_audit_items.txt.
    /// </summary>
    public class LevelSwallowAudit : MonoBehaviour
    {
        const int HoleSize = 60;
        const float SecondsPerLevel = 60f;
        const float GameSpeed = 3f;
        const float SettleSeconds = 2.5f;
        const float RaisedAbove = 1f;
        const string Summary = "Temp/swallow_audit.txt", Items = "Temp/swallow_audit_items.txt", Done = "Temp/swallow_audit_done.txt";

        int m_first, m_last;
        const int StuckVisits = 30;
        readonly HashSet<Edible> m_skipped = new HashSet<Edible>();
        static string s_target;
        static int s_sameTarget;

        public static void Run(int first, int last)
        {
            File.Delete(Done);
            var audit = new GameObject("LevelSwallowAudit").AddComponent<LevelSwallowAudit>();
            // Under the GameManager: the active scene is the map, and it unloads between levels.
            audit.transform.SetParent(GameManager.Instance.transform, false);
            audit.m_first = first;
            audit.m_last = last;
        }

        IEnumerator Start()
        {
            var gm = GameManager.Instance;
            var profile = GameplayVFXProfile.I;
            bool intro = profile.Intro.Enabled;
            profile.Intro.Enabled = false;
            GameManager.DebugGoalOverride = 999999;
            File.WriteAllText(Summary, "level | items | eaten | floating | up on something | left on ground | too big | seconds\n");
            File.WriteAllText(Items, "");
            int last = Mathf.Min(m_last, gm.DebugLevelCount - 1);
            for (int i = m_first; i <= last; i++)
                yield return AuditLevel(gm, i);
            profile.Intro.Enabled = intro;
            GameManager.DebugGoalOverride = null;
            Time.timeScale = 1f;
            File.WriteAllText(Done, "done");
            Destroy(gameObject);
        }

        IEnumerator AuditLevel(GameManager gm, int index)
        {
            gm.DebugPlay(index);
            float wait = Time.realtimeSinceStartup;
            yield return null;
            while (gm.DebugState != "Playing" && Time.realtimeSinceStartup - wait < 30f) yield return null;
            if (gm.DebugState != "Playing")
            {
                File.AppendAllText(Summary, $"L{index + 1} did not start, state {gm.DebugState}\n");
                yield break;
            }
            yield return new WaitForSeconds(0.5f);

            var holes = gm.DebugHoles;
            var map = holes.Map;
            var hole = holes.Player;
            hole.ForceLevel(HoleSize);
            Time.timeScale = GameSpeed;
            yield return new WaitForSeconds(1.5f);
            float start = Time.realtimeSinceStartup;
            float g = map.GroundY;
            m_skipped.Clear();
            int total = map.Edibles.Count;
            var body = hole.GetComponent<Rigidbody>();

            // Go to the nearest item still on the ground until none is left or time is up.
            while (Time.realtimeSinceStartup - start < SecondsPerLevel && hole && hole.Alive)
            {
                Edible next = null;
                float best = float.MaxValue;
                foreach (var e in map.Edibles)
                {
                    if (!e || !e.gameObject.activeInHierarchy || e.Current == Edible.State.Eaten || e.Current == Edible.State.Falling) continue;
                    if (e.SwallowSize > hole.Capacity || m_skipped.Contains(e)) continue;
                    var b = e.WorldBounds();
                    if (b.min.y > g + 1.5f) continue;
                    float d = (b.center - hole.Position).sqrMagnitude;
                    if (d < best) { best = d; next = e; }
                }
                if (!next)
                {
                    // Nothing in reach right now: give what is coming down a moment, then look once more.
                    yield return new WaitForSeconds(SettleSeconds);
                    bool any = map.Edibles.Any(e => e && e.gameObject.activeInHierarchy && !m_skipped.Contains(e) && e.Current != Edible.State.Eaten && e.Current != Edible.State.Falling
                        && e.SwallowSize <= hole.Capacity);
                    if (!any) break;
                    continue;
                }
                var c = next.WorldBounds().center;
                string target = next.name + " " + next.Current + " needs " + next.SwallowSize.ToString("F1") + " at " + c.ToString("F0");
                s_sameTarget = target == s_target ? s_sameTarget + 1 : 0;
                s_target = target;
                if (s_sameTarget >= StuckVisits)
                {
                    m_skipped.Add(next);
                    s_sameTarget = 0;
                    DescribeStuck(index, map, hole, next);
                    continue;
                }
                var at = new Vector3(c.x, hole.Position.y, c.z);
                hole.transform.position = at;
                body.position = at;
                // Long enough for what it grabbed to start its drop, or it is let go again when the hole leaves.
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(SettleSeconds);

            Report(gm, index, map, hole, total, Time.realtimeSinceStartup - start);
        }

        /// <summary>Everything within its whole box, slightly grown: what can be holding it up.</summary>
        static string Touching(Edible e)
        {
            var b = e.WorldBounds();
            var hits = Physics.OverlapBox(b.center, b.extents + Vector3.one * 0.3f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            return string.Join(", ", hits.Where(h => h.attachedRigidbody != e.Body).Select(h => h.name + "[" + LayerMask.LayerToName(h.gameObject.layer) + (h.enabled ? "" : ",off") + "]").Distinct().Take(10));
        }

        /// <summary>A hole stood on this over and over and did not take it: everything its grab looks at.</summary>
        static void DescribeStuck(int index, MapRuntime map, Hole hole, Edible e)
        {
            var hits = Physics.OverlapSphere(hole.Position, hole.Radius + 2.5f, GameLayers.EdibleMask, QueryTriggerInteraction.Ignore);
            var b = e.WorldBounds();
            bool seen = hits.Any(h => h.attachedRigidbody == e.Body);
            var cols = e.GetComponentsInChildren<Collider>(true);
            File.AppendAllText(Items, $"L{index + 1}\tSTUCK\t{e.name} model {e.NeonModel} state {e.Current} layer {LayerMask.LayerToName(e.gameObject.layer)} in ByBody {map.ByBody.ContainsKey(e.Body)} grab sees it {seen} objects in grab {hits.Length} kinematic {e.Body.isKinematic} speed {e.Body.linearVelocity.magnitude:F2} bounds y {b.min.y:F1}..{b.max.y:F1} ground {map.GroundY:F1} colliders {cols.Length} enabled {cols.Count(c => c.enabled)} active {e.gameObject.activeInHierarchy} under {Under(e)}\n");
        }

        static string Under(Edible e)
        {
            var b = e.WorldBounds();
            var hits = Physics.OverlapBox(new Vector3(b.center.x, b.min.y - 0.3f, b.center.z), new Vector3(b.extents.x * 0.6f, 0.3f, b.extents.z * 0.6f),
                Quaternion.identity, ~(1 << GameLayers.InHole), QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
                if (h.attachedRigidbody != e.Body) return h.name + " (layer " + LayerMask.LayerToName(h.gameObject.layer) + ")";
            return "nothing";
        }

        static void Report(GameManager gm, int index, MapRuntime map, Hole hole, int total, float seconds)
        {
            float g = map.GroundY;
            int eaten = 0, floating = 0, perched = 0, ground = 0, tooBig = 0;
            var sb = new StringBuilder();
            foreach (var e in map.Edibles)
            {
                if (!e) continue;
                if (e.Current == Edible.State.Eaten || !e.gameObject.activeInHierarchy) { eaten++; continue; }
                var b = e.WorldBounds();
                float height = b.min.y - g;
                string kind;
                if (e.SwallowSize > hole.Capacity) { tooBig++; kind = "too big"; }
                else if (height > RaisedAbove && !e.HasSupport()) { floating++; kind = "FLOATING"; }
                else if (height > RaisedAbove) { perched++; kind = "up on " + Under(e); }
                else { ground++; kind = "ground " + e.Current; }
                sb.AppendLine($"L{index + 1}	{kind}	{e.NeonModel ?? e.name}	height {height:F1}	at {b.center:F0}	{e.name} state {e.Current} kinematic {e.Body.isKinematic} gravity {e.Body.useGravity} sleeping {e.Body.IsSleeping()} speed {e.Body.linearVelocity.magnitude:F2} layer {LayerMask.LayerToName(e.gameObject.layer)} size {b.size:F1} needs {e.SwallowSize:F1} under {Under(e)} | touching {Touching(e)} | constraints {e.Body.constraints} damping {e.Body.linearDamping:F1} mass {e.Body.mass:F0} enabled {e.enabled} body y {e.Body.position.y:F2} transform y {e.transform.position.y:F2} parent {(e.transform.parent ? e.transform.parent.name : "-")} active {e.gameObject.activeInHierarchy} colliders {e.GetComponentsInChildren<Collider>().Length}");
            }
            File.AppendAllText(Items, sb.ToString());
            File.AppendAllText(Items, $"{gm.DebugLevelName}: hole size {hole.SizeLevel} capacity {hole.Capacity:F1} alive {hole.Alive} state {gm.DebugState} hole at {hole.Position:F0} last target {s_target} visited {s_sameTarget} times in a row\n");
            File.AppendAllText(Summary, $"{gm.DebugLevelName} | {total} | {eaten} | {floating} | {perched} | {ground} | {tooBig} | {seconds:F0}\n");
        }
    }
}
#endif
