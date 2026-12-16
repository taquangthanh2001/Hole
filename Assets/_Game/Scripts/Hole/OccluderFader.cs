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
        [Tooltip("Seconds for a full fade out or back in (instead of popping between solid and see-through).")]
        public float FadeSeconds = 0.15f;

        public Hole Target { get; set; }
        public MapRuntime Map { get; set; }

        readonly Dictionary<Material, Material> m_fadedCopies = new Dictionary<Material, Material>();
        /// <summary>A renderer currently swapped to the see-through copies; Alpha animates through a property block.</summary>
        class Fade { public Material[] Original; public Color[] Base; public float Alpha = 1f; }
        readonly Dictionary<Renderer, Fade> m_faded = new Dictionary<Renderer, Fade>();
        MaterialPropertyBlock m_block;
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
            if (Time.time >= m_next)
            {
                m_next = Time.time + Interval;
                FindOccluders();
            }
            Animate();
        }

        void FindOccluders()
        {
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
                    // A building already collapsing (its bottom floor eaten) tumbles down onto the hole: keep it solid.
                    if (e.Group != null && e.IsBuilding && e.Current != Edible.State.Idle) continue;
                    // Only things still too big to swallow get in the way; edible ones stay solid.
                    if (Target.CanSwallow(e)) continue;
                    // 2026-12-16 (user: big items "mờ" before the hole goes in): only once the hole reaches the item, its rim
                    // over the footprint; one still ahead of it stays solid even if it hides the hole for a moment.
                    if (!Reached(e)) continue;
                    foreach (var member in ClusterOf(e))
                    {
                        // Pieces of the stack the hole can already swallow (or that are dropping in) stay solid too.
                        if (!member || member.Current != Edible.State.Idle) continue;
                        // Floors of one building fade together: a small roof slice must not stay solid above see-through floors.
                        if (Target.CanSwallow(member) && !GroupTooBig(member)) continue;
                        if (!m_rendererCache.TryGetValue(member, out var rends)) m_rendererCache[member] = rends = member.GetComponentsInChildren<Renderer>(true);
                        foreach (var r in rends) if (r) m_wanted.Add(r);
                    }
                }
            }

        }

        /// <summary>Eases every tracked renderer towards Alpha (in the way) or back to solid, then restores its materials.</summary>
        void Animate()
        {
            foreach (var r in m_wanted)
                if (r && !m_faded.ContainsKey(r)) Begin(r);
            if (m_faded.Count == 0) return;

            var occlusion = GameplayVFXProfile.I.Occlusion;
            Alpha = occlusion.Alpha;
            float range = (1f - Alpha) * Time.deltaTime;
            m_tmp.Clear();
            foreach (var kv in m_faded)
            {
                var r = kv.Key;
                var f = kv.Value;
                if (!r) { m_tmp.Add(r); continue; }
                float target = m_wanted.Contains(r) ? Alpha : 1f;
                if (f.Alpha == target)
                {
                    if (target >= 1f) m_tmp.Add(r); // left the way before it started fading
                    continue;
                }
                f.Alpha = Mathf.MoveTowards(f.Alpha, target, range / Mathf.Max(0.01f, target < f.Alpha ? occlusion.FadeSeconds : occlusion.RestoreSeconds));
                if (f.Alpha >= 1f) m_tmp.Add(r);
                else Apply(r, f);
            }
            foreach (var r in m_tmp) End(r);
        }

        void Begin(Renderer r)
        {
            m_block ??= new MaterialPropertyBlock();
            var original = r.sharedMaterials;
            // Base colour per slot: a renderer-wide block (golden props) wins over the material colour.
            r.GetPropertyBlock(m_block);
            bool wide = r.HasPropertyBlock() && m_block.HasColor("_Color");
            var f = new Fade { Original = original, Base = new Color[original.Length] };
            var faded = new Material[original.Length];
            for (int i = 0; i < original.Length; i++)
            {
                var m = original[i];
                f.Base[i] = wide ? m_block.GetColor("_Color") : m && m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                faded[i] = FadedCopy(m);
            }
            r.sharedMaterials = faded;
            m_faded[r] = f;
        }

        void Apply(Renderer r, Fade f)
        {
            for (int i = 0; i < f.Base.Length; i++)
            {
                // Start from the renderer-wide block so VAT/golden values survive the per-slot override.
                r.GetPropertyBlock(m_block);
                var c = f.Base[i];
                c.a = f.Alpha;
                m_block.SetColor("_Color", c);
                r.SetPropertyBlock(m_block, i);
            }
        }

        void End(Renderer r)
        {
            if (r && m_faded.TryGetValue(r, out var f))
            {
                for (int i = 0; i < f.Original.Length; i++) r.SetPropertyBlock(null, i);
                r.sharedMaterials = f.Original;
            }
            m_faded.Remove(r);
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

        /// <summary>The hole's rim is over the item's footprint (ground plan, height ignored).</summary>
        bool Reached(Edible e)
        {
            var b = e.WorldBounds();
            var p = Target.Position;
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - b.center.x) - b.extents.x);
            float dz = Mathf.Max(0f, Mathf.Abs(p.z - b.center.z) - b.extents.z);
            return dx * dx + dz * dz <= Target.Radius * Target.Radius;
        }

        /// <summary>A building piece whose group still has a standing piece the hole cannot swallow.</summary>
        bool GroupTooBig(Edible e)
        {
            if (e.Group == null || !e.IsBuilding) return false;
            foreach (var m in e.Group.Members)
                if (m && m.Current == Edible.State.Idle && !Target.CanSwallow(m)) return true;
            return false;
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
                copy.renderQueue = 3000;
            }
            m_fadedCopies[src] = copy;
            return copy;
        }

        public void ResetAll()
        {
            m_tmp.Clear();
            m_tmp.AddRange(m_faded.Keys);
            foreach (var r in m_tmp) End(r);
            m_faded.Clear();
            m_wanted.Clear();
            m_rendererCache.Clear();
            m_clusterCache.Clear();
        }
    }
}
