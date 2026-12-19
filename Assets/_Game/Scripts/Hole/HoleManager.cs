using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Owns all holes in a match: spawning, falling-object resolution, hole-eats-hole and respawns.
    /// </summary>
    public class HoleManager : MonoBehaviour
    {
        [SerializeField] Shader m_maskShader;
        [SerializeField] Shader m_interiorShader;
        [SerializeField] Shader m_rimShader;

        public readonly List<Hole> Holes = new List<Hole>();
        public Hole Player { get; private set; }
        public MapRuntime Map { get; private set; }
        public bool Running { get; set; }
        /// <summary>The manager of the current match (movers and panicking people look up holes through it).</summary>
        public static HoleManager Active { get; private set; }

        public event Action<Hole, Hole> OnHoleKilled; // killer, victim

        readonly List<Edible> m_falling = new List<Edible>();
        readonly Dictionary<Hole, float> m_respawnAt = new Dictionary<Hole, float>();

        static readonly Color[] BotColors =
        {
            new Color(1f, 0.78f, 0.1f), new Color(0.62f, 0.3f, 1f), new Color(0.15f, 0.85f, 0.45f),
            new Color(1f, 0.45f, 0.15f), new Color(1f, 0.3f, 0.65f), new Color(0.1f, 0.85f, 0.9f),
            new Color(0.95f, 0.2f, 0.25f), new Color(0.6f, 0.9f, 0.2f),
        };
        static readonly string[] BotNames =
        {
            "Gravthid", "Kalar", "Solaris", "Hell_Forge", "Vortex", "Nebula", "Abyss", "Zorro", "Mochi", "Pixel",
            "Blackout", "Tornado", "Kraken", "Gobbler", "Munchie", "Shadow", "Echo", "Titan",
        };

        int m_nameStart;

        public void Setup(MapRuntime map)
        {
            Map = map;
            Active = this;
            GameLayers.ConfigureCollisionMatrix();
        }

        public Hole SpawnHole(bool isPlayer, int index, int startLevel)
        {
            var go = new GameObject(isPlayer ? "PlayerHole" : "BotHole_" + index);
            go.transform.SetParent(transform, false);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var hole = go.AddComponent<Hole>();
            hole.IsPlayer = isPlayer;
            // The player's rim is the equipped shop skin.
            hole.Color = isPlayer ? Meta.SkinColor(Meta.SelectedSkin, Time.time) : BotColors[index % BotColors.Length];
            // One random start per match, then consecutive names: bots never share a name.
            if (!isPlayer && index == 0) m_nameStart = UnityEngine.Random.Range(0, BotNames.Length);
            hole.DisplayName = isPlayer ? "You" : BotNames[(m_nameStart + index) % BotNames.Length];
            var visual = go.AddComponent<HoleVisual>();
            visual.Build(hole.Color, m_maskShader, m_interiorShader, m_rimShader);
            var start = isPlayer && Map.PlayerStart.HasValue ? Map.PlayerStart.Value
                : !isPlayer && index < Map.BotStarts.Count ? Map.BotStarts[index] : PickSpawnPoint();
            hole.Init(Map, visual, start, startLevel);
            Holes.Add(hole);
            if (isPlayer)
            {
                Player = hole;
                ApplyPlayerSkin();
            }
            return hole;
        }

        /// <summary>The equipped shop skin on the player's hole: rim colour, or the textured rim of skins with art.</summary>
        public void ApplyPlayerSkin()
        {
            if (!Player) return;
            var skin = Meta.Skins[Meta.SelectedSkin];
            Player.SetColor(Meta.SkinColor(Meta.SelectedSkin, Time.time));
            Player.SetSkin(GameArt.I.HoleSkin(skin.Art), GameArt.I.HoleSkinMaterial);
        }

        public void Clear()
        {
            foreach (var h in Holes) if (h) Destroy(h.gameObject);
            Holes.Clear();
            m_falling.Clear();
            m_fallingSet.Clear();
            m_respawnAt.Clear();
            Player = null;
            Map = null;
        }

        public Vector3 PickSpawnPoint()
        {
            // Prefer spots next to small, still-available food and far from other holes.
            Vector3 best = Map.RandomPointInBounds();
            float bestScore = float.MinValue;
            var edibles = Map.Edibles;
            for (int i = 0; i < 24; i++)
            {
                Vector3 p;
                if (edibles.Count > 0 && i < 18)
                {
                    var e = edibles[UnityEngine.Random.Range(0, edibles.Count)];
                    if (e.Current == Edible.State.Eaten || e.Metric > 2.5f) continue;
                    var c = e.WorldBounds().center;
                    p = Map.Clamp(c + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0, UnityEngine.Random.Range(-2f, 2f)), 3f);
                }
                else p = Map.SpawnPoints.Count > 0 ? Map.SpawnPoints[UnityEngine.Random.Range(0, Map.SpawnPoints.Count)] : Map.RandomPointInBounds();
                if (!Map.IsOnGround(p)) continue;

                float nearest = 60f;
                foreach (var h in Holes)
                    if (h.Alive) nearest = Mathf.Min(nearest, Vector3.Distance(h.Position, p) - h.Radius);
                float score = Mathf.Min(nearest, 25f) + UnityEngine.Random.Range(0f, 3f);
                if (nearest < 8f) score -= 50f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        void FixedUpdate()
        {
            if (Map == null) return;
            ResolveFalling();
            if (Running) ResolveHoleVsHole();
            if (LogFast) ReportFast();
        }

        /// <summary>Dev: logs objects flung faster than this (m/s, sideways) (Tools/Hole Dev/Log Fast Objects).</summary>
        public static bool LogFast;
        readonly HashSet<Edible> m_reportedFast = new HashSet<Edible>();
        void ReportFast()
        {
            foreach (var e in Map.Edibles)
            {
                if (!e || e.Body.isKinematic || e.Current == Edible.State.Eaten) continue;
                var v = e.Body.linearVelocity; v.y = 0;
                if (v.magnitude < 4f || !m_reportedFast.Add(e)) continue;
                var b = e.WorldBounds();
                var h = NearestHole(b.center);
                var d = h ? b.center - h.Position : Vector3.zero; d.y = 0;
                Debug.Log($"[Fast] {e.name} {v.magnitude:F1} m/s state {e.Current} layer {LayerMask.LayerToName(e.gameObject.layer)} min.y {b.min.y:F2} hole {d.magnitude:F2}/{(h ? h.Radius : 0):F2} holeSpeed {(h ? h.Velocity.magnitude : 0):F1} age {Time.time - e.FallStartTime:F2}");
            }
        }

        void Update()
        {
            if (Map == null || m_respawnAt.Count == 0) return;
            var ready = ListPool.Get();
            foreach (var kv in m_respawnAt) if (Time.time >= kv.Value) ready.Add(kv.Key);
            foreach (var h in ready)
            {
                m_respawnAt.Remove(h);
                if (h) h.Respawn(PickSpawnPoint());
            }
            ListPool.Release(ready);
        }

        void OnEnable()
        {
            Edible.FallingStarted += Track;
            Edible.SupportLost += ReleaseStackAbove;
        }

        void OnDisable()
        {
            Edible.FallingStarted -= Track;
            Edible.SupportLost -= ReleaseStackAbove;
        }

        // ---------------------------------------------------------------- nothing stays up in the air

        const float RaisedAbove = 1f;
        const float SweepInterval = 0.1f;
        const int SweepBatch = 40;

        /// <summary>Everything standing above the ground. A hole skips raised items, so one left floating could never be eaten.</summary>
        readonly List<Edible> m_raised = new List<Edible>();
        MapRuntime m_raisedMap;
        int m_sweepIndex;
        int m_sweepLeft;
        float m_nextSweep;

        /// <summary>A few items a step, one full round after anything was swallowed and one at the start of a map.</summary>
        void SweepFloating()
        {
            if (m_raisedMap != Map)
            {
                m_raisedMap = Map;
                m_raised.Clear();
                foreach (var e in Map.Edibles)
                    if (e && e.WorldBounds().min.y > Map.GroundY + RaisedAbove) m_raised.Add(e);
                m_sweepIndex = 0;
                m_sweepLeft = m_raised.Count;
            }
            if (m_sweepLeft <= 0 || m_raised.Count == 0 || Time.time < m_nextSweep) return;
            m_nextSweep = Time.time + SweepInterval;
            for (int n = 0; n < SweepBatch && m_sweepLeft > 0 && m_raised.Count > 0; n++, m_sweepLeft--)
            {
                if (m_sweepIndex >= m_raised.Count) m_sweepIndex = 0;
                var e = m_raised[m_sweepIndex];
                if (!e || e.Current == Edible.State.Eaten)
                {
                    m_raised.RemoveAt(m_sweepIndex);
                    continue;
                }
                m_sweepIndex++;
                if (e.Current == Edible.State.Idle && e.WorldBounds().min.y > Map.GroundY + RaisedAbove && !e.HasSupport()) e.MakeLoose();
            }
        }

        void Track(Edible e)
        {
            if (m_fallingSet.Add(e)) m_falling.Add(e);
            ReleaseStackAbove(e);
        }

        static void SetPassRim(Edible e, Hole hole)
        {
            if (e.PassesRimOf == hole) return;
            if (e.PassesRimOf) Ignore(e, e.PassesRimOf, false);
            e.PassesRimOf = hole;
            if (hole) Ignore(e, hole, true);
        }

        /// <summary>
        /// Something falling into a hole touches that hole's walls only. Every hole's apron reaches 20 m out under the
        /// ground, so with another hole close by the piece used to come to rest on that hole's apron, in the middle of
        /// its own opening, and hang there. Redone when a hole comes near, a wall is resized (a resized or re-enabled
        /// collider forgets what it ignored), or the piece changes hole.
        /// </summary>
        void SyncWalls(Edible e, Hole owner, Bounds b)
        {
            int key = 17;
            float reach = Mathf.Max(b.extents.x, b.extents.z) + 2f;
            for (int i = 0; i < Holes.Count; i++)
            {
                var h = Holes[i];
                // A dead hole's walls are switched off (and cannot be told what to ignore); respawning bumps its version.
                bool near = h.Alive && (h == owner || h == e.PassesRimOf || NearWalls(h, b.center, reach));
                key = key * 31 + (near ? h.WallsVersion * 4 + (h == owner ? 1 : 0) + (h == e.PassesRimOf ? 2 : 0) + 1 : 0);
            }
            if (key == 0) key = 1;
            if (key == e.WallKey) return;
            e.WallKey = key;
            foreach (var h in Holes)
            {
                if (!h.Alive) continue;
                if (h == owner) Ignore(e, h, h == e.PassesRimOf);
                else if (h == e.PassesRimOf || NearWalls(h, b.center, reach)) Ignore(e, h, true);
            }
        }

        static bool NearWalls(Hole h, Vector3 p, float reach)
        {
            var d = h.Position - p;
            d.y = 0f;
            float r = h.Radius + HoleVisual.WallThickness(h.Radius) + reach;
            return d.sqrMagnitude < r * r;
        }

        static void Ignore(Edible e, Hole hole, bool ignore)
        {
            var walls = hole.Walls;
            if (walls == null || e.Colliders == null) return;
            foreach (var c in e.Colliders)
                if (c) foreach (var w in walls) if (w) Physics.IgnoreCollision(c, w, ignore);
        }


        readonly Collider[] m_stackHits = new Collider[64];
        readonly Queue<Edible> m_stackQueue = new Queue<Edible>();
        readonly HashSet<Edible> m_stackSeen = new HashSet<Edible>();

        /// <summary>
        /// Whatever rests on a piece that starts falling (upper floors, roof, props on top) loses its support:
        /// make it a physics body so it drops instead of floating. Works for any map hierarchy.
        /// </summary>
        void ReleaseStackAbove(Edible start)
        {
            if (Map == null) return;
            m_sweepLeft = m_raised.Count;
            m_stackQueue.Clear();
            m_stackSeen.Clear();
            m_stackQueue.Enqueue(start);
            m_stackSeen.Add(start);
            int guard = 0;
            while (m_stackQueue.Count > 0 && guard++ < 128)
            {
                var below = m_stackQueue.Dequeue();
                var b = below.WorldBounds();
                // Thin slab around the top face of the supporting piece.
                var center = new Vector3(b.center.x, b.max.y, b.center.z);
                var half = new Vector3(b.extents.x * 0.9f, 0.35f, b.extents.z * 0.9f);
                int n = Physics.OverlapBoxNonAlloc(center, half, m_stackHits, Quaternion.identity, 1 << GameLayers.OnGround, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var rb = m_stackHits[i].attachedRigidbody;
                    if (!rb || !Map.ByBody.TryGetValue(rb, out var above) || !m_stackSeen.Add(above)) continue;
                    if (above.Current == Edible.State.Eaten) continue;
                    var ab = above.WorldBounds();
                    // On top (pieces of ripped stacks often overlap the one below): starts clearly higher. Neighbours standing beside it start at the same height.
                    if (ab.min.y < b.min.y + 0.3f || ab.center.y < b.center.y + 0.3f) continue;
                    // A piece already moving still holds up whatever is on it: keep going up through it.
                    above.MakeLoose();
                    m_stackQueue.Enqueue(above);
                }
            }
        }

        readonly HashSet<Edible> m_fallingSet = new HashSet<Edible>();

        /// <summary>
        /// Extra downward acceleration (m/s²) on top of gravity while something falls into a hole. The project's
        /// gravity is -100: 140 more makes 240, four times the 60 used before, so everything falls and tips in twice as
        /// fast (a tower fully over the opening goes down in about half a second).
        /// </summary>
        public static float FallBoost = 140f;
        /// <summary>Seconds a piece may sit across the opening, its middle over the gap and not dropping, before it drops past the edge.</summary>
        public static float LyingAcrossAfter = 0.1f;
        /// <summary>A small piece goes past the edge only with less than this share of its width outside the black.</summary>
        public static float PassOutside = 0.25f;
        /// <summary>Pieces wider than this share of the hole's radius count as big: any middle over the gap lets them past the edge.</summary>
        public static float BigFit = 1f;
        /// <summary>Resting on one side of the edge this long, it slides in towards the centre (m/s², plus a share of the hole's speed).</summary>
        public static float EdgeSlideAfter = 0.08f, EdgeSlide = 45f, EdgeFollow = 6f;
        /// <summary>Logs every swallow with its fall time (Tools/Hole Dev/Log Swallow Times).</summary>
        public static bool LogSwallows;

        void ResolveFalling()
        {
            SweepFloating();
            float g = Map.GroundY;
            for (int i = m_falling.Count - 1; i >= 0; i--)
            {
                var e = m_falling[i];
                if (e.Current != Edible.State.Falling)
                {
                    m_falling.RemoveAt(i);
                    m_fallingSet.Remove(e);
                    continue;
                }
                var owner = e.Owner;
                var b = e.WorldBounds();
                float age = Time.time - e.FallStartTime;
                // Seen falling a little way down the shaft before it counts (reference video), deeper for bigger holes.
                float visibleDepth = owner ? Mathf.Clamp(owner.Radius * 1.2f + 1.5f, 2.5f, 12f) : 0.4f;
                bool deep = b.max.y < g - visibleDepth || b.min.y < g - 30f;

                if (deep || !owner)
                {
                    if (!owner) owner = NearestHole(b.center);
                    if (owner) owner.Consume(e);
                    if (LogSwallows) Debug.Log($"[Swallow] {e.name} {age:F2}s size {e.WorldBounds().size.y:F1}m tall");
                    SwallowEventDispatcher.RaiseCompleted(e, owner, age);
                    e.MarkEaten();
                    m_falling.RemoveAt(i);
                    m_fallingSet.Remove(e);
                    continue;
                }

                // The hole is only a round gap in the ground: nothing pulls, nothing is dragged down by script. What is
                // over the gap falls by gravity, what hangs over the edge rests on the apron round it (the ground there)
                // and tips in only if its weight is over the gap, or stays put.
                var rb = e.Body;
                SyncWalls(e, owner, b);
                float gap = GapToBox(owner.Position, b);
                if (!owner.Alive || gap > owner.Radius)
                {
                    // No part of it over the opening any more (the hole moved on): it is on the ground again.
                    var other = HoleOver(b, e);
                    if (other) { e.TransferOwner(other); continue; }
                    SetPassRim(e, null);
                    if (b.min.y < g) rb.position += Vector3.up * (g - b.min.y);
                    // Whatever speed it has came from the hole's walls carrying it: put down, it stays where it is.
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    e.StopFalling();
                    m_falling.RemoveAt(i);
                    m_fallingSet.Remove(e);
                    continue;
                }

                // Half under the ground, a piece too long to lie flat in the opening, or one tumbled and wedged across the
                // shaft (it has stopped), goes past its walls instead of hanging there. What is still falling freely stays
                // inside the shaft and moves with the hole: let out, a fast hole left it behind under the ground and it
                // popped back up beside it.
                bool still = (rb.linearVelocity - owner.Velocity).sqrMagnitude < 1f && rb.angularVelocity.sqrMagnitude < 0.25f;
                if (!e.PassesRimOf && b.center.y < g && (e.FitSize > owner.Radius * 2f || still))
                    SetPassRim(e, owner);
                // Resting on the edge with nearly all of it over the black, or lying across the opening (it covers the
                // hole's centre: an item about as wide as the hole, a Ferris wheel on its side): it will not tip in by
                // itself, so after a moment it goes past the edge. Not a piece still largely over the blue rim: let
                // through there it sank straight down through the rim (player video 2026-11-13); that one slides in. Judged by its own drop speed, not relative to the hole: the edge does not drag
                // it along, so on a moving hole it never counted as resting and was put back on the ground beside it.
                var mid = b.center - owner.Position;
                mid.y = 0f;
                bool notDropping = rb.linearVelocity.y > -2f;
                // Big pieces (wider than the radius: buildings, floors) keep the quick rule, any middle over the gap: they
                // wedge against each other and the rim and dropped slowly, and nobody reads them as sinking through it.
                bool big = e.FitSize > owner.Radius * BigFit;
                float half = Mathf.Max(b.extents.x, b.extents.z);
                float outside = (mid.magnitude + half - owner.Radius) / (2f * half);
                bool spans = big ? mid.magnitude < owner.Radius : outside < PassOutside
                    || (Mathf.Abs(owner.Position.x - b.center.x) < b.extents.x * 0.8f && Mathf.Abs(owner.Position.z - b.center.z) < b.extents.z * 0.8f);
                e.RimStall = !e.PassesRimOf && notDropping && spans ? e.RimStall + Time.fixedDeltaTime : 0f;
                // Resting on one side of the edge with its middle already over the black: it should tip in, but the hole
                // slid on before it did (it was put back beside the hole) or it balanced there. A short slide towards the
                // centre takes it over the edge into the black, never down through the blue rim.
                bool onEdge = !e.PassesRimOf && notDropping && !spans && mid.magnitude < owner.Radius;
                e.EdgeStall = onEdge ? e.EdgeStall + Time.fixedDeltaTime : 0f;
                if (e.EdgeStall > EdgeSlideAfter)
                {
                    var inward = -mid.normalized * EdgeSlide;
                    rb.AddForce(inward + owner.Velocity * EdgeFollow, ForceMode.Acceleration);
                }
                if (!e.PassesRimOf && e.RimStall > LyingAcrossAfter)
                    SetPassRim(e, owner);
                // Hole widths set by hand: a piece wider than the opening, once past the rim, would rest on what stands
                // round the hole and hang there; it drops straight through instead.
                if (LevelGrowth.WidthsByHand && e.PassesRimOf == owner && e.gameObject.layer != GameLayers.WideDrop
                    && e.FitSize > owner.Radius * 2f * Hole.FitSlack)
                    GameLayers.SetLayerRecursive(e.gameObject, GameLayers.WideDrop);
                rb.AddForce(Vector3.down * FallBoost, ForceMode.Acceleration);

            }
        }

        /// <summary>Horizontal distance from a point to the nearest point of a box (0 inside it).</summary>
        static float GapToBox(Vector3 p, Bounds b)
        {
            float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
            float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        Hole HoleOver(Bounds b, Edible e)
        {
            foreach (var h in Holes)
                if (h.Alive && h.CanSwallow(e) && GapToBox(h.Position, b) < h.Radius) return h;
            return null;
        }

        Hole NearestHole(Vector3 p)
        {
            Hole best = null;
            float bd = float.MaxValue;
            foreach (var h in Holes)
            {
                if (!h.Alive) continue;
                float d = (h.Position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }

        /// <summary>A hole no other hole may eat (the player during the finale train).</summary>
        public static Hole Shielded;

        void ResolveHoleVsHole()
        {
            for (int i = 0; i < Holes.Count; i++)
            {
                var a = Holes[i];
                if (!a.Alive) continue;
                for (int j = 0; j < Holes.Count; j++)
                {
                    var b = Holes[j];
                    if (i == j || !b.Alive || a.SizeLevel <= b.SizeLevel || b == Shielded) continue;
                    if (a.Radius < b.Radius * 1.08f) continue;
                    var d = a.Position - b.Position;
                    d.y = 0;
                    if (d.magnitude < a.Radius - b.Radius * 0.35f)
                    {
                        b.Die();
                        a.RegisterKill(b);
                        m_respawnAt[b] = Time.time + 3f;
                        OnHoleKilled?.Invoke(a, b);
                    }
                }
            }
        }

        public float RespawnTimeLeft(Hole h) => m_respawnAt.TryGetValue(h, out var t) ? Mathf.Max(0, t - Time.time) : 0f;

        static class ListPool
        {
            static readonly Stack<List<Hole>> s_pool = new Stack<List<Hole>>();
            public static List<Hole> Get() => s_pool.Count > 0 ? s_pool.Pop() : new List<Hole>();
            public static void Release(List<Hole> l) { l.Clear(); s_pool.Push(l); }
        }
    }
}
