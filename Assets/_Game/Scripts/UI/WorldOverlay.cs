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
        class PopupItem { public TMP_Text Text; public Vector3 World; public float Start; public float Life; }
        class IconItem { public Image Image; public Vector3 World; public float Start; public float Life; public float Size; }

        readonly List<Label> m_labels = new List<Label>();
        readonly List<RectTransform> m_arrows = new List<RectTransform>();
        readonly List<PopupItem> m_popups = new List<PopupItem>();
        readonly Stack<TMP_Text> m_popupPool = new Stack<TMP_Text>();
        readonly List<IconItem> m_icons = new List<IconItem>();
        readonly Stack<Image> m_iconPool = new Stack<Image>();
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

        public void Bind(HoleManager manager, Camera cam)
        {
            m_manager = manager;
            m_cam = cam;
            Clear();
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
            m_popups.Add(new PopupItem { Text = t, World = world, Start = Time.time, Life = 0.9f });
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

        void LateUpdate()
        {
            if (!m_cam || m_manager == null) return;
            var rect = m_rect.rect;

            for (int i = 0; i < m_labels.Count; i++)
            {
                var l = m_labels[i];
                var h = l.Hole;
                bool alive = h && h.Alive;
                var sp = alive ? m_cam.WorldToScreenPoint(h.Position + Vector3.back * (h.Radius + 0.4f)) : Vector3.zero;
                // The top fifth holds the HUD and leaderboard: hide name tags there instead of drawing over them.
                bool onScreen = alive && sp.z > 0 && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height * 0.8f;
                l.Root.gameObject.SetActive(onScreen);
                if (onScreen)
                {
                    l.Root.anchoredPosition = ScreenToLocal(sp);
                    l.Size.text = $"Size {h.SizeLevel}";
                    l.Fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.04f, h.SizeProgress), 1f);
                    l.Fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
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
                var local = ScreenToLocal(sp) + Vector2.up * (40f + 90f * t);
                ((RectTransform)p.Text.transform).anchoredPosition = local;
                p.Text.alpha = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
            }
        }

        Vector2 ScreenToLocal(Vector3 sp)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_rect, sp, null, out var local);
            return local;
        }
    }
}
