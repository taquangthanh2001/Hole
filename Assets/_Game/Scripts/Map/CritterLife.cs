using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Life for the people and animals of the generated maps. Their models come from Hyper3D: one mesh, no bones, so
    /// they move like wind-up toys: they wander round the spot they were placed on with a hopping, rocking gait, stand
    /// and breathe in between, look around, and run away from a hole big enough to eat them. Snowmen only wobble.
    /// Only the model child is posed (hop, rock, squash); the body with its collider moves along the ground.
    /// Far from the player's hole they stand still, to spare the phone.
    /// </summary>
    public class CritterLife : MonoBehaviour
    {
        /// <summary>Off: the wind-up toy moves looked bad; real animations will replace them.</summary>
        public static bool Enabled = false;
        /// <summary>Nothing moves further than this from the player's hole (metres past its radius).</summary>
        public static float ActiveRange = 70f;
        /// <summary>How far outside a hole's rim they notice it and run.</summary>
        public static float FleeRange = 5f;

        enum Mode { Idle, Walk, Flee }

        /// <summary>Name prefix -> walks?, walking speed (m/s), hop (share of the height), rock (degrees), wander radius (m).</summary>
        static readonly (string prefix, bool walks, float speed, float hop, float rock, float wander)[] Kinds =
        {
            ("beachgoer_", true, 1.1f, 0.06f, 7f, 5f), ("human_", true, 1.1f, 0.06f, 7f, 5f), ("children_", true, 1.3f, 0.08f, 9f, 5f),
            ("santa_claus_", true, 1.0f, 0.06f, 8f, 5f), ("witch_", true, 1.0f, 0.06f, 7f, 5f),
            ("flamingo_", true, 0.8f, 0.04f, 5f, 4f), ("tortoise_", true, 0.35f, 0.02f, 4f, 3f), ("zebra_", true, 1.5f, 0.04f, 4f, 7f),
            ("elephant_", true, 0.8f, 0.03f, 3f, 6f), ("snowman_", false, 0f, 0f, 5f, 0f),
        };

        Edible m_edible;
        MapRuntime m_map;
        Transform m_model;
        Vector3 m_basePos, m_baseScale;
        Quaternion m_baseRot;
        Vector3 m_home, m_target, m_dir;
        float m_speed, m_hop, m_rock, m_wander, m_height;
        bool m_walks, m_posed, m_active = true;
        Mode m_mode;
        float m_until, m_phase, m_nextCheck, m_breath, m_turnTo;

        /// <summary>Adds life to every person and animal of a generated map; returns how many.</summary>
        public static int SetupAll(MapRuntime map)
        {
            if (!Enabled) return 0;
            int n = 0;
            foreach (var e in map.Edibles)
            {
                if (!e || !e.gameObject.activeInHierarchy || !e.GetComponent<ItemLevelTag>()) continue;
                if (e.GetComponent<PathMover>() || e.GetComponent<RouteRider>() || e.GetComponent<PanicFlee>()) continue;
                int k = KindOf(e.name);
                if (k < 0 || e.transform.childCount == 0) continue;
                e.gameObject.AddComponent<CritterLife>().Init(e, map, k);
                n++;
            }
            return n;
        }

        static int KindOf(string name)
        {
            for (int i = 0; i < Kinds.Length; i++)
                if (name.StartsWith(Kinds[i].prefix, System.StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        void Init(Edible e, MapRuntime map, int kind)
        {
            m_edible = e;
            m_map = map;
            m_model = transform.GetChild(0);
            m_basePos = m_model.localPosition;
            m_baseRot = m_model.localRotation;
            m_baseScale = m_model.localScale;
            var k = Kinds[kind];
            m_height = Mathf.Max(0.3f, e.WorldBounds().size.y);
            float size = Mathf.Clamp(e.WorldBounds().size.y / 2f, 0.6f, 2.5f); // big animals stride further
            m_walks = k.walks;
            m_speed = k.speed * Mathf.Lerp(0.85f, 1.15f, Random.value) * Mathf.Sqrt(size);
            m_hop = k.hop * m_height;
            m_rock = k.rock;
            m_wander = k.wander * size;
            m_home = e.Body.position;
            m_breath = Random.value * 10f;
            m_phase = Random.value * 10f;
            m_turnTo = transform.eulerAngles.y;
            e.Body.interpolation = RigidbodyInterpolation.Interpolate;
            StartIdle();
            m_until = Time.time + Random.value * 4f; // not all in step
            m_nextCheck = Time.time + Random.value * 0.5f;
        }

        void StartIdle()
        {
            m_mode = Mode.Idle;
            m_until = Time.time + Random.Range(1.5f, 4.5f);
            if (Random.value < 0.5f) m_turnTo = transform.eulerAngles.y + Random.Range(-70f, 70f);
        }

        void FixedUpdate()
        {
            if (!m_edible || m_edible.Current != Edible.State.Idle)
            {
                // Swallowed, knocked loose: physics takes over, the model back in its place.
                ResetPose();
                enabled = false;
                return;
            }

            if (Time.time >= m_nextCheck)
            {
                m_nextCheck = Time.time + 0.25f + Random.value * 0.1f;
                var player = HoleManager.Active ? HoleManager.Active.Player : null;
                m_active = !player || (player.Position - m_edible.Body.position).sqrMagnitude < Sq(player.Radius + ActiveRange);
                if (m_active && m_walks)
                {
                    var threat = Threat();
                    if (threat)
                    {
                        var away = m_edible.Body.position - threat.Position;
                        away.y = 0f;
                        if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                        away.y = 0f;
                        m_dir = away.normalized;
                        m_mode = Mode.Flee;
                        m_until = Time.time + 1.2f;
                    }
                }
            }
            if (!m_active) { ResetPose(); return; }

            float dt = Time.fixedDeltaTime;
            switch (m_mode)
            {
                case Mode.Idle:
                    Turn(m_turnTo, 120f);
                    if (Time.time > m_until && m_walks) PickTarget();
                    else if (Time.time > m_until) StartIdle();
                    break;
                case Mode.Walk:
                {
                    var to = m_target - m_edible.Body.position;
                    to.y = 0f;
                    if (to.magnitude < 0.3f || Time.time > m_until) { StartIdle(); break; }
                    m_dir = to.normalized;
                    if (!Step(m_speed * dt)) StartIdle();
                    break;
                }
                case Mode.Flee:
                    if (Time.time > m_until) { m_home = m_edible.Body.position; StartIdle(); break; }
                    if (!Step(m_speed * 2.6f * dt)) Dodge();
                    break;
            }
            Pose(dt);
        }

        /// <summary>A spot round home, on the ground, clear of holes and of things in the way.</summary>
        void PickTarget()
        {
            var pos = m_edible.Body.position;
            for (int i = 0; i < 6; i++)
            {
                var off = Random.insideUnitCircle * m_wander;
                var t = m_home + new Vector3(off.x, 0f, off.y);
                var d = t - pos;
                d.y = 0f;
                if (d.magnitude < 0.8f || !m_map.IsOnGround(t) || NearHole(t) || Blocked(pos, d.normalized, Mathf.Min(d.magnitude, 2f))) continue;
                m_target = t;
                m_mode = Mode.Walk;
                m_until = Time.time + d.magnitude / Mathf.Max(0.1f, m_speed) + 1.5f;
                return;
            }
            StartIdle();
        }

        bool Step(float distance)
        {
            var pos = m_edible.Body.position;
            var next = pos + m_dir * distance;
            if (!m_map.IsOnGround(next) || (m_mode == Mode.Walk && NearHole(next))) return false;
            if (Time.frameCount % 8 == (GetInstanceID() & 7) && Blocked(pos, m_dir, 0.8f)) return false;
            m_edible.Body.MovePosition(next);
            Turn(Quaternion.LookRotation(m_dir).eulerAngles.y, m_mode == Mode.Flee ? 720f : 300f);
            m_edible.InvalidateBounds();
            return true;
        }

        static readonly float[] s_dodges = { 45f, -45f, 90f, -90f, 135f, -135f };

        void Dodge()
        {
            var pos = m_edible.Body.position;
            foreach (var a in s_dodges)
            {
                var alt = Quaternion.Euler(0f, a, 0f) * m_dir;
                if (!m_map.IsOnGround(pos + alt * 0.6f) || Blocked(pos, alt, 0.8f)) continue;
                m_dir = alt;
                return;
            }
        }

        void Turn(float yaw, float degreesPerSecond)
        {
            var want = Quaternion.Euler(0f, yaw, 0f);
            m_edible.Body.MoveRotation(Quaternion.RotateTowards(m_edible.Body.rotation, want, degreesPerSecond * Time.fixedDeltaTime));
        }

        /// <summary>Hop and rock while moving, breathe and sway standing.</summary>
        void Pose(float dt)
        {
            m_breath += dt;
            float hop = 0f, roll, pitch = 0f, squash;
            if (m_mode == Mode.Idle)
            {
                roll = Mathf.Sin(m_breath * 1.3f) * m_rock * 0.35f;
                squash = Mathf.Sin(m_breath * 2.2f) * 0.025f;
            }
            else
            {
                float speed = m_mode == Mode.Flee ? m_speed * 2.6f : m_speed;
                // Steps per second grow with speed, short legs step faster.
                m_phase += dt * Mathf.Lerp(5f, 11f, Mathf.Clamp01(speed / 3f)) * (m_mode == Mode.Flee ? 1.4f : 1f);
                float s = Mathf.Sin(m_phase);
                hop = Mathf.Abs(s) * m_hop * (m_mode == Mode.Flee ? 1.6f : 1f);
                roll = s * m_rock;
                pitch = m_mode == Mode.Flee ? 10f : 4f;
                squash = -Mathf.Abs(Mathf.Cos(m_phase)) * 0.04f;
            }
            m_model.localPosition = m_basePos + Vector3.up * (hop / Mathf.Max(0.0001f, transform.lossyScale.y));
            m_model.localRotation = Quaternion.Euler(pitch, 0f, roll) * m_baseRot;
            m_model.localScale = new Vector3(m_baseScale.x * (1f - squash * 0.5f), m_baseScale.y * (1f + squash), m_baseScale.z * (1f - squash * 0.5f));
            m_posed = true;
        }

        void ResetPose()
        {
            if (!m_posed || !m_model) return;
            m_model.localPosition = m_basePos;
            m_model.localRotation = m_baseRot;
            m_model.localScale = m_baseScale;
            m_posed = false;
        }

        static readonly RaycastHit[] s_hits = new RaycastHit[8];

        bool Blocked(Vector3 pos, Vector3 dir, float distance)
        {
            var origin = pos + Vector3.up * Mathf.Min(0.9f, m_height * 0.5f);
            int n = Physics.SphereCastNonAlloc(origin, 0.3f, dir, s_hits, distance, 1 << GameLayers.OnGround, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = s_hits[i];
                if (h.collider.attachedRigidbody == m_edible.Body) continue;
                if (h.distance <= 0f && h.point == Vector3.zero) continue;
                return true;
            }
            return false;
        }

        static bool NearHole(Vector3 p)
        {
            var holes = HoleManager.Active ? HoleManager.Active.Holes : null;
            if (holes == null) return false;
            foreach (var h in holes)
            {
                if (!h || !h.Alive) continue;
                var d = h.Position - p;
                d.y = 0f;
                if (d.sqrMagnitude < Sq(h.Radius + 1.5f)) return true;
            }
            return false;
        }

        Hole Threat()
        {
            var holes = HoleManager.Active ? HoleManager.Active.Holes : null;
            if (holes == null) return null;
            Hole best = null;
            float bestD = float.MaxValue;
            var me = m_edible.Body.position;
            foreach (var h in holes)
            {
                if (!h || !h.Alive || !h.CanSwallow(m_edible)) continue;
                var d = h.Position - me;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < h.Radius + FleeRange && dist < bestD) { bestD = dist; best = h; }
            }
            return best;
        }

        static float Sq(float x) => x * x;
    }
}
