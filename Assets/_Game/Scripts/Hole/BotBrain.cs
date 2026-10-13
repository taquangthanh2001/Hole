using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Simple hole AI: flee bigger holes, chase smaller ones, otherwise graze on the best nearby edible.
    /// </summary>
    public class BotBrain : MonoBehaviour
    {
        public float Skill = 0.6f; // 0..1: reaction speed, aggressiveness, how smart target picks are

        Hole m_hole;
        HoleManager m_manager;
        Vector3 m_target;
        float m_nextThink;
        Vector2 m_smoothedInput;
        float m_wanderUntil;

        public void Init(Hole hole, HoleManager manager, float skill)
        {
            m_hole = hole;
            m_manager = manager;
            Skill = skill;
            m_hole.SpeedMultiplier = Mathf.Lerp(0.78f, 0.97f, skill);
            m_target = hole.Position;
        }

        void Update()
        {
            // Rubber band: bots far ahead of the player slow down.
            var player = m_manager.Player;
            if (player && m_hole && !m_hole.IsPlayer)
            {
                float baseSpeed = Mathf.Lerp(0.78f, 0.97f, Skill);
                int lead = m_hole.SizeLevel - player.SizeLevel;
                m_hole.SpeedMultiplier = lead > 5 ? baseSpeed * 0.75f : baseSpeed;
            }
            if (!m_hole || !m_manager.Running || !m_hole.Alive)
            {
                if (m_hole) m_hole.MoveInput = Vector2.zero;
                return;
            }
            if (Time.time >= m_nextThink)
            {
                m_nextThink = Time.time + Mathf.Lerp(0.7f, 0.25f, Skill) + Random.Range(0f, 0.15f);
                Think();
            }

            var d = m_target - m_hole.Position;
            d.y = 0;
            var desired = d.magnitude > 0.4f ? new Vector2(d.x, d.z).normalized : Vector2.zero;
            m_smoothedInput = Vector2.Lerp(m_smoothedInput, desired, Time.deltaTime * 5f);
            m_hole.MoveInput = m_smoothedInput;
        }

        void Think()
        {
            var me = m_hole;
            var map = m_manager.Map;

            // 1) Danger: a bigger hole close by -> run away.
            Vector3 flee = Vector3.zero;
            foreach (var h in m_manager.Holes)
            {
                if (h == me || !h.Alive || h.SizeLevel <= me.SizeLevel || h.Radius < me.Radius * 1.08f) continue;
                var away = me.Position - h.Position;
                away.y = 0;
                float danger = h.Radius + 6f + Skill * 4f;
                if (away.magnitude < danger) flee += away.normalized * (danger - away.magnitude);
            }
            if (flee.sqrMagnitude > 0.01f && Random.value < 0.4f + Skill * 0.6f)
            {
                m_target = map.Clamp(me.Position + flee.normalized * 12f, me.Radius);
                return;
            }

            // 2) Prey: a smaller hole nearby.
            Hole prey = null;
            float preyDist = 8f + Skill * 10f;
            foreach (var h in m_manager.Holes)
            {
                if (h == me || !h.Alive || h.SizeLevel >= me.SizeLevel || me.Radius < h.Radius * 1.08f) continue;
                float dd = Vector3.Distance(h.Position, me.Position);
                if (dd < preyDist) { preyDist = dd; prey = h; }
            }
            // Go easier on a small player so bots don't farm them.
            float chase = 0.3f + Skill * 0.5f;
            if (prey && prey.IsPlayer && prey.SizeLevel < 5) chase *= 0.4f;
            if (prey && Random.value < chase)
            {
                m_target = prey.Position;
                return;
            }

            // 3) Food: best value / distance among a random sample of edibles.
            if (Time.time < m_wanderUntil) return;
            Edible best = null;
            float bestScore = 0f;
            var list = map.Edibles;
            int samples = Mathf.Min(list.Count, 60 + (int)(Skill * 80));
            float range = 18f + me.Radius * 4f;
            for (int i = 0; i < samples; i++)
            {
                var e = list[Random.Range(0, list.Count)];
                if (e.Current == Edible.State.Eaten || e.Current == Edible.State.Falling || e.SwallowSize > me.Capacity) continue;
                var p = e.WorldBounds().center;
                float dist = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(me.Position.x, 0, me.Position.z));
                if (dist > range) continue;
                float s = (e.Points + 1f) / (dist + 3f);
                if (s > bestScore) { bestScore = s; best = e; }
            }
            if (best)
            {
                var p = best.WorldBounds().center;
                m_target = map.Clamp(new Vector3(p.x, 0, p.z), me.Radius * 0.5f);
            }
            else
            {
                m_target = map.RandomPointInBounds();
                m_wanderUntil = Time.time + 2.5f;
            }
        }
    }
}
