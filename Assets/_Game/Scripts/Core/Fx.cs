using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// One shared particle system for gameplay bursts (swallow sparkles, kill/pick-up bursts, golden glints).
    /// Built at runtime from GameArt.ParticleMaterial; every call just emits particles with its own colour/velocity.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        static Fx s_instance;
        ParticleSystem m_ps;

        public static Fx I
        {
            get
            {
                if (s_instance) return s_instance;
                var go = new GameObject("Fx");
                DontDestroyOnLoad(go);
                s_instance = go.AddComponent<Fx>();
                s_instance.Build();
                return s_instance;
            }
        }

        void Build()
        {
            m_ps = gameObject.AddComponent<ParticleSystem>();
            m_ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = m_ps.main;
            main.playOnAwake = false;
            main.loop = true; // keeps the system playing so emitted particles always simulate (emission itself is off)
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            main.startLifetime = 0.7f;
            main.gravityModifier = 1.6f;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = m_ps.emission;
            emission.enabled = false;
            var shape = m_ps.shape;
            shape.enabled = false;

            var size = m_ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1, 0f)));
            var col = m_ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var rot = m_ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);

            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = GameArt.I.ParticleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = -10;
            m_ps.Play();
        }

        /// <summary>Upward fountain of sparkles from a point (swallow / pick-up).</summary>
        public void Burst(Vector3 pos, Color color, int count, float speed = 6f, float size = 0.6f, float life = 0.7f)
        {
            if (!m_ps || !m_ps.GetComponent<ParticleSystemRenderer>().sharedMaterial) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var dir = Random.insideUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 1.6f + 0.5f;
                p.position = pos + new Vector3(dir.x, 0, dir.z) * size * 0.8f;
                p.velocity = dir.normalized * speed * Random.Range(0.55f, 1.1f);
                p.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.45f));
                p.startSize = size * Random.Range(0.6f, 1.3f);
                p.startLifetime = life * Random.Range(0.7f, 1.2f);
                p.rotation = Random.Range(0f, 360f);
                m_ps.Emit(p, 1);
            }
        }

        /// <summary>Flat expanding ring of particles on the ground (kill, size-up).</summary>
        public void Ring(Vector3 pos, Color color, float radius, int count = 28, float speed = 9f)
        {
            if (!m_ps) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                var d = new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a));
                p.position = pos + d * radius + Vector3.up * 0.4f;
                p.velocity = d * speed + Vector3.up * 3f;
                p.startColor = Color.Lerp(color, Color.white, 0.3f);
                p.startSize = 0.9f;
                p.startLifetime = 0.55f;
                m_ps.Emit(p, 1);
            }
        }

        public void Clear()
        {
            if (m_ps) m_ps.Clear();
        }
    }
}
