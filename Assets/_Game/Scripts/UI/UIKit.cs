using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Runtime counterparts of the GameSetup UI helpers, for screens built in code (shop, leaderboard, popups).
    /// Same look: GameArt font, dark outlines, sprite buttons.
    /// </summary>
    public static class UIKit
    {
        // Typography (Docs/ArtStyle.md): white face, dark navy outline, deep navy shadow under it; warm brown on cream.
        public static readonly Color32 Outline = new Color32(0x20, 0x24, 0x5C, 255);
        public static readonly Color32 Shadow = new Color32(0x11, 0x19, 0x4D, 255);
        /// <summary>Text on the cream popup body (UI theme).</summary>
        public static readonly Color TextBrown = new Color32(0x94, 0x60, 0x39, 255);

        /// <summary>Cream popup with a blue title ribbon across its top edge; returns the body to put content on.</summary>
        public static RectTransform Popup(string name, Transform parent, string title, Vector2 pos, Vector2 size)
        {
            var art = GameArt.I;
            var body = Image(name, parent, art.Panel, Color.white, pos, size, true).rectTransform;
            var header = Image("Header", body, art.Header, Color.white, new Vector2(0, size.y * 0.5f - 20f), new Vector2(size.x - 40f, 150f), true);
            Text("Title", header.transform, title, 76, Color.white, new Vector2(0, 6), new Vector2(size.x - 80f, 110f), 0.3f);
            return body;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size, bool sliced = false)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced && sprite && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            else img.preserveAspect = !sliced;
            FitSlices(img);
            return img;
        }

        /// <summary>
        /// A 9-slice image drawn smaller than its sprite's borders gets its corners squashed on one axis only (round
        /// caps turn into flat ovals). Scales the borders down evenly instead, so the caps keep their shape.
        /// Re-run it (Tools/Hole Game/Fit UI Slices) after resizing a sliced image in the scene.
        /// </summary>
        public static void FitSlices(Image img)
        {
            if (!img || !img.sprite || img.type != UnityEngine.UI.Image.Type.Sliced) return;
            var b = img.sprite.border;
            var size = img.rectTransform.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            img.pixelsPerUnitMultiplier = Mathf.Max(1f, (b.y + b.w) / size.y, (b.x + b.z) / size.x);
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, float outline = 0.25f)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (GameArt.I.Font) t.font = GameArt.I.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            // Shared outlined material: setting outlineWidth would need the text to be awake (often under an inactive parent).
            if (outline > 0f && t.font) t.fontSharedMaterial = OutlinedMaterial(t.font, outline);
            return t;
        }

        static readonly System.Collections.Generic.Dictionary<(TMP_FontAsset, float), Material> s_outlined =
            new System.Collections.Generic.Dictionary<(TMP_FontAsset, float), Material>();

        static Material OutlinedMaterial(TMP_FontAsset font, float width)
        {
            width = Mathf.Round(width * 100f) / 100f;
            if (s_outlined.TryGetValue((font, width), out var m) && m) return m;
            m = new Material(font.material) { name = $"{font.name} Outline {width}" };
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            m.SetColor(ShaderUtilities.ID_OutlineColor, Outline);
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, Shadow);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.7f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, width * 2f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            s_outlined[(font, width)] = m;
            return m;
        }

        /// <summary>Sprite button with a centred label; falls back to a tinted plain image if the sprite is missing.</summary>
        public static Button Button(string name, Transform parent, Sprite sprite, string label, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, Action onClick, Color? tint = null)
        {
            var rt = Rect(name, parent, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint ?? Color.white;
            if (sprite && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            else img.preserveAspect = false;
            FitSlices(img);
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);
            btn.colors = colors;
            if (!string.IsNullOrEmpty(label))
            {
                var t = Text("Label", rt, label, fontSize, Color.white, new Vector2(0, 4), size);
                t.textWrappingMode = TextWrappingModes.Normal;
            }
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            btn.gameObject.AddComponent<ButtonPop>();
            return btn;
        }

        public static string Thousands(int v) => v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Squash on press, small overshoot on release: makes every runtime button feel tactile.</summary>
    public class ButtonPop : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        float m_target = 1f, m_scale = 1f;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { m_target = 0.92f; Haptics.Play(Haptics.Strength.Light); }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { m_target = 1.06f; Invoke(nameof(Settle), 0.08f); }
        void Settle() => m_target = 1f;
        void OnDisable() { m_target = m_scale = 1f; transform.localScale = Vector3.one; }
        void Update()
        {
            m_scale = Mathf.Lerp(m_scale, m_target, Time.unscaledDeltaTime * 22f);
            transform.localScale = new Vector3(m_scale, m_scale, 1f);
        }
    }
}
