using System;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// A hole (player or bot). Moves on the ground plane, grabs edibles that fit, grows with points.
    /// Movement input comes from a controller (PlayerController / BotBrain) via MoveInput.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Hole : MonoBehaviour
    {
        public string DisplayName = "Hole";
        public Color Color = new Color(0.2f, 0.55f, 1f);
        public bool IsPlayer;

        /// <summary>Desired move direction on XZ, magnitude 0..1.</summary>
        [NonSerialized] public Vector2 MoveInput;
        [NonSerialized] public float SpeedMultiplier = 1f;
        /// <summary>Power-up timers (Time.time until which the boost is active).</summary>
        [NonSerialized] public float SpeedBoostUntil, MagnetUntil;
        public bool SpeedBoosted => Time.time < SpeedBoostUntil;
        public bool Magnetic => Time.time < MagnetUntil;
        public const float SpeedBoostFactor = 1.45f, MagnetReach = 1.6f;

        public int Score { get; private set; }
        public int Xp { get; private set; }
        public int SizeLevel { get; private set; } = 1;
        public float Radius { get; private set; }
        public int Kills { get; private set; }
        public bool Alive { get; private set; } = true;
        public float SizeProgress => XpForLevel(SizeLevel + 1) == int.MaxValue ? 1f : Mathf.InverseLerp(XpForLevel(SizeLevel), XpForLevel(SizeLevel + 1), Xp);
        /// <summary>Largest edible footprint this hole can swallow.</summary>
        public float Capacity => Radius * 2f * 0.95f;

        /// <summary>What a hole of this size can swallow once fully grown.</summary>
        public static float CapacityForLevel(int level) => RadiusForLevel(level) * 2f * 0.95f;
        public Vector3 Position => transform.position;

        public event Action<Hole, int, Vector3> OnAte;        // hole, score gained, world pos
        public event Action<Hole, int> OnSizeUp;              // hole, new level
        public event Action<Hole, Hole> OnKilled;             // killer, victim
        public event Action<Hole, Edible> OnSwallowed;        // hole, edible that just dropped in

        MapRuntime m_map;
        HoleVisual m_visual;
        /// <summary>The rim and shaft colliders of this hole (only falling objects touch them).</summary>
        public BoxCollider[] Walls => m_visual ? m_visual.Walls : null;
        public int WallsVersion => m_visual ? m_visual.WallsVersion : 0;
        Rigidbody m_body;
        float m_targetRadius;
        readonly Collider[] m_overlap = new Collider[256];

        public const int BigKillSize = 8;

        public void FlashGrowth() => m_visual.Flash();

        /// <summary>Textured rim of a shop skin (null: the coloured glow ring).</summary>
        public void SetSkin(Sprite art, Material template) => m_visual.SetSkin(art, template);

        public void SetColor(Color c)
        {
            Color = c;
            m_visual.SetColor(c);
        }

        /// <summary>XP to reach a size. x3 since rounds run 5 minutes on denser maps: at x1.5 autopilot outgrew Level 1 (size 29) and ate it all in ~90 s.</summary>
        public static float GrowthCost = 3f;
        /// <summary>The first sizes stay quick (the linear part costs half), so a round still starts fast.</summary>
        public static int XpForLevel(int level) => LevelXp != null
            ? LevelXp[Mathf.Clamp(level, 1, LevelXp.Length - 1)]
            : Mathf.RoundToInt(GrowthCost * (1.2f * (level - 1) * (level - 1) + 0.5f * 3.5f * (level - 1)));
        public static float RadiusForLevel(int level) => LevelRadii != null
            ? LevelRadii[Mathf.Clamp(level, 1, LevelRadii.Length - 1)]
            : 0.9f + 0.31f * (level - 1);
        /// <summary>Set by LevelGrowth on generated levels (size k eats item level k); null on every other map.</summary>
        public static float[] LevelRadii;
        public static int[] LevelXp;

        public void Init(MapRuntime map, HoleVisual visual, Vector3 position, int startLevel)
        {
            m_map = map;
            m_visual = visual;
            m_body = GetComponent<Rigidbody>();
            m_body.isKinematic = true;
            m_body.interpolation = RigidbodyInterpolation.Interpolate;
            transform.position = map.Clamp(position, 2f);
            SizeLevel = Mathf.Max(1, startLevel);
            Xp = XpForLevel(SizeLevel);
            Radius = m_targetRadius = RadiusForLevel(SizeLevel);
            m_visual.SetRadius(Radius, map.GroundY);
        }

        // The camera pulls back ~14 m per metre of radius, so a big hole needs more world speed not to feel sluggish on screen.
        // 1.8 per metre: at size 8 the hole still crosses ~1.8 of its own widths a second (1.3 gave 1.6, it felt heavy).
        public float MoveSpeed => (5.8f + Radius * 1.8f) * SpeedScale * SpeedMultiplier * (SpeedBoosted ? SpeedBoostFactor : 1f);

        /// <summary>Seconds to reach full speed / to stop: a short ramp instead of instant start and stop.</summary>
        public static float AccelTime = 0.1f, StopTime = 0.07f;
        /// <summary>Seconds to swing to a heading that turns back against the current motion.</summary>
        public static float TurnTime = 0.1f;
        /// <summary>Top speed of all holes (HoleMovementController).</summary>
        public static float SpeedScale = 0.85f;
        Vector3 m_velocity;
        /// <summary>Current ground velocity from the stick (the camera leads with it).</summary>
        public Vector3 Velocity => Alive ? m_velocity : Vector3.zero;

        void FixedUpdate()
        {
            if (m_map == null || !Alive) return;
            // Waiting behind Home (or the match is over): no moving, no eating.
            if (HoleManager.Active && !HoleManager.Active.Running) return;

            var input = Vector2.ClampMagnitude(MoveInput, 1f);
            var cur = m_body.position;
            var target = new Vector3(input.x, 0, input.y) * MoveSpeed;
            float rampTime = target == Vector3.zero ? StopTime : Vector3.Dot(target, m_velocity) < 0f ? TurnTime : AccelTime;
            m_velocity = Vector3.MoveTowards(m_velocity, target, MoveSpeed / Mathf.Max(rampTime, 0.001f) * Time.fixedDeltaTime);
            var step = m_velocity * Time.fixedDeltaTime;
            // ponytail: free roaming - only the map bounds limit movement, no walk-grid edge block.
            var pos = m_map.Clamp(cur + step, 0f);
            m_body.MovePosition(pos);

            GrabEdibles(pos);
        }

        void Update()
        {
            if (m_map == null) return;
            if (!Mathf.Approximately(Radius, m_targetRadius))
            {
                Radius = Mathf.MoveTowards(Radius, m_targetRadius, Time.deltaTime * (0.6f + m_targetRadius * 0.5f));
                m_visual.SetRadius(Radius, m_map.GroundY);
            }
        }

        /// <summary>
        /// Generated levels: size k eats item levels 1..k only, whatever their footprint. Elsewhere the object must fit
        /// the hole's capacity.
        /// </summary>
        public bool CanSwallow(Edible e) => e.ItemLevel > 0 && LevelGrowth.Active
            ? e.ItemLevel <= SizeLevel && (LevelGrowth.WidthsByHand || e.FitSize <= Radius * 2f * FitSlack)
            : e.SwallowSize <= Capacity;
        /// <summary>
        /// The opening is a plain gap: what cannot fit through it lying flat (a long edge wall on a small hole) is not
        /// taken, it would only lie across it. A little slack: something slightly bigger still tips in at an angle.
        /// </summary>
        public static float FitSlack = 1.05f;

        void GrabEdibles(Vector3 center)
        {
            // Magnet power-up: things that fit get pulled in from further away.
            float reach = Magnetic ? MagnetReach : 1f;
            int n = Physics.OverlapSphereNonAlloc(center, Radius * reach + 2.5f, m_overlap, GameLayers.EdibleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = m_overlap[i].attachedRigidbody;
                if (!rb || !m_map.ByBody.TryGetValue(rb, out var e)) continue;
                if (e.Current == Edible.State.Falling || e.Current == Edible.State.Eaten) continue;
                if (!CanSwallow(e))
                {
                    if (IsPlayer && e.IsBuilding && e.Current == Edible.State.Idle) BuildingShaker.Report(e, this);
                    continue;
                }

                var b = e.WorldBounds();
                if (b.min.y > m_map.GroundY + 1.5f && e.Current == Edible.State.Idle) continue; // floating upper floors wait for support
                float dx = b.center.x - center.x, dz = b.center.z - center.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                // The hole is a gap in the ground: once the middle of the object is over it, it has lost its footing
                // and physics takes over (it drops, or tips in over the edge).
                if (dist < Radius * reach) e.StartFalling(this);
            }
        }

        /// <summary>Called by the HoleManager when an edible owned by this hole has fully dropped.</summary>
        public void Consume(Edible e)
        {
            var p = e.WorldBounds().center;
            AddScore(e.Score, e.Points);
            // With a fixed points table the popup shows the item's points from the data (asked 2026-11-30).
            OnAte?.Invoke(this, Edible.FixedItemPoints != null ? e.Points : e.Score, new Vector3(p.x, m_map.GroundY, p.z));
            OnSwallowed?.Invoke(this, e);
        }

        public void AddPoints(int points) => AddScore(points, points);

        /// <summary>Score counts towards the level goal; xp drives growth.</summary>
        public void AddScore(int score, int xp)
        {
            Score += score;
            Xp += xp;
            int before = SizeLevel;
            while (Xp >= XpForLevel(SizeLevel + 1)) SizeLevel++;
            if (SizeLevel != before)
            {
                m_targetRadius = RadiusForLevel(SizeLevel);
                OnSizeUp?.Invoke(this, SizeLevel);
            }
        }

        public void RegisterKill(Hole victim)
        {
            Kills++;
            // Reference video: +10 for small holes, +20 for big ones.
            int reward = victim.SizeLevel >= BigKillSize ? 20 : 10;
            AddScore(reward, 10 + victim.Xp / 4);
            OnKilled?.Invoke(this, victim);
            OnAte?.Invoke(this, reward, victim.Position);
        }

        public void Die()
        {
            Alive = false;
            MoveInput = Vector2.zero;
            m_velocity = Vector3.zero;
            SpeedBoostUntil = MagnetUntil = 0f;
            m_visual.SetVisible(false);
        }

        public void Respawn(Vector3 position)
        {
            // Lose part of the growth, keep the score.
            Xp = Mathf.Max(0, Xp / 3);
            SizeLevel = 1;
            while (Xp >= XpForLevel(SizeLevel + 1)) SizeLevel++;
            Xp = Mathf.Max(Xp, XpForLevel(SizeLevel));
            Radius = m_targetRadius = RadiusForLevel(SizeLevel);
            transform.position = m_map.Clamp(position, 2f);
            m_body.position = transform.position;
            m_visual.SetRadius(Radius, m_map.GroundY);
            m_visual.SetVisible(true);
            Alive = true;
        }

        /// <summary>Puts back a saved hole (continued match): position, score, growth and kills, without size-up effects.</summary>
        public void Restore(Vector3 position, int score, int xp, int kills)
        {
            Score = score;
            Kills = kills;
            Xp = Mathf.Max(0, xp);
            SizeLevel = 1;
            while (Xp >= XpForLevel(SizeLevel + 1)) SizeLevel++;
            Radius = m_targetRadius = RadiusForLevel(SizeLevel);
            transform.position = m_map.Clamp(position, 0f);
            m_body.position = transform.position;
            m_visual.SetRadius(Radius, m_map.GroundY);
        }

        /// <summary>Instant growth used by the end-of-level tower phase.</summary>
        public void ForceLevel(int level)
        {
            if (level <= SizeLevel) return;
            // Past the top size (its xp is int.MaxValue): stay at the top, Xp would overflow on the next point.
            if (XpForLevel(level) == int.MaxValue) return;
            SizeLevel = level;
            Xp = Mathf.Max(Xp, XpForLevel(level));
            m_targetRadius = RadiusForLevel(level);
            OnSizeUp?.Invoke(this, SizeLevel);
        }
    }
}
