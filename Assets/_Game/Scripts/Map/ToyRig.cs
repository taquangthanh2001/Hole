using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Procedural animation for the auto-rigged Neon Toytown figures (7 bones, see NeonAutoRig):
    /// walk / panic run driven by how fast the body moves, idle breathing with a look-around and the odd wave,
    /// and flailing once the figure is falling into a hole. No animation clips or Animator needed.
    /// </summary>
    public class ToyRig : MonoBehaviour
    {
        public Transform Hips, Spine, Head, ArmL, ArmR, LegL, LegR;
        [Tooltip("Rest rotation that lowers each arm from the modelled pose (T-pose arms hang down).")]
        public Quaternion ArmLRest = Quaternion.identity, ArmRRest = Quaternion.identity;
        [Tooltip("Model height in local units (bob and hop scale with it).")]
        public float Height = 1.2f;

        [Header("Feel")]
        public float StepsPerMetre = 1.3f;
        public float LegSwing = 38f, ArmSwing = 45f;
        public float RunSpeed = 2.6f;

        Transform m_body;
        Edible m_edible;
        Vector3 m_hipsBase, m_lastPos;
        float m_phase, m_speed, m_seed, m_nextWave, m_waveStart = -10f, m_fall;

        void Start()
        {
            m_edible = GetComponentInParent<Edible>();
            m_body = m_edible ? m_edible.transform : transform;
            m_hipsBase = Hips ? Hips.localPosition : Vector3.zero;
            m_lastPos = m_body.position;
            m_seed = Random.value * 100f;
            m_phase = Random.value * Mathf.PI * 2f;
            m_nextWave = Time.time + Random.Range(2f, 8f);
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var p = m_body.position;
            var d = p - m_lastPos;
            m_lastPos = p;
            bool falling = m_edible && m_edible.Current != Edible.State.Idle;
            m_fall = Mathf.MoveTowards(m_fall, falling ? 1f : 0f, dt * 4f);
            d.y = 0f;
            m_speed = Mathf.Lerp(m_speed, falling ? 0f : d.magnitude / dt, 1f - Mathf.Exp(-8f * dt));

            float walk = Mathf.Clamp01(m_speed / 0.6f);
            float run = Mathf.Clamp01((m_speed - 1.6f) / (RunSpeed - 1.6f));
            m_phase += d.magnitude * StepsPerMetre * Mathf.PI * (falling ? 0f : 1f);
            float s = Mathf.Sin(m_phase);
            float t = Time.time + m_seed;

            // Legs and arms swing in opposition; running is bigger and the arms go up in a panic.
            float leg = s * LegSwing * walk * (1f + run * 0.4f);
            float arm = s * ArmSwing * walk * (1f - run);
            float panic = run * 150f;                           // arms thrown up over the head
            float panicWobble = Mathf.Sin(t * 22f) * 18f * run;

            // Idle: breathe, look around, sometimes wave.
            float idle = 1f - walk;
            float breathe = Mathf.Sin(t * 2.4f) * 0.012f * Height * idle;
            float look = Mathf.Sin(t * 0.7f) * 25f * idle;
            if (idle > 0.9f && Time.time > m_nextWave) { m_waveStart = Time.time; m_nextWave = Time.time + Random.Range(5f, 11f); }
            float waveT = Time.time - m_waveStart;
            float wave = waveT < 1.6f ? Mathf.Sin(Mathf.Clamp01(waveT / 1.6f) * Mathf.PI) : 0f;

            // Falling: arms and legs flail.
            float flail = Mathf.Sin(t * 26f) * 35f * m_fall;

            if (Hips)
            {
                float bob = Mathf.Abs(s) * 0.05f * Height * walk + breathe;
                Hips.localPosition = m_hipsBase + Vector3.up * bob;
                Hips.localRotation = Quaternion.Euler(run * 12f, 0f, s * 5f * walk);
            }
            if (Spine) Spine.localRotation = Quaternion.Euler(0f, -s * 10f * walk, 0f);
            if (Head) Head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f * idle - run * 8f, look + panicWobble * 0.5f, 0f);
            if (LegL) LegL.localRotation = Quaternion.Euler(leg + flail, 0f, 0f);
            if (LegR) LegR.localRotation = Quaternion.Euler(-leg - flail, 0f, 0f);
            if (ArmL) ArmL.localRotation = Quaternion.Euler(-arm - panic * 0.2f, 0f, -(panic + panicWobble + flail * 2f + 90f * m_fall)) * ArmLRest;
            if (ArmR)
            {
                float waveUp = wave * 140f, waveSwing = wave * Mathf.Sin(t * 14f) * 25f;
                ArmR.localRotation = Quaternion.Euler(arm - panic * 0.2f, 0f, panic + panicWobble + waveUp + waveSwing + flail * 2f + 90f * m_fall) * ArmRRest;
            }
        }
    }
}
