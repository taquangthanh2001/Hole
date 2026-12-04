using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Asked 2026-12-04: from hole size FromSize on, on a map with the finale train, a yellow arrowhead on the ground
    /// beside the player's hole points the way to the train's engine (the same flat arrow as HoleDirectionArrow, further
    /// out and bigger). Hidden once the train is caught or the engine is close.
    /// </summary>
    public class TrainArrow : MonoBehaviour
    {
        public static int FromSize => GameManager.TrainArmSize;
        /// <summary>Arrow middle from the hole's centre, in hole radii (the heading arrow sits at 1.5).</summary>
        const float Distance = 2.1f, Length = .6f, Width = .9f, GroundOffset = .22f, PopSeconds = .25f;
        static readonly Color Yellow = new Color(1f, .82f, .18f);

        Hole m_hole;
        FinaleTrain m_train;
        Transform m_arrow;
        MeshRenderer m_renderer;
        float m_pop;

        /// <summary>Called every frame of a round: the arrow follows this map's train (none: hidden).</summary>
        public static void Track(Hole hole, FinaleTrain train)
        {
            if (!hole) return;
            if (!hole.TryGetComponent<TrainArrow>(out var a))
            {
                if (!train) return;
                a = hole.gameObject.AddComponent<TrainArrow>();
            }
            a.m_hole = hole;
            a.m_train = train;
            if (!a.m_arrow) a.Build();
        }

        void Build()
        {
            var template = GameArt.I ? GameArt.I.HoleSkinMaterial : null;
            if (!template) { enabled = false; return; }
            var go = new GameObject("TrainArrow", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            m_arrow = go.transform;
            go.GetComponent<MeshFilter>().sharedMesh = HoleDirectionArrow.Quad();
            m_renderer = go.GetComponent<MeshRenderer>();
            m_renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_renderer.receiveShadows = false;
            var mat = new Material(template) { mainTexture = HoleDirectionArrow.MakeTexture(Yellow) };
            mat.SetFloat("_ShineStrength", 0f);
            mat.SetFloat("_Pulse", 0f);
            m_renderer.sharedMaterial = mat;
            m_renderer.enabled = false;
        }

        void LateUpdate()
        {
            if (!m_arrow || !m_hole) return;
            Vector3 to = default;
            bool show = m_train && m_train.isActiveAndEnabled && !m_train.Streaming && m_hole.Alive && m_hole.SizeLevel >= FromSize;
            if (show)
            {
                to = m_train.EnginePosition - m_hole.Position;
                to.y = 0f;
                show = to.magnitude > m_hole.Radius * 3f;
            }
            m_pop = Mathf.MoveTowards(m_pop, show ? 1f : 0f, Time.deltaTime / PopSeconds);
            m_renderer.enabled = m_pop > 0f;
            if (m_pop <= 0f || to.sqrMagnitude < 1e-4f) return;
            var dir = to.normalized;
            float r = m_hole.Radius;
            // A gentle beat so it catches the eye.
            float beat = 1f + .08f * Mathf.Sin(Time.time * 6f);
            var c = m_hole.Position + dir * (r * Distance);
            c.y = m_hole.Position.y + GroundOffset;
            m_arrow.SetPositionAndRotation(c, Quaternion.LookRotation(dir, Vector3.up));
            m_arrow.localScale = new Vector3(r * Width, 1f, r * Length) * (m_pop * beat);
        }
    }
}
