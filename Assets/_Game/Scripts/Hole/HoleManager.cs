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
            PassRimIfInside(e, e.Owner);
            ReleaseStackAbove(e);
        }

        /// <summary>
        /// Reference video: what lies (almost) wholly over the opening drops straight in, what hangs over the edge
        /// rests on the rim and tips in. Something that fits goes through this hole's rim; the rest keeps touching it.
        /// </summary>
        static void PassRimIfInside(Edible e, Hole hole)
        {
            if (!hole || hole.Walls == null) { SetPassRim(e, null); return; }
            var b = e.WorldBounds();
            float far = 0f;
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? b.min.x : b.max.x, z = (i & 2) == 0 ? b.min.z : b.max.z;
                far = Mathf.Max(far, new Vector2(x - hole.Position.x, z - hole.Position.z).magnitude);
            }
            // The world box of a turned object is wider than the object itself: a little slack.
            SetPassRim(e, far < hole.Radius * RimSlack ? hole : null);
        }

        static void SetPassRim(Edible e, Hole hole)
        {
            if (e.PassesRimOf == hole) return;
            if (e.PassesRimOf) Ignore(e, e.PassesRimOf, false);
            e.PassesRimOf = hole;
            if (hole) Ignore(e, hole, true);
        }

        static void Ignore(Edible e, Hole hole, bool ignore)
        {
            var walls = hole.Walls;
            if (walls == null || e.Colliders == null) return;
            foreach (var c in e.Colliders)
                if (c) foreach (var w in walls) if (w) Physics.IgnoreCollision(c, w, ignore);
        }

        /// <summary>How far past the opening's radius an object's world box may reach and still drop straight.</summary>
        public static float RimSlack = 1.15f;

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
        /// gravity is -100 (from the original game): taking 40 off gives the reference video's timing (a 6-floor
        /// tower fully over the opening goes down in about a second).
        /// </summary>
        public static float FallBoost = -40f;
        /// <summary>Pull (per metre off centre, m/s²) on a piece resting on the rim towards the hole's middle.</summary>
        public static float RimPull = 14f;
        /// <summary>Footprint over this many opening diameters: too wide to fall in by physics, dropped by script.</summary>
        public static float TooWide = 1.2f;
        /// <summary>Logs every swallow with its fall time (Tools/Hole Dev/Log Swallow Times).</summary>
        public static bool LogSwallows;
        /// <summary>Seconds after which a piece still near the top of the hole is dragged down by script.</summary>
        public static float StuckSeconds = 1.8f;

        /// <summary>Seconds of free physics (tipping over the rim) before the scripted drop takes over.</summary>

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
                bool timeout = age > 4f;

                if (deep || timeout || !owner)
                {
                    if (!owner) owner = NearestHole(b.center);
                    if (owner) owner.Consume(e);
                    if (LogSwallows) Debug.Log($"[Swallow] {e.name} {age:F2}s {(e.PassesRimOf ? "straight" : "over rim")} size {e.WorldBounds().size.y:F1}m tall");
                    SwallowEventDispatcher.RaiseCompleted(e, owner, age);
                    e.MarkEaten();
                    m_falling.RemoveAt(i);
                    m_fallingSet.Remove(e);
                    continue;
                }

                var to = owner.Position - b.center;
                to.y = 0;
                float dist = to.magnitude;

                // Falls by physics: it rests on the apron round the opening where it hangs over the edge, so it tips in
                // over the rim, and a stack fully over the opening drops straight. Only something that has stopped
                // moving after a while (wedged on the rim) is dragged down by script (never stuck for good).
                // Wider than the opening (a group of workers on one base, a long wall piece on a small hole) it can never
                // fall in by physics: it tips in by script, as before.
                bool tooWide = Mathf.Max(b.size.x, b.size.z) > owner.Radius * 2f * TooWide && b.min.y > g - 1f;
                // The video takes at most about 1.8 s even for a building tipping over the rim: anything still showing above
                // the ground by then is on its way down by script.
                bool stuck = age > StuckSeconds && (e.Body.linearVelocity.sqrMagnitude < 4f || b.max.y > g - 0.5f);
                if (e.Sinking || (owner.Alive && (stuck || (tooWide && age > GameplayVFXProfile.I.Swallow.For(e.SwallowKind).TipSeconds))))
                {
                    e.SinkStep(owner.Position, Time.fixedDeltaTime);
                    continue;
                }

                // Same reach as the grab (magnet pulls from 1.6x the radius): with the plain radius here a magnet
                // grab was dropped again next step, re-grabbed, dropped... and sat on the rim forever.
                float reach = owner.Radius * (owner.Magnetic ? Hole.MagnetReach : 1f);
                if (!owner.Alive || (dist > reach + e.Metric * 0.5f && b.min.y > g - 0.3f))
                {
                    // Hole moved away before it dropped: put it back on the ground (or hand it to another hole).
                    var other = HoleContaining(b.center, e);
                    if (other) { e.TransferOwner(other); PassRimIfInside(e, other); }
                    else
                    {
                        SetPassRim(e, null);
                        e.StopFalling();
                        m_falling.RemoveAt(i);
                        m_fallingSet.Remove(e);
                    }
                    continue;
                }

                // Still resting on the rim: pulled towards the middle so it leans, slides in and drops (the cars and the
                // red block in the video); once it fits in the opening (or the hole has grown round it) it drops straight.
                var rb = e.Body;
                // Wholly under the ground it is only seen through the opening: a long piece lying across the shaft
                // must not wedge between its walls.
                if (!e.PassesRimOf && b.max.y < g - 0.2f) SetPassRim(e, owner);
                if (!e.PassesRimOf && b.min.y > g - 3f)
                {
                    PassRimIfInside(e, owner);
                    if (dist > 0.05f) rb.AddForce(to / dist * Mathf.Min(dist * RimPull, 25f), ForceMode.Acceleration);
                }
                rb.AddForce(Vector3.down * FallBoost, ForceMode.Acceleration);
            }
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

        Hole HoleContaining(Vector3 p, Edible e)
        {
            foreach (var h in Holes)
            {
                if (!h.Alive || !h.CanSwallow(e)) continue;
                var d = h.Position - p;
                d.y = 0;
                if (d.magnitude < h.Radius) return h;
            }
            return null;
        }

        void ResolveHoleVsHole()
        {
            for (int i = 0; i < Holes.Count; i++)
            {
                var a = Holes[i];
                if (!a.Alive) continue;
                for (int j = 0; j < Holes.Count; j++)
                {
                    var b = Holes[j];
                    if (i == j || !b.Alive || a.SizeLevel <= b.SizeLevel) continue;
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
