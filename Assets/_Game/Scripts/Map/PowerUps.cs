using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    public enum PowerType { Speed, Magnet, Grow, Time }

    /// <summary>
    /// Match extras: floating power-up pick-ups the player drives over, golden bonus objects (x5 score)
    /// with sparkles, and the trail effect while a boost is active. Created per match by the GameManager.
    /// </summary>
    public class PowerUps : MonoBehaviour
    {
        class Pickup { public PowerType Type; public Transform Root, Icon, Ring; public SpriteRenderer RingSprite; public Vector3 Pos; public float Phase; }

        public const float SpeedDuration = 7f, MagnetDuration = 8f, TimeBonus = 10f;
        public static readonly Color[] TypeColors =
        {
            new Color(1f, 0.85f, 0.15f), new Color(0.35f, 0.85f, 1f), new Color(0.4f, 1f, 0.35f), new Color(1f, 0.55f, 0.2f),
        };
        public static readonly string[] TypeNames = { "SPEED!", "MAGNET!", "SIZE UP!", "+10 SEC!" };

        public event Action<PowerType, Vector3> Collected;

        HoleManager m_holes;
        MapRuntime m_map;
        Camera m_cam;
        bool m_allowTime;
        readonly List<Pickup> m_pickups = new List<Pickup>();
        readonly List<(PowerType type, float at)> m_respawns = new List<(PowerType, float)>();
        readonly List<Edible> m_golden = new List<Edible>();
        float m_nextGlint, m_nextTrail;

        public static Sprite IconFor(PowerType t)
        {
            var art = GameArt.I;
            return t switch { PowerType.Speed => art.PowerSpeed, PowerType.Magnet => art.PowerMagnet, PowerType.Grow => art.PowerGrow, _ => art.PowerTime };
        }

        /// <param name="golden">Continued match: the saved golden items (indices in Edibles) instead of a new random pick.</param>
        public void Begin(HoleManager holes, Camera cam, bool allowTimeBonus, IList<int> golden = null)
        {
            m_holes = holes;
            m_map = holes.Map;
            m_cam = cam;
            m_allowTime = allowTimeBonus;
            Clear();

            // Golden objects: ~5% of the small props, never building pieces.
            if (golden != null)
            {
                foreach (int i in golden)
                    if (i >= 0 && i < m_map.Edibles.Count && m_map.Edibles[i])
                    {
                        m_map.Edibles[i].MakeGolden();
                        m_golden.Add(m_map.Edibles[i]);
                    }
            }
            else
                foreach (var e in m_map.Edibles)
                    if (e.Current == Edible.State.Idle && !e.IsBuilding && e.CanBeGolden && e.Metric < Edible.SmallScoreMetric && UnityEngine.Random.value < 0.05f)
                    {
                        e.MakeGolden();
                        m_golden.Add(e);
                    }

            var size = m_map.PlayBounds.size;
            int count = Mathf.Clamp(Mathf.RoundToInt(size.x * size.z / 1800f), 3, 8);
            for (int i = 0; i < count; i++) Spawn(RandomType());
        }

        public void Clear()
        {
            foreach (var p in m_pickups) if (p.Root) Destroy(p.Root.gameObject);
            m_pickups.Clear();
            m_respawns.Clear();
            m_golden.Clear();
        }

        void OnDestroy() => Clear();

        PowerType RandomType()
        {
            int n = m_allowTime ? 4 : 3;
            return (PowerType)UnityEngine.Random.Range(0, n);
        }

        void Spawn(PowerType type)
        {
            Vector3 pos = default;
            bool found = false;
            for (int i = 0; i < 30 && !found; i++)
            {
                pos = m_map.RandomPointInBounds();
                if (!m_map.IsOnGround(pos)) continue;
                found = true;
                foreach (var h in m_holes.Holes)
                    if (h.Alive && (h.Position - pos).sqrMagnitude < 100f) { found = false; break; }
            }
            if (!found) return;
            pos.y = m_map.GroundY;

            var root = new GameObject("PowerUp_" + type).transform;
            root.SetParent(transform, false);
            root.position = pos;
            var icon = new GameObject("Icon", typeof(SpriteRenderer)).transform;
            icon.SetParent(root, false);
            var sr = icon.GetComponent<SpriteRenderer>();
            sr.sprite = IconFor(type);
            sr.sortingOrder = 5;
            FitSprite(icon, sr, 2.2f);
            var ring = new GameObject("Ring", typeof(SpriteRenderer)).transform;
            ring.SetParent(root, false);
            ring.localPosition = Vector3.up * 0.08f;
            ring.localRotation = Quaternion.Euler(90, 0, 0);
            var rs = ring.GetComponent<SpriteRenderer>();
            rs.sprite = GameArt.I.RingGlow;
            rs.color = TypeColors[(int)type];
            FitSprite(ring, rs, 3.4f);
            m_pickups.Add(new Pickup { Type = type, Root = root, Icon = icon, Ring = ring, RingSprite = rs, Pos = pos, Phase = UnityEngine.Random.value * 6f });
        }

        static void FitSprite(Transform t, SpriteRenderer sr, float worldSize)
        {
            if (!sr.sprite) return;
            var s = sr.sprite.bounds.size;
            t.localScale = Vector3.one * (worldSize / Mathf.Max(0.01f, Mathf.Max(s.x, s.y)));
        }

        void Update()
        {
            if (m_holes == null || m_map == null) return;
            var player = m_holes.Player;
            float t = Time.time;

            for (int i = m_pickups.Count - 1; i >= 0; i--)
            {
                var p = m_pickups[i];
                float bob = Mathf.Sin(t * 2.6f + p.Phase);
                p.Icon.position = p.Pos + Vector3.up * (2.2f + bob * 0.35f);
                if (m_cam) p.Icon.rotation = m_cam.transform.rotation;
                float wave = Mathf.Sin(t * 4f + p.Phase);
                var rc = TypeColors[(int)p.Type];
                rc.a = 0.55f + wave * 0.25f;
                p.RingSprite.color = rc;
                p.Root.localScale = Vector3.one * (1f + wave * 0.08f);

                if (player && player.Alive)
                {
                    var d = player.Position - p.Pos;
                    d.y = 0;
                    if (d.magnitude < player.Radius + 1.2f)
                    {
                        Fx.I.Burst(p.Pos + Vector3.up * 2f, TypeColors[(int)p.Type], 26, 8f, 0.8f);
                        Destroy(p.Root.gameObject);
                        m_pickups.RemoveAt(i);
                        m_respawns.Add((RandomType(), t + UnityEngine.Random.Range(12f, 18f)));
                        Collected?.Invoke(p.Type, p.Pos);
                    }
                }
            }

            for (int i = m_respawns.Count - 1; i >= 0; i--)
                if (t >= m_respawns[i].at)
                {
                    Spawn(m_respawns[i].type);
                    m_respawns.RemoveAt(i);
                }

            // Sparkles on golden objects near the player so they catch the eye.
            if (t >= m_nextGlint && player)
            {
                m_nextGlint = t + 0.12f;
                for (int tries = 0; tries < 4 && m_golden.Count > 0; tries++)
                {
                    int k = UnityEngine.Random.Range(0, m_golden.Count);
                    var e = m_golden[k];
                    if (!e || e.Current == Edible.State.Eaten) { m_golden.RemoveAt(k); continue; }
                    var b = e.WorldBounds();
                    if ((b.center - player.Position).sqrMagnitude > 45f * 45f) continue;
                    Fx.I.Burst(new Vector3(b.center.x, b.max.y + 0.2f, b.center.z), Edible.GoldColor, 2, 1.5f, 0.55f, 0.6f);
                    break;
                }
            }

            // Boost trail behind the player.
            if (player && player.Alive && (player.SpeedBoosted || player.Magnetic) && t >= m_nextTrail)
            {
                m_nextTrail = t + 0.05f;
                var c = player.SpeedBoosted ? TypeColors[(int)PowerType.Speed] : TypeColors[(int)PowerType.Magnet];
                var dir = UnityEngine.Random.insideUnitCircle.normalized;
                var at = player.Position + new Vector3(dir.x, 0.2f, dir.y) * player.Radius * (player.Magnetic ? Hole.MagnetReach : 1.05f);
                Fx.I.Burst(at, c, 2, 2.5f, 0.5f, 0.45f);
            }
        }
    }
}
