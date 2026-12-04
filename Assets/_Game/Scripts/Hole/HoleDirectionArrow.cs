using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// An arrowhead with a hollow back that follows the rim, lying on the ground just outside the player hole's rim, pointing where it is heading. It sits
    /// in the world, so it follows the camera's perspective and grows with the hole. Pops in when moving, out when stopped.
    /// </summary>
    public class HoleDirectionArrow : MonoBehaviour
    {
        /// <summary>Distance of the arrow's middle from the hole's centre, in hole radii: clear of the widest rim skin.</summary>
        const float Distance = 1.5f;
        const float Length = 0.4f, Width = 0.7f;
        const float GroundOffset = 0.2f;
        const float PopSeconds = 0.1f;
        const float MinSpeedSqr = 0.25f;

        static Mesh s_mesh;

        Hole m_hole;
        Transform m_arrow;
        MeshRenderer m_renderer;
        Vector3 m_heading = Vector3.forward;
        float m_pop;

        public static void Attach(Hole hole)
        {
            if (!hole.TryGetComponent<HoleDirectionArrow>(out var arrow)) arrow = hole.gameObject.AddComponent<HoleDirectionArrow>();
            arrow.Build(hole);
        }

        void Build(Hole hole)
        {
            m_hole = hole;
            if (m_arrow) return;
            var template = GameArt.I.HoleSkinMaterial;
            if (!template) { enabled = false; return; }
            var go = new GameObject("DirectionArrow", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.layer = hole.gameObject.layer;
            m_arrow = go.transform;
            go.GetComponent<MeshFilter>().sharedMesh = Quad();
            m_renderer = go.GetComponent<MeshRenderer>();
            m_renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_renderer.receiveShadows = false;
            var mat = new Material(template) { mainTexture = MakeTexture(hole.Color) };
            mat.SetFloat("_ShineStrength", 0f);
            mat.SetFloat("_Pulse", 0f);
            m_renderer.sharedMaterial = mat;
            m_renderer.enabled = false;
        }

        void LateUpdate()
        {
            if (!m_arrow) return;
            var velocity = m_hole.Velocity;
            velocity.y = 0f;
            bool moving = GameplayVFXProfile.I.Feedback.DirectionArrow && m_hole.Alive && velocity.sqrMagnitude > MinSpeedSqr;
            if (moving) m_heading = velocity.normalized;
            m_pop = Mathf.MoveTowards(m_pop, moving ? 1f : 0f, Time.deltaTime / PopSeconds);
            m_renderer.enabled = m_pop > 0f;
            if (m_pop <= 0f) return;
            float r = m_hole.Radius;
            var center = m_hole.Position + m_heading * (r * Distance);
            center.y = m_hole.Position.y + GroundOffset;
            m_arrow.SetPositionAndRotation(center, Quaternion.LookRotation(m_heading, Vector3.up));
            m_arrow.localScale = new Vector3(r * Width, 1f, r * Length) * m_pop;
        }

        /// <summary>Flat quad on the ground, one unit across, texture top towards +Z.</summary>
        internal static Mesh Quad()
        {
            if (s_mesh) return s_mesh;
            s_mesh = new Mesh { name = "DirectionArrowQuad" };
            s_mesh.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
            s_mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            s_mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            s_mesh.RecalculateBounds();
            return s_mesh;
        }

        /// <summary>Arrowhead in the hole's colour: sharp tip, curved hollow back, darker edge around a lighter face.</summary>
        internal static Texture2D MakeTexture(Color color)
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "DirectionArrow" };
            var outline = Outline();
            const float round = 0.025f;
            var edge = Color.Lerp(color, Color.black, 0.35f);
            var light = Color.Lerp(color, Color.white, 0.25f);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    float d = PolygonDistance(p, outline) - round;
                    float alpha = Mathf.Clamp01(0.5f - d * size);
                    var fill = Color.Lerp(color, light, p.y);
                    var col = Color.Lerp(edge, fill, Mathf.Clamp01((-d - 0.05f) * size * 0.5f));
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Tip at the top, wing points at the bottom corners, the back curving up between them like the rim.</summary>
        static Vector2[] Outline()
        {
            const int backPoints = 9;
            const float wing = 0.08f, tipY = 0.92f, wingY = 0.1f, hollow = 0.3f;
            var points = new Vector2[backPoints + 1];
            points[0] = new Vector2(0.5f, tipY);
            for (int i = 0; i < backPoints; i++)
            {
                float k = i / (backPoints - 1f);
                float x = Mathf.Lerp(1f - wing, wing, k);
                points[i + 1] = new Vector2(x, wingY + hollow * Mathf.Sin(k * Mathf.PI));
            }
            return points;
        }

        /// <summary>Signed distance to a closed outline: negative inside.</summary>
        static float PolygonDistance(Vector2 p, Vector2[] points)
        {
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i, i++)
            {
                Vector2 v0 = points[i], v1 = points[j];
                var e = v1 - v0;
                var w = p - v0;
                var closest = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude);
                best = Mathf.Min(best, closest.sqrMagnitude);
                if ((v0.y > p.y) != (v1.y > p.y) && p.x < (v1.x - v0.x) * (p.y - v0.y) / (v1.y - v0.y) + v0.x) inside = !inside;
            }
            return Mathf.Sqrt(best) * (inside ? -1f : 1f);
        }
    }
}
