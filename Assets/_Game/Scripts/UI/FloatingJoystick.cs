using UnityEngine;
using UnityEngine.EventSystems;

namespace HoleGame
{
    /// <summary>Joystick that appears where the finger touches down. Put it on a full-screen transparent Image.</summary>
    public class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] RectTransform m_base;
        [SerializeField] RectTransform m_knob;
        [SerializeField] float m_range = 110f;

        public Vector2 Direction { get; private set; }
        public bool Held { get; private set; }

        RectTransform m_area;
        Canvas m_canvas;
        Vector2 m_restPos;

        void Awake()
        {
            m_area = (RectTransform)transform;
            m_canvas = GetComponentInParent<Canvas>();
            m_restPos = m_base.anchoredPosition;
            ResetStick();
        }

        void OnDisable() => ResetStick();

        public void ResetStick()
        {
            Held = false;
            Direction = Vector2.zero;
            if (!m_base) return;
            m_base.anchoredPosition = m_restPos;
            m_knob.anchoredPosition = Vector2.zero;
            m_base.gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData e)
        {
            Held = true;
            m_base.gameObject.SetActive(true);
            var parent = (RectTransform)m_base.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, Cam, out var local);
            // Keep the whole stick on screen.
            var half = parent.rect.size * 0.5f - m_base.rect.size * 0.5f - Vector2.one * 12f;
            local.x = Mathf.Clamp(local.x, -half.x, half.x);
            local.y = Mathf.Clamp(local.y, -half.y, half.y);
            m_base.anchoredPosition = local;
            m_knob.anchoredPosition = Vector2.zero;
            Direction = Vector2.zero;
        }

        public void OnDrag(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_base, e.position, Cam, out var local);
            var clamped = Vector2.ClampMagnitude(local, m_range);
            m_knob.anchoredPosition = clamped;
            var dir = local / m_range;
            Direction = dir.magnitude < 0.12f ? Vector2.zero : Vector2.ClampMagnitude(dir, 1f);
        }

        public void OnPointerUp(PointerEventData e) => ResetStick();

        Camera Cam => m_canvas && m_canvas.renderMode != RenderMode.ScreenSpaceOverlay ? m_canvas.worldCamera : null;
    }
}
