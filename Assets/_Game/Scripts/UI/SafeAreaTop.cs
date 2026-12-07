using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Moves the children of this rect that hang from the top edge (the HUD top bar: level, timer, score) down below
    /// the phone's notch / status bar, by the top inset of Screen.safeArea (asked 2026-11-30: the timer frame sat
    /// under the notch). Full-screen children (joystick area, world overlay) are left alone, so world labels stay
    /// over their objects. Follows the safe area if it changes (rotation, split screen).
    /// </summary>
    [DisallowMultipleComponent]
    public class SafeAreaTop : MonoBehaviour
    {
        /// <summary>Extra gap under the notch, in canvas units.</summary>
        public static float ExtraGap = 8f;

        readonly Dictionary<RectTransform, float> m_baseY = new Dictionary<RectTransform, float>();
        Rect m_lastSafe;
        Vector2Int m_lastScreen;
        float m_lastScale;
        int m_lastChildren;

        void OnEnable() => Apply();

        void LateUpdate()
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas ? canvas.rootCanvas.scaleFactor : 1f;
            // Also when a child is added: the goal row and the boost row are made after the HUD is enabled, and on a
            // phone with a notch they stayed up while the bar above them moved down (2026-12-07: the win conditions
            // covered the score bar on some phones).
            if (Screen.safeArea == m_lastSafe && m_lastScreen.x == Screen.width && m_lastScreen.y == Screen.height && Mathf.Approximately(scale, m_lastScale)
                && transform.childCount == m_lastChildren) return;
            Apply();
        }

        void Apply()
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas ? Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor) : 1f;
            var safe = Screen.safeArea;
            m_lastSafe = safe;
            m_lastScreen = new Vector2Int(Screen.width, Screen.height);
            m_lastScale = scale;
            m_lastChildren = transform.childCount;
            float insetPx = Mathf.Max(0f, Screen.height - safe.yMax);
            float inset = insetPx > 0f ? insetPx / scale + ExtraGap : 0f;
            foreach (Transform t in transform)
            {
                if (!(t is RectTransform rt)) continue;
                if (rt.anchorMin.y < 0.99f || rt.anchorMax.y < 0.99f) continue;   // only things hanging from the top edge
                if (!m_baseY.TryGetValue(rt, out float y)) m_baseY[rt] = y = rt.anchoredPosition.y;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y - inset);
            }
        }
    }
}
