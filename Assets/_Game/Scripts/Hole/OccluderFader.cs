using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Makes objects between the camera and the player's hole semi-transparent so the hole stays visible
    /// (e.g. when driving under a building that is still too big to eat).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class OccluderFader : MonoBehaviour
    {
        [Range(0.05f, 1f)] public float Alpha = 0.3f;
        public float Interval = 0.08f;

        public Hole Target { get; set; }
        public MapRuntime Map { get; set; }

        readonly Dictionary<Material, Material> m_fadedCopies = new Dictionary<Material, Material>();
        readonly Dictionary<Renderer, Material[]> m_faded = new Dictionary<Renderer, Material[]>();
        readonly HashSet<Renderer> m_wanted = new HashSet<Renderer>();
        readonly List<Renderer> m_tmp = new List<Renderer>();
        readonly RaycastHit[] m_hits = new RaycastHit[64];
        readonly Dictionary<Edible, Renderer[]> m_rendererCache = new Dictionary<Edible, Renderer[]>();
        readonly Dictionary<Edible, List<Edible>> m_clusterCache = new Dictionary<Edible, List<Edible>>();
        readonly Collider[] m_overlap = new Collider[64];
        const int MaxCluster = 40;
        float m_next;

        void LateUpdate()
        {
            if (Time.time < m_next) return;
            m_next = Time.time + Interval;
            m_wanted.Clear();

            if (Target && Target.Alive && Map != null)
            {
                var from = transform.position;
                var to = Target.Position + Vector3.up * 0.2f;
                var dir = to - from;
                float dist = dir.magnitude;
                int n = Physics.SphereCastNonAlloc(from, Mathf.Max(0.6f, Target.Radius * 0.85f), dir / dist, m_hits, dist, 1 << GameLayers.OnGround, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var rb = m_hits[i].collider.attachedRigidbody;
                    if (!rb || !Map.ByBody.TryGetValue(rb, out var e) || e.Current == Edible.State.Eaten) continue;
                    // Only things still too big to swallow get in the way; edible ones stay solid.
                    if (e.SwallowSize <= Target.Capacity) continue;
                    foreach (var member in ClusterOf(e))
                    {
                        if (!member || member.Current == Edible.State.Eaten) continue;
                        if (!m_rendererCache.TryGetValue(member, out var rends)) m_rendererCache[member] = rends = member.GetComponentsInChildren<Renderer>(true);
                        foreach (var r in rends) if (r) m_wanted.Add(r);
                    }
                }
            }

            // Restore renderers no longer in the way.
            m_tmp.Clear();
            foreach (var kv in m_faded) if (!m_wanted.Contains(kv.Key)) m_tmp.Add(kv.Key);
            foreach (var r in m_tmp)
            {
                if (r) r.sharedMaterials = m_faded[r];
                m_faded.Remove(r);
            }

            // Fade new ones.
            foreach (var r in m_wanted)
            {
                if (m_faded.ContainsKey(r)) continue;
                var original = r.sharedMaterials;
                var faded = new Material[original.Length];
                for (int i = 0; i < original.Length; i++) faded[i] = FadedCopy(original[i]);
                m_faded[r] = original;
                r.sharedMaterials = faded;
            }
        }

        /// <summary>
        /// The whole stack an edible belongs to (building floors, roof, things on top), so a building fades
        /// as one piece instead of floor by floor. Pieces are linked when their footprints mostly overlap and
        /// they touch vertically. Computed once per edible while everything is still idle.
        /// </summary>
        List<Edible> ClusterOf(Edible start)
        {
            if (m_clusterCache.TryGetValue(start, out var cached)) return cached;
            var cluster = new List<Edible> { start };
            var seen = new HashSet<Edible> { start };
            if (start.Group != null)
                foreach (var m in start.Group.Members) if (m && seen.Add(m)) cluster.Add(m);

            for (int i = 0; i < cluster.Count && cluster.Count < MaxCluster; i++)
            {
                var c = cluster[i];
                if (c.Current != Edible.State.Idle) continue;
                var b = c.WorldBounds();
                int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + new Vector3(0.05f, 0.3f, 0.05f), m_overlap, Quaternion.identity, 1 << GameLayers.OnGround, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var rb = m_overlap[k].attachedRigidbody;
                    if (!rb || !Map.ByBody.TryGetValue(rb, out var other) || seen.Contains(other)) continue;
                    if (other.Current != Edible.State.Idle || !Stacked(b, other.WorldBounds())) continue;
                    seen.Add(other);
                    cluster.Add(other);
                    if (cluster.Count >= MaxCluster) break;
                }
            }
            foreach (var m in cluster) if (!m_clusterCache.ContainsKey(m)) m_clusterCache[m] = cluster;
            return cluster;
        }

        static bool Stacked(Bounds a, Bounds b)
        {
            float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
            float oz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
            if (ox <= 0f || oz <= 0f) return false;
            float smaller = Mathf.Min(a.size.x * a.size.z, b.size.x * b.size.z);
            if (ox * oz < smaller * 0.4f) return false;
            float gap = Mathf.Max(a.min.y - b.max.y, b.min.y - a.max.y);
            return gap < 0.3f;
        }

        Material FadedCopy(Material src)
        {
            if (!src) return src;
            if (m_fadedCopies.TryGetValue(src, out var copy)) return copy;
            copy = new Material(src) { name = src.name + "_Faded" };
            if (copy.HasProperty("_SrcBlend"))
            {
                copy.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                copy.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                copy.SetFloat("_ZWrite", 0f);
                copy.EnableKeyword("_MS_IS_TRANSPARENT");
                var c = copy.HasProperty("_Color") ? copy.GetColor("_Color") : Color.white;
                c.a = Alpha;
                if (copy.HasProperty("_Color")) copy.SetColor("_Color", c);
                copy.renderQueue = 3000;
            }
            m_fadedCopies[src] = copy;
            return copy;
        }

        public void ResetAll()
        {
            foreach (var kv in m_faded) if (kv.Key) kv.Key.sharedMaterials = kv.Value;
            m_faded.Clear();
            m_rendererCache.Clear();
            m_clusterCache.Clear();
        }
    }
}
