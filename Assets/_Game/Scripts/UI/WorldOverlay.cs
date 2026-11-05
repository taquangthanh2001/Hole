using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Screen-space elements anchored to world objects: hole name/size labels, "+N" popups,
    /// and edge arrows pointing at off-screen holes.
    /// </summary>
    public class WorldOverlay : MonoBehaviour
    {
        [SerializeField] RectTransform m_labelTemplate;   // children: Name (TMP), Bar/Fill (Image), Size (TMP)
        [SerializeField] TMP_Text m_popupTemplate;
        [SerializeField] RectTransform m_arrowTemplate;   // Image pointing up

        class Label { public RectTransform Root; public TMP_Text Name, Size; public Image Fill; public Hole Hole; }
        class PopupItem { public TMP_Text Text; public Vector3 World; public float Scale; public float Start; public float Life; }
        class IconItem { public Image Image; public Vector3 World; public float Start; public float Life; public float Size; }
        class RiseItem { public Image Image; public Hole Hole; public Vector2 Offset; public float Start, Delay, Life, Size; public Color Color; }

        readonly List<Label> m_labels = new List<Label>();
        readonly List<RectTransform> m_arrows = new List<RectTransform>();
        readonly List<PopupItem> m_popups = new List<PopupItem>();
        readonly Stack<TMP_Text> m_popupPool = new Stack<TMP_Text>();
        readonly List<IconItem> m_icons = new List<IconItem>();
        readonly Stack<Image> m_iconPool = new Stack<Image>();
        readonly List<RiseItem> m_rises = new List<RiseItem>();
        readonly Stack<Image> m_risePool = new Stack<Image>();
        TMP_Text m_sizeText;
        Hole m_sizeHole;
        float m_sizeStart = -10f;
        RectTransform m_rect;
        Camera m_cam;
        HoleManager m_manager;

        void Awake()
        {
            m_rect = (RectTransform)transform;
            m_labelTemplate.gameObject.SetActive(false);
            m_popupTemplate.gameObject.SetActive(false);
            m_arrowTemplate.gameObject.SetActive(false);
        }

        const float BarHeight = 16f, BarInset = 3f;
        bool m_styled;

        /// <summary>
        /// Slim progress pill under the name: the ripped bar sprites stretch into a tapered cigar at label size
        /// and read wider than a small hole.
        /// </summary>
        void RestyleLabel()
        {
            if (m_styled) return;
            m_styled = true;
            var pill = Capsule();
            var bar = (RectTransform)m_labelTemplate.Find("Bar");
            bar.anchoredPosition = new Vector2(0f, -4f);
            bar.sizeDelta = new Vector2(120f, BarHeight);
            StylePill(bar.GetComponent<Image>(), pill, new Color(0.06f, 0.05f, 0.16f, 0.85f), BarHeight);
            var fill = (RectTransform)bar.Find("Fill");
            fill.offsetMin = new Vector2(BarInset, BarInset);
            StylePill(fill.GetComponent<Image>(), pill, Color.white, BarHeight - BarInset * 2f);
            var name = (RectTransform)m_labelTemplate.Find("Name");
            name.anchoredPosition = new Vector2(0f, 24f);
            name.GetComponent<TMP_Text>().fontSize = 28f;
            var size = (RectTransform)m_labelTemplate.Find("Size");
            size.anchoredPosition = new Vector2(0f, -30f);
            size.GetComponent<TMP_Text>().fontSize = 24f;
        }

        static void StylePill(Image img, Sprite pill, Color color, float height)
        {
            img.color = color;
            img.sprite = pill;
            img.type = Image.Type.Sliced;
            // Caps sized to exactly half the bar height: round ends at any bar length.
            img.pixelsPerUnitMultiplier = CapsuleSize / Mathf.Max(1f, height);
        }

        const int CapsuleSize = 32;
        static Sprite s_capsule;

        /// <summary>White anti-aliased circle as a 9-slice capsule (the HUD pill sprites taper when this thin).</summary>
        static Sprite Capsule()
        {
            if (s_capsule) return s_capsule;
            const int n = CapsuleSize;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LabelCapsule" };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = r - 1f;
            s_capsule = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            return s_capsule;
        }

        public void Bind(HoleManager manager, Camera cam)
        {
            m_manager = manager;
            m_cam = cam;
            Clear();
            // Bind runs before the HUD (and so Awake) is active: restyle the template here, before cloning it.
            RestyleLabel();
            foreach (var h in manager.Holes)
            {
                var root = Instantiate(m_labelTemplate, m_labelTemplate.parent);
                root.gameObject.SetActive(true);
                var label = new Label
                {
                    Root = root,
                    Hole = h,
                    Name = root.Find("Name").GetComponent<TMP_Text>(),
                    Size = root.Find("Size").GetComponent<TMP_Text>(),
                    Fill = root.Find("Bar/Fill").GetComponent<Image>(),
                };
                label.Name.text = h.IsPlayer ? "" : h.DisplayName;
                label.Name.color = Color.Lerp(h.Color, Color.white, 0.25f);
                label.Fill.color = Color.Lerp(h.Color, Color.white, 0.35f);
                m_labels.Add(label);

                if (!h.IsPlayer)
                {
                    var arrow = Instantiate(m_arrowTemplate, m_arrowTemplate.parent);
                    arrow.GetComponent<Image>().color = h.Color;
                    m_arrows.Add(arrow);
                }
                else m_arrows.Add(null);
            }
        }

        public void Clear()
        {
            foreach (var l in m_labels) if (l.Root) Destroy(l.Root.gameObject);
            foreach (var a in m_arrows) if (a) Destroy(a.gameObject);
            foreach (var p in m_popups) { p.Text.gameObject.SetActive(false); m_popupPool.Push(p.Text); }
            foreach (var ic in m_icons) { ic.Image.gameObject.SetActive(false); m_iconPool.Push(ic.Image); }
            m_icons.Clear();
            foreach (var r in m_rises) { r.Image.gameObject.SetActive(false); m_risePool.Push(r.Image); }
            m_rises.Clear();
            if (m_sizeText) m_sizeText.gameObject.SetActive(false);
            m_sizeHole = null;
            SetLost(false);
            m_labels.Clear();
            m_arrows.Clear();
            m_popups.Clear();
        }

        public void Popup(Vector3 world, string text, Color color, float scale = 1f)
        {
            var t = m_popupPool.Count > 0 ? m_popupPool.Pop() : Instantiate(m_popupTemplate, m_popupTemplate.transform.parent);
            t.gameObject.SetActive(true);
            t.text = text;
            t.color = color;
            t.transform.localScale = Vector3.one * scale;
            m_popups.Add(new PopupItem { Text = t, World = world, Start = Time.time, Life = GameplayVFXProfile.I.Score.LifeSeconds, Scale = scale });
        }

        /// <summary>A sprite that pops in at a world point and fades (e.g. the skull inside a hole after a kill).</summary>
        public void IconPopup(Vector3 world, Sprite sprite, Color color, float size, float life = 1.2f)
        {
            if (!sprite) return;
            Image img;
            if (m_iconPool.Count > 0) img = m_iconPool.Pop();
            else
            {
                var go = new GameObject("IconPopup", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(m_rect, false);
                img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
            }
            img.sprite = sprite;
            img.color = color;
            img.rectTransform.sizeDelta = Vector2.one * size;
            img.gameObject.SetActive(true);
            img.transform.SetAsLastSibling();
            m_icons.Add(new IconItem { Image = img, World = world, Start = Time.time, Life = life, Size = size });
        }

        // ---- Size-up (reference video): big gold "Size N" over the hole + soft arrows floating up behind it ----

        static float SizeUpLife => GameplayVFXProfile.I.SizeUp.TextSeconds;
        static readonly Color SizeTop = new Color(1f, 0.93f, 0.3f), SizeBottom = new Color(1f, 0.55f, 0.12f);
        static readonly Color[] ArrowColors = { new Color(0.8f, 1f, 0.35f, 0.95f), new Color(0.55f, 0.88f, 1f, 0.9f) };

        public void SizeUp(Hole h, int level)
        {
            if (!h) return;
            if (!m_sizeText)
            {
                m_sizeText = Instantiate(m_popupTemplate, m_popupTemplate.transform.parent);
                m_sizeText.name = "SizeUpText";
                m_sizeText.fontSize = m_popupTemplate.fontSize * 1.7f;
                m_sizeText.fontStyle |= FontStyles.Bold;
                m_sizeText.color = Color.white;
                m_sizeText.enableVertexGradient = true;
                m_sizeText.colorGradient = new VertexGradient(SizeTop, SizeTop, SizeBottom, SizeBottom);
                // Outline and shadow come from the template's shared material (navy, Docs/ArtStyle.md). Setting
                // outlineWidth here made a material instance on a text that is not awake yet and threw.
            }
            m_sizeText.text = $"Size {level}";
            m_sizeText.gameObject.SetActive(true);
            m_sizeText.transform.SetAsLastSibling();
            m_sizeHole = h;
            m_sizeStart = Time.time;

            // A few arrows behind the text, staggered so they keep rising for about a second.
            for (int i = 0; i < 5; i++)
            {
                Image img;
                if (m_risePool.Count > 0) img = m_risePool.Pop();
                else
                {
                    var go = new GameObject("SizeUpArrow", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(m_rect, false);
                    img = go.GetComponent<Image>();
                    img.raycastTarget = false;
                    img.sprite = ArrowSprite();
                }
                img.gameObject.SetActive(true);
                img.transform.SetSiblingIndex(m_sizeText.transform.GetSiblingIndex());
                float x = (i - 2) * 0.42f + Random.Range(-0.1f, 0.1f);
                m_rises.Add(new RiseItem
                {
                    Image = img, Hole = h, Offset = new Vector2(x, Random.Range(-0.15f, 0.15f)), Start = Time.time,
                    Delay = Mathf.Abs(i - 2) * 0.08f + Random.Range(0f, 0.08f), Life = 0.8f,
                    Size = Random.Range(75f, 110f) * (i == 2 ? 1.3f : 1f), Color = ArrowColors[i % 2],
                });
            }
        }

        Image m_directionArrow;

        /// <summary>Beside the rim of the player's hole, pointing where it is heading. Fades out when it stops.</summary>
        void UpdateDirectionArrow()
        {
            var p = m_manager.Player;
            bool show = GameplayVFXProfile.I.Feedback.DirectionArrow && p && p.Alive && p.Velocity.sqrMagnitude > 0.25f;
            if (!m_directionArrow)
            {
                if (!show) return;
                var go = new GameObject("DirectionArrow", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(m_rect, false);
                m_directionArrow = go.GetComponent<Image>();
                m_directionArrow.raycastTarget = false;
                m_directionArrow.sprite = ArrowSprite();
                m_directionArrow.rectTransform.sizeDelta = new Vector2(56f, 56f);
            }
            m_directionArrow.gameObject.SetActive(show);
            if (!show) return;
            var dir = p.Velocity.normalized;
            var from = m_cam.WorldToScreenPoint(p.Position + dir * (p.Radius * 1.22f));
            var to = m_cam.WorldToScreenPoint(p.Position + dir * (p.Radius * 1.22f + 1f));
            var rt = m_directionArrow.rectTransform;
            rt.anchoredPosition = ScreenToLocal(from);
            var sd = to - from;
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(sd.y, sd.x) * Mathf.Rad2Deg - 90f);
            m_directionArrow.color = p.Color;
        }

        void UpdateSizeUp()
        {
            if (m_sizeText && m_sizeText.gameObject.activeSelf)
            {
                float t = (Time.time - m_sizeStart) / SizeUpLife;
                if (t >= 1f || !m_sizeHole || !m_sizeHole.Alive) m_sizeText.gameObject.SetActive(false);
                else
                {
                    // Just above the far rim; pops in big, settles, drifts up a little and fades at the end.
                    var sp = m_cam.WorldToScreenPoint(m_sizeHole.Position + HoleCameraController.ScreenUp * m_sizeHole.Radius);
                    ((RectTransform)m_sizeText.transform).anchoredPosition = ScreenToLocal(sp) + Vector2.up * (70f + 30f * t);
                    float s = t < 0.12f ? Mathf.Lerp(0.4f, 1.25f, t / 0.12f) : t < 0.22f ? Mathf.Lerp(1.25f, 1f, (t - 0.12f) / 0.1f) : 1f;
                    m_sizeText.transform.localScale = Vector3.one * s;
                    m_sizeText.alpha = t < 0.75f ? 1f : 1f - (t - 0.75f) / 0.25f;
                }
            }

            for (int i = m_rises.Count - 1; i >= 0; i--)
            {
                var r = m_rises[i];
                float t = (Time.time - r.Start - r.Delay) / r.Life;
                if (t >= 1f || !r.Hole || !r.Hole.Alive)
                {
                    r.Image.gameObject.SetActive(false);
                    m_risePool.Push(r.Image);
                    m_rises.RemoveAt(i);
                    continue;
                }
                if (t < 0f) { r.Image.enabled = false; continue; }
                r.Image.enabled = true;
                var h = r.Hole;
                var world = h.Position + new Vector3(r.Offset.x, 0f, 0.35f + r.Offset.y) * h.Radius;
                float ease = 1f - (1f - t) * (1f - t);
                r.Image.rectTransform.anchoredPosition = ScreenToLocal(m_cam.WorldToScreenPoint(world)) + Vector2.up * (20f + 150f * ease);
                r.Image.rectTransform.sizeDelta = Vector2.one * r.Size;
                var c = r.Color;
                c.a *= t < 0.2f ? t / 0.2f : 1f - (t - 0.2f) / 0.8f;
                r.Image.color = c;
            }
        }

        // ---- Lost at sea (reference video): "GOT LOST? COME BACK!" band + yellow arrows leading back to land ----

        /// <summary>Metres of open water between the hole's rim and the coast before the guide shows.</summary>
        public static float LostDistance = 14f;
        const int LostArrowCount = 5;
        static readonly Color LostYellow = new Color(1f, 0.88f, 0.1f);
        RectTransform m_lostBand;
        readonly Image[] m_lostArrows = new Image[LostArrowCount];
        bool m_lost;
        float m_lostSince;

        void UpdateLost()
        {
            var p = m_manager.Player;
            bool lost = false;
            if (p && p.Alive && WaterShore.Sea)
            {
                // A little hysteresis so it does not flicker right at the limit.
                float limit = LostDistance + p.Radius - (m_lost ? 3f : 0f);
                lost = WaterShore.DistanceToLand(p.Position) > limit;
            }
            if (lost != m_lost) SetLost(lost);
            if (!m_lost) return;

            // The band blinks: 2.2 s on (popping in), 1 s off.
            float since = Time.time - m_lostSince;
            float cycle = since % 3.2f;
            bool band = cycle < 2.2f;
            m_lostBand.gameObject.SetActive(band);
            if (band) m_lostBand.localScale = Vector3.one * (cycle < 0.15f ? Mathf.Lerp(1.15f, 1f, cycle / 0.15f) : 1f);

            // Chevrons marching from the hole towards the coast, drawn on the water.
            var dir = WaterShore.DirectionToLand(p.Position);
            if (dir == Vector3.zero) dir = Vector3.back;
            float spacing = 2.6f + p.Radius * 0.45f;
            float phase = (Time.time * 1.2f) % 1f;
            for (int i = 0; i < LostArrowCount; i++)
            {
                var img = m_lostArrows[i];
                float k = i + phase;
                var world = p.Position + dir * (p.Radius * 1.15f + k * spacing);
                var a = m_cam.WorldToScreenPoint(world);
                var b = m_cam.WorldToScreenPoint(world + dir);
                if (a.z <= 0f) { img.enabled = false; continue; }
                img.enabled = true;
                img.rectTransform.anchoredPosition = ScreenToLocal(a);
                var sd = new Vector2(b.x - a.x, b.y - a.y);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(sd.y, sd.x) * Mathf.Rad2Deg - 90f);
                img.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(115f, 145f, k / LostArrowCount);
                var c = LostYellow;
                c.a = Mathf.Clamp01(k / 0.6f) * Mathf.Clamp01((LostArrowCount - k) / 1.2f);
                img.color = c;
            }
        }

        void SetLost(bool lost)
        {
            m_lost = lost;
            m_lostSince = Time.time;
            if (lost && !m_lostBand) BuildLost();
            if (!m_lostBand) return;
            m_lostBand.gameObject.SetActive(lost);
            foreach (var a in m_lostArrows) if (a) a.gameObject.SetActive(lost);
        }

        void BuildLost()
        {
            float h = m_rect.rect.height;
            for (int i = 0; i < LostArrowCount; i++)
            {
                var go = new GameObject("LostArrow", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(m_rect, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.sprite = ChevronSprite();
                m_lostArrows[i] = img;
            }

            var band = new GameObject("LostBand", typeof(RectTransform), typeof(Image));
            m_lostBand = (RectTransform)band.transform;
            m_lostBand.SetParent(m_rect, false);
            m_lostBand.anchorMin = new Vector2(0f, 1f);
            m_lostBand.anchorMax = new Vector2(1f, 1f);
            m_lostBand.pivot = new Vector2(0.5f, 1f);
            m_lostBand.anchoredPosition = new Vector2(0f, -h * 0.2f); // under the HUD and the leaderboard
            m_lostBand.sizeDelta = new Vector2(0f, h * 0.12f);
            // Over the rest of the HUD (the goal hint shows faintly behind it, as in the reference).
            var layer = band.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 50;
            var bg = band.GetComponent<Image>();
            bg.color = new Color(0.07f, 0.07f, 0.1f, 0.85f);
            bg.raycastTarget = false;
            LostLine(m_lostBand, "GOT LOST?", LostYellow, new Vector2(0f, 0.48f), new Vector2(1f, 0.98f), h * 0.045f);
            LostLine(m_lostBand, "COME BACK!", Color.white, new Vector2(0f, 0.05f), new Vector2(1f, 0.5f), h * 0.034f);
        }

        void LostLine(RectTransform parent, string text, Color color, Vector2 min, Vector2 max, float size)
        {
            var t = Instantiate(m_popupTemplate, parent);
            t.name = text;
            t.gameObject.SetActive(true);
            var rt = (RectTransform)t.transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            t.text = text;
            t.enableAutoSizing = false;
            t.fontSize = size;
            t.fontStyle |= FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.alpha = 1f;
        }

        static Sprite s_chevron;

        /// <summary>Glowing yellow triangle pointing up (white, tinted in code), with a soft halo.</summary>
        static Sprite ChevronSprite()
        {
            if (s_chevron) return s_chevron;
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LostChevron" };
            var px = new Color32[n * n];
            // Triangle corners in -1..1 space, rounded by measuring the distance to an inset triangle.
            var t0 = new Vector2(0f, 0.62f); var t1 = new Vector2(-0.62f, -0.48f); var t2 = new Vector2(0.62f, -0.48f);
            const float round = 0.14f, halo = 0.22f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var q = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                    float d = TriangleDistance(q, t0, t1, t2) - round;   // < 0 inside
                    float core = Mathf.Clamp01(0.5f - d * n * 0.5f);
                    float glow = Mathf.Clamp01(1f - Mathf.Max(0f, d) / halo) * 0.35f;
                    float a = Mathf.Max(core, glow * glow * 2f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s_chevron = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return s_chevron;
        }

        /// <summary>Signed distance from q to triangle abc (negative inside).</summary>
        static float TriangleDistance(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(SegmentDistance(q, a, b), Mathf.Min(SegmentDistance(q, b, c), SegmentDistance(q, c, a)));
            bool inside = Cross(b - a, q - a) <= 0f == Cross(c - b, q - b) <= 0f && Cross(c - b, q - b) <= 0f == Cross(a - c, q - c) <= 0f;
            return inside ? -d : d;
        }

        static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        static float SegmentDistance(Vector2 q, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
            return (q - (a + ab * t)).magnitude;
        }

        static Sprite s_arrow;

        /// <summary>Soft white up-arrow (head + shaft), drawn once in code.</summary>
        static Sprite ArrowSprite()
        {
            if (s_arrow) return s_arrow;
            const int n = 64, ss = 4;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SizeUpArrow" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float u = (x + (sx + 0.5f) / ss) / n * 2f - 1f;  // -1..1
                            float v = (y + (sy + 0.5f) / ss) / n;            // 0 bottom .. 1 top
                            bool head = v >= 0.45f && v <= 0.95f && Mathf.Abs(u) <= (0.95f - v) / 0.5f * 0.9f;
                            bool shaft = v >= 0.05f && v < 0.47f && Mathf.Abs(u) <= 0.36f;
                            if (head || shaft) hit++;
                        }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(hit * 255 / (ss * ss)));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s_arrow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return s_arrow;
        }

        void LateUpdate()
        {
            if (!m_cam || m_manager == null) return;
            UpdateDirectionArrow();
            var rect = m_rect.rect;

            for (int i = 0; i < m_labels.Count; i++)
            {
                var l = m_labels[i];
                var h = l.Hole;
                bool alive = h && h.Alive;
                var sp = alive ? m_cam.WorldToScreenPoint(h.Position - HoleCameraController.ScreenUp * (h.Radius * 1.12f + 0.5f)) : Vector3.zero;
                // The top fifth holds the HUD and leaderboard: hide name tags there instead of drawing over them.
                bool onScreen = alive && sp.z > 0 && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height * 0.8f;
                l.Root.gameObject.SetActive(onScreen);
                if (onScreen)
                {
                    l.Root.anchoredPosition = ScreenToLocal(sp);
                    l.Size.text = $"Size {h.SizeLevel}";
                    // Never narrower than its own height, or the rounded caps overlap.
                    l.Fill.enabled = h.SizeProgress > 0.01f;
                    l.Fill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.14f, 1f, h.SizeProgress), 1f);
                    l.Fill.rectTransform.offsetMax = new Vector2(-BarInset, -BarInset);
                }

                var arrow = m_arrows[i];
                if (!arrow) continue;
                var center = m_cam.WorldToScreenPoint(alive ? h.Position : Vector3.zero);
                bool showArrow = alive && !(center.z > 0 && center.x > 0 && center.x < Screen.width && center.y > 0 && center.y < Screen.height);
                arrow.gameObject.SetActive(showArrow);
                if (showArrow)
                {
                    var me = m_manager.Player ? m_manager.Player.Position : m_cam.transform.position;
                    var dir3 = h.Position - me;
                    var dir = new Vector2(dir3.x, dir3.z).normalized;
                    var half = new Vector2(rect.width * 0.5f - 40f, rect.height * 0.5f - 60f);
                    float k = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
                    arrow.anchoredPosition = dir * k;
                    // hole_arrow artwork points down; rotate it towards the target direction.
                    arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
                    float s = Mathf.Lerp(1.1f, 0.6f, Mathf.InverseLerp(10f, 80f, dir3.magnitude)) * (h.SizeLevel > (m_manager.Player ? m_manager.Player.SizeLevel : 0) ? 1.25f : 1f);
                    arrow.localScale = Vector3.one * s;
                }
            }

            UpdateSizeUp();
            UpdateLost();

            for (int i = m_icons.Count - 1; i >= 0; i--)
            {
                var ic = m_icons[i];
                float t = (Time.time - ic.Start) / ic.Life;
                if (t >= 1f)
                {
                    ic.Image.gameObject.SetActive(false);
                    m_iconPool.Push(ic.Image);
                    m_icons.RemoveAt(i);
                    continue;
                }
                ic.Image.rectTransform.anchoredPosition = ScreenToLocal(m_cam.WorldToScreenPoint(ic.World));
                float s = t < 0.15f ? Mathf.Lerp(0.3f, 1.2f, t / 0.15f) : t < 0.25f ? Mathf.Lerp(1.2f, 1f, (t - 0.15f) / 0.1f) : 1f;
                ic.Image.transform.localScale = Vector3.one * s;
                var c = ic.Image.color;
                c.a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                ic.Image.color = c;
            }

            for (int i = m_popups.Count - 1; i >= 0; i--)
            {
                var p = m_popups[i];
                float t = (Time.time - p.Start) / p.Life;
                if (t >= 1f)
                {
                    p.Text.gameObject.SetActive(false);
                    m_popupPool.Push(p.Text);
                    m_popups.RemoveAt(i);
                    continue;
                }
                var sp = m_cam.WorldToScreenPoint(p.World);
                var score = GameplayVFXProfile.I.Score;
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                var local = ScreenToLocal(sp) + Vector2.up * (40f + score.Rise * eased);
                ((RectTransform)p.Text.transform).anchoredPosition = local;
                float pop = t < score.PopShare ? Mathf.Lerp(score.PopScale, 1f, t / Mathf.Max(0.01f, score.PopShare)) : 1f;
                p.Text.transform.localScale = Vector3.one * (p.Scale * pop);
                float fadeFrom = 1f - score.FadeShare;
                p.Text.alpha = t < fadeFrom ? 1f : 1f - (t - fadeFrom) / Mathf.Max(0.01f, score.FadeShare);
            }
        }

        Vector2 ScreenToLocal(Vector3 sp)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_rect, sp, null, out var local);
            return local;
        }
    }
}
