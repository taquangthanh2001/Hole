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
        readonly Collider[] m_hits = new Collider[64];
        readonly Dictionary<Edible, Renderer[]> m_rendererCache = new Dictionary<Edible, Renderer[]>();
        readonly Dictionary<Edible, List<Edible>> m_clusterCache = new Dictionary<Edible, List<Edible>>();
        readonly Collider[] m_overlap = new Collider[64];
        readonly Vector3[] m_points = new Vector3[4];
        /// <summary>Dev: set to a StringBuilder to get each check's ray hits (Tools/Hole Dev/Dump Occluders).</summary>
        public static System.Text.StringBuilder DebugLog;
        const int MaxCluster = 40;
        float m_next;
        readonly HashSet<Edible> m_candidates = new HashSet<Edible>();
        readonly HashSet<Edible> m_covering = new HashSet<Edible>();
        readonly Dictionary<Edible, int> m_blocked = new Dictionary<Edible, int>();
        readonly Dictionary<Edible, Proxy> m_proxies = new Dictionary<Edible, Proxy>();
        readonly Dictionary<Collider, Edible> m_proxyOwner = new Dictionary<Collider, Edible>();
        readonly List<Edible> m_staleProxies = new List<Edible>();
        Dictionary<Edible, Edible> m_rideOf;
        readonly RaycastHit[] m_proxyHits = new RaycastHit[32];
        UnityEngine.SceneManagement.Scene m_proxyScene;
        PhysicsScene m_proxyPhysics;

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
                // 2026-12-21 (user): a model bigger than the hole fades only when it really covers the hole. The old wide
                // sphere cast also faded models the hole was standing in front of or beside. Lines of sight to the hole's
                // centre, its near rim and both side rims: one of them blocked = covered. The far rim alone does not count
                // (the hole is then in front of the model, only touching its foot).
                var from = transform.position;
                var c = Target.Position + Vector3.up * 0.2f;
                var fwd = Vector3.ProjectOnPlane(c - from, Vector3.up);
                fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
                var side = Vector3.Cross(Vector3.up, fwd);
                float rim = Target.Radius * 0.8f;
                m_points[0] = c; m_points[1] = c - fwd * rim; m_points[2] = c + side * rim; m_points[3] = c - side * rim;
                DebugLog?.Clear();
                DropStaleProxies();

                // 1. Coarse: big models whose box collider touches a line of sight. A thin capsule rather than a ray, so a
                //    box holding the camera counts too (2026-12-23, Map 9 fountain).
                m_candidates.Clear();
                for (int p = 0; p < m_points.Length; p++)
                {
                    int n = Physics.OverlapCapsuleNonAlloc(from, m_points[p], 0.02f, m_hits, 1 << GameLayers.OnGround, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var rb = m_hits[i].attachedRigidbody;
                        if (!rb || !Map.ByBody.TryGetValue(rb, out var e) || e.Current == Edible.State.Eaten) continue;
                        // A building already collapsing (its bottom floor eaten) tumbles down onto the hole: keep it solid.
                        if (e.Group != null && e.IsBuilding && e.Current != Edible.State.Idle) continue;
                        // Only models bigger than the hole get in the way; small ones stay solid.
                        if (!BiggerThanHole(e)) continue;
                        m_candidates.Add(e);
                    }
                }

                // 2. Exact: the box is far bigger than a castle or carousel (empty corners, the space in front of the
                //    stairs, above the roof), so it faded models the hole only stood near, or that sat behind the camera
                //    (2026-12-24, Map 10). A line of sight must cross the model's real mesh (copies in a physics scene of
                //    their own, so they never touch the game's physics).
                m_covering.Clear();
                m_blocked.Clear();
                if (m_candidates.Count > 0 && EnsureProxyScene())
                {
                    bool moved = false;
                    foreach (var e in m_candidates) moved |= SyncProxy(ProxyOf(e));
                    if (moved) Physics.SyncTransforms();
                    for (int p = 0; p < m_points.Length; p++)
                    {
                        var dir = m_points[p] - from;
                        float dist = dir.magnitude;
                        int n = m_proxyPhysics.Raycast(from, dir / dist, m_proxyHits, dist, ~0, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < n; i++)
                            if (m_proxyOwner.TryGetValue(m_proxyHits[i].collider, out var e) && m_candidates.Contains(e))
                            {
                                m_blocked.TryGetValue(e, out int mask);
                                m_blocked[e] = mask | (1 << p);
                                if (DebugLog != null) DebugLog.Append($"ray {p} hits {e.name} at {e.transform.position:F1} point {m_proxyHits[i].point:F1} {m_proxyHits[i].distance:F1}/{dist:F1}").AppendLine();
                            }
                    }
                }
                // Covered = the centre or the near rim hidden, or both side rims. One side rim alone is only the
                // model's edge clipping the hole (2026-12-24: a castle wall beside the hole faded).
                foreach (var kv in m_blocked)
                    if ((kv.Value & 0b0011) != 0 || (kv.Value & 0b1100) == 0b1100) m_covering.Add(kv.Key);
                foreach (var e in m_candidates)
                    if (!ProxyOf(e).Exact)
                    {
                        m_covering.Add(e); // no readable mesh: the box decides
                        if (DebugLog != null) DebugLog.Append($"box hits {e.name} at {e.transform.position:F1}").AppendLine();
                    }

                foreach (var e in m_covering)
                    foreach (var member in ClusterOf(e))
                    {
                        // Pieces of the stack the hole can already swallow (or that are dropping in) stay solid too.
                        if (!member || member.Current != Edible.State.Idle) continue;
                        // Floors of one building fade together: a small roof slice must not stay solid above see-through floors.
                        if (!BiggerThanHole(member) && !GroupTooBig(member) && !(RideOf(member) is Edible ride && ride.Current == Edible.State.Idle && BiggerThanHole(ride))) continue;
                        if (!m_rendererCache.TryGetValue(member, out var rends)) m_rendererCache[member] = rends = member.GetComponentsInChildren<Renderer>(true);
                        foreach (var r in rends) if (r) m_wanted.Add(r);
                    }
            }
        }

        /// <summary>Mesh copies of one model in the proxy physics scene.</summary>
        class Proxy { public Transform[] Src; public Transform[] Dst; public bool Exact; }

        bool EnsureProxyScene()
        {
            if (m_proxyScene.IsValid()) return true;
            m_proxyScene = UnityEngine.SceneManagement.SceneManager.CreateScene("OccluderProxies_" + GetInstanceID(),
                new UnityEngine.SceneManagement.CreateSceneParameters(UnityEngine.SceneManagement.LocalPhysicsMode.Physics3D));
            m_proxyPhysics = m_proxyScene.GetPhysicsScene();
            return m_proxyScene.IsValid();
        }

        Proxy ProxyOf(Edible e)
        {
            if (m_proxies.TryGetValue(e, out var proxy)) return proxy;
            proxy = new Proxy();
            m_proxies[e] = proxy;
            // The model's meshes: one LOD level when it has LODs (the second one, close enough and lighter to cook).
            var filters = new List<MeshFilter>();
            var lodGroup = e.GetComponentInChildren<LODGroup>();
            if (lodGroup)
            {
                var lods = lodGroup.GetLODs();
                if (lods.Length > 0)
                    foreach (var r in lods[Mathf.Min(1, lods.Length - 1)].renderers)
                        if (r && r.TryGetComponent<MeshFilter>(out var f)) filters.Add(f);
            }
            if (filters.Count == 0)
                foreach (var f in e.GetComponentsInChildren<MeshFilter>())
                    if (f.TryGetComponent<Renderer>(out var r) && r.enabled) filters.Add(f);
            if (filters.Count == 0 || !m_proxyScene.IsValid()) return proxy;
            foreach (var f in filters) if (!f.sharedMesh || !f.sharedMesh.isReadable) return proxy;

            proxy.Src = new Transform[filters.Count];
            proxy.Dst = new Transform[filters.Count];
            for (int i = 0; i < filters.Count; i++)
            {
                var go = new GameObject(e.name + "_occluder");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, m_proxyScene);
                var mc = go.AddComponent<MeshCollider>();
                proxy.Src[i] = filters[i].transform;
                proxy.Dst[i] = go.transform;
                go.transform.SetPositionAndRotation(proxy.Src[i].position, proxy.Src[i].rotation);
                go.transform.localScale = proxy.Src[i].lossyScale;
                mc.sharedMesh = filters[i].sharedMesh;
                m_proxyOwner[mc] = e;
            }
            proxy.Exact = true;
            return proxy;
        }

        /// <summary>Moves the copies onto the model (rides and spinning parts move); true when one moved.</summary>
        static bool SyncProxy(Proxy proxy)
        {
            if (!proxy.Exact) return false;
            bool moved = false;
            for (int i = 0; i < proxy.Src.Length; i++)
            {
                var s = proxy.Src[i];
                var d = proxy.Dst[i];
                if (!s || !d) continue;
                if (s.position == d.position && s.rotation == d.rotation) continue;
                d.SetPositionAndRotation(s.position, s.rotation);
                d.localScale = s.lossyScale;
                moved = true;
            }
            return moved;
        }

        /// <summary>Drops the copies of models that were eaten or started falling.</summary>
        void DropStaleProxies()
        {
            m_staleProxies.Clear();
            foreach (var kv in m_proxies)
                if (!kv.Key || kv.Key.Current != Edible.State.Idle) m_staleProxies.Add(kv.Key);
            foreach (var e in m_staleProxies) DestroyProxy(e);
        }

        void DestroyProxy(Edible e)
        {
            if (!m_proxies.TryGetValue(e, out var proxy)) return;
            if (proxy.Dst != null)
                foreach (var d in proxy.Dst)
                    if (d)
                    {
                        m_proxyOwner.Remove(d.GetComponent<MeshCollider>());
                        Destroy(d.gameObject);
                    }
            m_proxies.Remove(e);
        }

        void OnDestroy()
        {
            if (m_proxyScene.IsValid() && m_proxyScene.isLoaded) UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(m_proxyScene);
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
            // A ride and what it carries fade together (2026-12-28: the ferris wheel faded, its cabins stayed solid).
            // The cabins hang inside the frame's height, so the stacking test below does not link them.
            if (RideOf(start) is Edible ride && seen.Add(ride)) cluster.Add(ride);

            for (int i = 0; i < cluster.Count && cluster.Count < MaxCluster; i++)
            {
                var c = cluster[i];
                if (c.DropOnFall != null)
                    foreach (var d in c.DropOnFall) if (d && seen.Add(d)) cluster.Add(d);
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

        /// <summary>The ride an edible is carried by (a cabin's ferris wheel), from the map's DropOnFall lists.</summary>
        Edible RideOf(Edible e)
        {
            if (m_rideOf == null)
            {
                m_rideOf = new Dictionary<Edible, Edible>();
                foreach (var r in Map.Edibles)
                    if (r && r.DropOnFall != null)
                        foreach (var d in r.DropOnFall) if (d) m_rideOf[d] = r;
            }
            return m_rideOf.TryGetValue(e, out var ride) ? ride : null;
        }

        /// <summary>A building piece whose group still has a standing piece the hole cannot swallow.</summary>
        /// <summary>
        /// A model bigger than the hole: one it cannot eat yet, or one wider than the opening. Since 2026-12-19 the hole
        /// eats by item level (fixed widths, LevelGrowth.WidthsByHand), so CanSwallow alone also passed the enlarged
        /// landmarks of the hole's own level and they stayed solid over the hole (2026-12-21, all maps).
        /// </summary>
        bool BiggerThanHole(Edible e) => !Target.CanSwallow(e) || e.FitSize > Target.Radius * 2f * Hole.FitSlack;

        bool GroupTooBig(Edible e)
        {
            if (e.Group == null || !e.IsBuilding) return false;
            foreach (var m in e.Group.Members)
                if (m && m.Current == Edible.State.Idle && BiggerThanHole(m)) return true;
            return false;
        }

        static bool Stacked(Bounds a, Bounds b)
        {
            float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
            float oz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
            if (ox <= 0f || oz <= 0f) return false;
            float smaller = Mathf.Min(a.size.x * a.size.z, b.size.x * b.size.z);
            if (ox * oz < smaller * 0.4f) return false;
            // One must sit on the other: its bottom clearly above the other's bottom. Two models standing on the same
            // ground side by side are not a stack (2026-12-28, Map 10: a carousel and food cart inside a castle's box
            // faded with the castle).
            var lower = a.min.y <= b.min.y ? a : b;
            var upper = a.min.y <= b.min.y ? b : a;
            if (upper.min.y < lower.min.y + 0.5f) return false;
            // ...and rest on its top: a carousel's horses 1 m up beside a 35 m castle are not on the castle.
            float gap = upper.min.y - lower.max.y;
            return gap < 0.3f && gap > -1f;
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
            m_staleProxies.Clear();
            m_staleProxies.AddRange(m_proxies.Keys);
            foreach (var e in m_staleProxies) DestroyProxy(e);
            m_proxies.Clear();
            m_proxyOwner.Clear();
            m_rideOf = null;
        }
    }
}
