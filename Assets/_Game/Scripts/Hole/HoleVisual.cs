using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Procedural hole visuals at unit radius (the root is scaled by radius):
    /// stencil mask disc, dark interior tube, glowing rim. Also owns the ring of wall colliders.
    /// </summary>
    public class HoleVisual : MonoBehaviour
    {
        const int Segments = 64;
        const int WallCount = 24;
        const float Depth = 6f;       // interior tube depth at unit radius
        const float RimWidth = 0.22f; // thick glossy band + restrained outer glow

        static Mesh s_disc, s_tube, s_ring, s_skinQuad;
        /// <summary>Half size of the skin quad at unit radius: the ring textures put the opening at 72% of their width (a hair inside the hole edge).</summary>
        const float SkinHalfSize = 1.35f;
        Material m_skinMat;
        GameObject m_glowRim, m_skinRim;

        Transform m_scaled;
        Material m_interiorMat, m_rimMat;
        Transform m_wallRoot;
        BoxCollider[] m_walls;
        /// <summary>The rim and shaft colliders (apron round the opening, walls below ground).</summary>
        public BoxCollider[] Walls => m_walls;
        /// <summary>Goes up each time the walls are resized or switched back on: either drops the collisions they were told to ignore.</summary>
        public int WallsVersion { get; private set; }
        float m_builtRadius = -1;
        Transform m_rim;
        Color m_color;
        float m_flash; // 1 -> 0 while the growth flash plays
        const float FlashDuration = 0.6f;

        public void Build(Color color, Shader maskShader, Shader interiorShader, Shader rimShader)
        {
            EnsureMeshes();
            m_scaled = new GameObject("Visual").transform;
            m_scaled.SetParent(transform, false);

            var mask = CreatePart("Mask", s_disc, new Material(maskShader));
            mask.transform.localPosition = new Vector3(0, 0.14f, 0);

            m_interiorMat = new Material(interiorShader);
            m_interiorMat.SetColor("_TopColor", Color.Lerp(color, new Color(0.005f, 0.015f, 0.025f), 0.88f));
            m_interiorMat.SetColor("_BottomColor", new Color(0.002f, 0.004f, 0.008f));
            m_interiorMat.SetColor("_SwirlColor", color);
            CreatePart("Interior", s_tube, m_interiorMat);

            m_rimMat = new Material(rimShader);
            m_rimMat.SetColor("_Color", color);
            m_rimMat.SetFloat("_SolidWidth", 0.68f);
            m_rimMat.SetFloat("_GlowStrength", 0.55f);
            m_color = color;
            var rim = CreatePart("Rim", s_ring, m_rimMat);
            rim.transform.localPosition = new Vector3(0, 0.16f, 0);
            m_rim = rim.transform;
            m_glowRim = rim;

            // Wall colliders: separate unscaled root so box sizes stay sane.
            m_wallRoot = new GameObject("Walls").transform;
            m_wallRoot.SetParent(transform, false);
            m_wallRoot.gameObject.layer = GameLayers.HoleColliders;
            // Its own body, not part of the hole's: the hole moves with a velocity (MovePosition) and its walls used to
            // hit what they touched with it, flinging things at the hole's speed. As a separate kinematic body that just
            // follows the hole's transform they only ever push out of an overlap, never shove.
            var wallBody = m_wallRoot.gameObject.AddComponent<Rigidbody>();
            wallBody.isKinematic = true;
            wallBody.useGravity = false;
            m_walls = new BoxCollider[WallCount];
            for (int i = 0; i < WallCount; i++)
            {
                var w = new GameObject("Wall" + i);
                w.layer = GameLayers.HoleColliders;
                w.transform.SetParent(m_wallRoot, false);
                m_walls[i] = w.AddComponent<BoxCollider>();
                m_walls[i].sharedMaterial = ApronMaterial;
            }
        }

        /// <summary>
        /// The apron's top sits this far under the ground: something standing on the ground (often a hair into it) is
        /// clear of it when it starts to fall, instead of overlapping its edge and being pushed out sideways.
        /// </summary>
        public static float ApronDrop = 0.1f;

        static PhysicsMaterial s_apron;
        /// <summary>
        /// Ground-like friction: things resting on the edge stay where they are instead of gliding. The walls have no
        /// velocity of their own (separate body), so the hole sliding under something does not drag it.
        /// </summary>
        static PhysicsMaterial ApronMaterial => s_apron ? s_apron : (s_apron = new PhysicsMaterial("HoleApron")
        {
            dynamicFriction = 0.6f, staticFriction = 0.6f, frictionCombine = PhysicsMaterialCombine.Average,
        });

        GameObject CreatePart(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(m_scaled, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        /// <summary>
        /// Textured rim (shop skin) instead of the coloured glow ring, or back to the glow ring with no art.
        /// The hole itself does not change.
        /// </summary>
        public void SetSkin(Sprite art, Material template)
        {
            if (m_skinRim) Destroy(m_skinRim);
            if (m_skinMat) Destroy(m_skinMat);
            m_skinRim = null;
            m_skinMat = null;
            m_glowRim.SetActive(!art || !template);
            m_rim = m_glowRim.transform;
            if (!art || !template) return;
            if (!s_skinQuad)
            {
                float h = SkinHalfSize;
                s_skinQuad = new Mesh { name = "HoleSkinQuad" };
                s_skinQuad.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) };
                s_skinQuad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                s_skinQuad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                s_skinQuad.RecalculateBounds();
            }
            m_skinMat = new Material(template) { mainTexture = art.texture };
            m_skinRim = CreatePart("SkinRim", s_skinQuad, m_skinMat);
            m_skinRim.transform.localPosition = new Vector3(0, 0.16f, 0);
            m_rim = m_skinRim.transform;
        }

        public void SetRadius(float r, float groundY)
        {
            m_radius = r;
            ApplyScale();
            m_interiorMat.SetFloat("_GroundY", groundY);
            m_interiorMat.SetFloat("_FadeDepth", 0.6f + r * 0.9f);
            if (Mathf.Abs(r - m_builtRadius) < 0.02f) return;
            m_builtRadius = r;
            WallsVersion++;

            // Each piece is the shaft wall below ground and, with its top at ground level, the apron round the
            // opening: what hangs over the edge rests on it and tips in over the rim (reference video), while
            // what is fully over the opening drops straight. Only falling objects touch them (HoleColliders).
            const float wallHeight = 60f;
            // Wide enough to carry the overhanging part of a tall building lying across the edge: falling objects
            // ignore the real ground collider, so the apron is the ground round the opening for them.
            float thickness = WallThickness(r);
            float segLen = 2f * Mathf.PI * (r + thickness) / WallCount * 1.1f;
            for (int i = 0; i < WallCount; i++)
            {
                float a = i * Mathf.PI * 2f / WallCount;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var t = m_walls[i].transform;
                t.localPosition = dir * (r + thickness * 0.5f) + Vector3.down * (wallHeight * 0.5f + ApronDrop);
                t.localRotation = Quaternion.LookRotation(dir);
                m_walls[i].size = new Vector3(segLen, wallHeight, thickness);
            }
        }

        /// <summary>How far the apron reaches out past the rim.</summary>
        public static float WallThickness(float radius) => Mathf.Max(20f, radius * 3f);

        public void SetVisible(bool visible)
        {
            m_scaled.gameObject.SetActive(visible);
            m_wallRoot.gameObject.SetActive(visible);
            WallsVersion++;
        }

        /// <summary>Size-up feedback: the rim pulses outwards and flashes white (reference video 112s/140s/246s).</summary>
        public void Flash()
        {
            m_flash = 1f;
            m_punchTime = 0f;
            enabled = true;
        }

        /// <summary>The mouth squashes and bounces back with each swallow (the player's hole).</summary>
        public void Chew()
        {
            if (!GameplayVFXProfile.I.Chew.Enabled) return;
            // A chew already under way keeps going unless it is past its first bounce: no jitter in a fast burst.
            if (m_chewTime < GameplayVFXProfile.I.Chew.Seconds * 0.5f) return;
            m_chewTime = 0f;
            enabled = true;
        }

        float m_radius = 1f;
        float m_punchTime = float.MaxValue;
        float m_chewTime = float.MaxValue;

        /// <summary>The look only: swallowing and the walls below ground use the real radius.</summary>
        void ApplyScale()
        {
            var s = GameplayVFXProfile.I.SizeUp;
            float k = 1f;
            if (m_punchTime < s.PunchRiseSeconds) k += s.Punch * Mathf.Sin(m_punchTime / s.PunchRiseSeconds * Mathf.PI * 0.5f);
            else if (m_punchTime < s.PunchRiseSeconds + s.PunchSettleSeconds)
                k += s.Punch * (1f - Mathf.SmoothStep(0f, 1f, (m_punchTime - s.PunchRiseSeconds) / s.PunchSettleSeconds));
            float r = m_radius * k;
            float x = 1f, z = 1f;
            var chew = GameplayVFXProfile.I.Chew;
            if (m_chewTime < chew.Seconds)
            {
                float t = m_chewTime / chew.Seconds;
                float squash = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * chew.Amount;
                x = 1f + squash;
                z = 1f - squash * 0.7f;
            }
            m_scaled.localScale = new Vector3(r * x, 1, r * z);
        }

        void Awake() => enabled = false;

        void Update()
        {
            m_flash = Mathf.Max(0f, m_flash - Time.deltaTime / FlashDuration);
            float t = 1f - m_flash;                       // 0..1
            float pulse = Mathf.Sin(t * Mathf.PI);        // 0 -> 1 -> 0
            if (m_rim) m_rim.localScale = Vector3.one * (1f + 0.08f * pulse);
            m_rimMat.SetColor("_Color", Color.Lerp(m_color, Color.white, pulse * 0.4f));
            if (m_skinMat) m_skinMat.SetFloat("_Flash", pulse);
            var size = GameplayVFXProfile.I.SizeUp;
            bool punching = m_punchTime < size.PunchRiseSeconds + size.PunchSettleSeconds;
            bool chewing = m_chewTime < GameplayVFXProfile.I.Chew.Seconds;
            m_punchTime += Time.deltaTime;
            m_chewTime += Time.deltaTime;
            ApplyScale();
            if (m_flash <= 0f && !punching && !chewing) enabled = false;
        }

        public void SetColor(Color color)
        {
            m_color = color;
            m_rimMat.SetColor("_Color", color);
            m_interiorMat.SetColor("_TopColor", Color.Lerp(color, new Color(0.005f, 0.015f, 0.025f), 0.88f));
            m_interiorMat.SetColor("_SwirlColor", color);
        }

        static void EnsureMeshes()
        {
            if (s_disc) return;

            // Disc (unit radius) for the stencil mask.
            s_disc = new Mesh { name = "HoleDisc" };
            var dv = new Vector3[Segments + 1];
            var dt = new int[Segments * 3];
            dv[0] = Vector3.zero;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                dv[i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                dt[i * 3] = 0;
                dt[i * 3 + 1] = (i + 1) % Segments + 1;
                dt[i * 3 + 2] = i + 1;
            }
            s_disc.vertices = dv;
            s_disc.triangles = dt;
            s_disc.RecalculateBounds();

            // Tube: open cylinder from y=0 down to -Depth, plus a black floor.
            s_tube = new Mesh { name = "HoleTube" };
            var tv = new Vector3[(Segments + 1) * 2 + Segments + 1];
            var tt = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                tv[i * 2] = d;
                tv[i * 2 + 1] = d + Vector3.down * Depth;
            }
            for (int i = 0; i < Segments; i++)
            {
                int a0 = i * 2, a1 = i * 2 + 1, b0 = i * 2 + 2, b1 = i * 2 + 3;
                tt.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
            }
            int floorCenter = (Segments + 1) * 2;
            tv[floorCenter] = Vector3.down * Depth;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                tv[floorCenter + 1 + i] = new Vector3(Mathf.Cos(a), -Depth, Mathf.Sin(a));
            }
            for (int i = 0; i < Segments; i++)
                tt.AddRange(new[] { floorCenter, floorCenter + 1 + i, floorCenter + 1 + (i + 1) % Segments });
            s_tube.vertices = tv;
            s_tube.SetTriangles(tt, 0);
            s_tube.RecalculateBounds();
            s_tube.bounds = new Bounds(Vector3.down * Depth * 0.5f, new Vector3(2.2f, Depth + 1, 2.2f));

            // Ring: inner radius 1, outer 1 + RimWidth*2 (solid band then glow). uv.x 0..1 across.
            s_ring = new Mesh { name = "HoleRing" };
            var rv = new Vector3[(Segments + 1) * 2];
            var ruv = new Vector2[(Segments + 1) * 2];
            var rt = new int[Segments * 6];
            float outer = 1f + RimWidth * 2.2f;
            for (int i = 0; i <= Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                rv[i * 2] = d * 0.985f;
                rv[i * 2 + 1] = d * outer;
                ruv[i * 2] = new Vector2(0, i / (float)Segments);
                ruv[i * 2 + 1] = new Vector2(1, i / (float)Segments);
            }
            for (int i = 0; i < Segments; i++)
            {
                int a0 = i * 2, a1 = i * 2 + 1, b0 = i * 2 + 2, b1 = i * 2 + 3;
                rt[i * 6] = a0; rt[i * 6 + 1] = a1; rt[i * 6 + 2] = b0;
                rt[i * 6 + 3] = b0; rt[i * 6 + 4] = a1; rt[i * 6 + 5] = b1;
            }
            s_ring.vertices = rv;
            s_ring.uv = ruv;
            s_ring.triangles = rt;
            s_ring.RecalculateBounds();
        }
    }
}
