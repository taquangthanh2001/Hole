using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Level change wipe: the screen falls into a hole (a round opening shrinks onto the player's hole), the next
    /// map loads behind the dark screen with "LEVEL N" on it, then the opening grows back from the new hole.
    /// Covers the empty frames while a map unloads and loads. Built at runtime on its own top canvas; blocks taps
    /// while it is on screen.
    /// </summary>
    public class HoleTransition : MonoBehaviour
    {
        const float CloseSeconds = 0.55f;
        const float OpenSeconds = 0.6f;
        /// <summary>Test only: stretches the wipe so a capture can catch it (Tools/Hole Dev/Slow Wipe).</summary>
        public static float DebugSlow = 1f;
        static readonly int IdCenter = Shader.PropertyToID("_Center");
        static readonly int IdRadius = Shader.PropertyToID("_Radius");
        static readonly int IdRim = Shader.PropertyToID("_Rim");
        static readonly int IdScreen = Shader.PropertyToID("_ScreenSize");

        Image m_cover;
        Material m_mat;
        TMP_Text m_title;
        TMP_Text m_subtitle;
        RectTransform m_textRoot;
        float m_radius;
        Vector2 m_center;

        /// <summary>True while the screen is fully covered (between Close and Open).</summary>
        public bool IsClosed { get; private set; }
        public bool Busy { get; private set; }

        public static HoleTransition Create(Transform parent)
        {
            var go = new GameObject("HoleTransition", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var t = go.AddComponent<HoleTransition>();
            t.Build();
            go.SetActive(false);
            return t;
        }

        void Build()
        {
            var shader = Resources.Load<Shader>("Shaders/HoleTransition");
            m_mat = shader ? new Material(shader) : null;
            m_cover = UIKit.Stretch("Cover", transform).gameObject.AddComponent<Image>();
            m_cover.raycastTarget = true; // swallows taps while the wipe runs
            if (m_mat) m_cover.material = m_mat;
            else m_cover.color = new Color(0.043f, 0.059f, 0.18f, 1f); // no shader: plain fade colour

            m_textRoot = UIKit.Rect("Text", transform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1000, 300));
            m_title = UIKit.Text("Title", m_textRoot, "", 150, Color.white, new Vector2(0, 40), new Vector2(1000, 180), 0.3f);
            m_subtitle = UIKit.Text("Subtitle", m_textRoot, "", 64, new Color32(0x05, 0xCB, 0xF1, 255), new Vector2(0, -90), new Vector2(1000, 90), 0.25f);
        }

        /// <summary>Screen point (pixels) of a world position, or the screen centre.</summary>
        public static Vector2 ScreenPoint(Vector3? world)
        {
            var cam = Camera.main;
            if (world.HasValue && cam)
            {
                var p = cam.WorldToScreenPoint(world.Value);
                if (p.z > 0f) return new Vector2(Mathf.Clamp(p.x, 0, Screen.width), Mathf.Clamp(p.y, 0, Screen.height));
            }
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        /// <summary>Radius that uncovers the whole screen from this centre (plus the rim).</summary>
        float FullRadius(Vector2 c)
        {
            float dx = Mathf.Max(c.x, Screen.width - c.x), dy = Mathf.Max(c.y, Screen.height - c.y);
            return Mathf.Sqrt(dx * dx + dy * dy) + RimPixels + 4f;
        }

        float RimPixels => Mathf.Max(12f, Screen.height * 0.012f);

        void Apply()
        {
            if (!m_mat) { m_cover.canvasRenderer.SetAlpha(m_radius <= 0f ? 1f : Mathf.Clamp01(1f - m_radius / FullRadius(m_center))); return; }
            m_mat.SetVector(IdCenter, m_center);
            m_mat.SetFloat(IdRadius, m_radius);
            m_mat.SetFloat(IdRim, RimPixels);
            m_mat.SetVector(IdScreen, new Vector4(Screen.width, Screen.height, 0, 0));
        }

        /// <summary>Shrinks the opening onto <paramref name="center"/> until the screen is covered, then shows the title.</summary>
        public IEnumerator Close(Vector2 center, string title, string subtitle)
        {
            if (IsClosed) { SetText(title, subtitle); yield break; }
            Busy = true;
            gameObject.SetActive(true);
            m_center = center;
            float from = FullRadius(center);
            SetText(null, null);
            float closeTime = CloseSeconds * DebugSlow;
            for (float t = 0; t < closeTime; t += Time.unscaledDeltaTime)
            {
                float k = t / closeTime;
                m_radius = from * (1f - k * k * k); // slow start, then sucked in
                Apply();
                yield return null;
            }
            m_radius = 0f;
            Apply();
            IsClosed = true;
            Haptics.Play(Haptics.Strength.Light);
            SetText(title, subtitle);
            yield return Pop(m_textRoot, 0.25f);
            Busy = false;
        }

        /// <summary>Covers the screen at once (first load), with the title.</summary>
        public void SetClosed(string title, string subtitle)
        {
            gameObject.SetActive(true);
            m_radius = 0f;
            m_center = ScreenPoint(null);
            Apply();
            IsClosed = true;
            SetText(title, subtitle);
        }

        /// <summary>Grows the opening from <paramref name="center"/> until the screen is clear, then hides.</summary>
        public IEnumerator Open(Vector2 center)
        {
            if (!IsClosed) yield break;
            Busy = true;
            m_center = center;
            float to = FullRadius(center);
            // A short beat on the dark screen so the title can be read even when the map loaded fast.
            yield return new WaitForSecondsRealtime(0.35f * DebugSlow);
            SetText(null, null);
            float openTime = OpenSeconds * DebugSlow;
            for (float t = 0; t < openTime; t += Time.unscaledDeltaTime)
            {
                float k = t / openTime;
                float e = 1f - (1f - k) * (1f - k) * (1f - k); // fast out, eases at the end
                m_radius = to * e;
                Apply();
                yield return null;
            }
            IsClosed = false;
            Busy = false;
            gameObject.SetActive(false);
        }

        void SetText(string title, string subtitle)
        {
            m_textRoot.gameObject.SetActive(!string.IsNullOrEmpty(title));
            m_title.text = title ?? "";
            m_subtitle.text = subtitle ?? "";
        }

        static IEnumerator Pop(Transform t, float duration)
        {
            for (float e = 0; e < duration; e += Time.unscaledDeltaTime)
            {
                float k = e / duration;
                float s = k < 0.7f ? Mathf.Lerp(0.4f, 1.1f, k / 0.7f) : Mathf.Lerp(1.1f, 1f, (k - 0.7f) / 0.3f);
                t.localScale = Vector3.one * s;
                yield return null;
            }
            t.localScale = Vector3.one;
        }
    }
}
