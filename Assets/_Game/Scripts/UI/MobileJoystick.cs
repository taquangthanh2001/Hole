using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

namespace HoleGame
{
    public enum JoystickMode
    {
        /// <summary>Stays at its rest place: the touch only moves the handle.</summary>
        Fixed,
        /// <summary>Base jumps to the touch and stays there until release.</summary>
        Floating,
        /// <summary>Base jumps to the touch and is pulled along when the finger passes the ring (reference video).</summary>
        Dynamic,
    }

    /// <summary>
    /// Virtual joystick on a full-screen transparent Image (uGUI pointer events, so touch and Editor mouse both work).
    /// One finger at a time; other fingers are ignored. See Docs/GameplayReconstruction/JoystickCamera/Analysis.md.
    /// </summary>
    public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const int NoPointer = int.MinValue;

        [SerializeField] RectTransform m_base;
        [SerializeField] RectTransform m_knob;
        [Header("Behaviour")]
        public JoystickMode Mode = JoystickMode.Dynamic;
        [Tooltip("Handle travel in canvas units (the ring's radius).")]
        [FormerlySerializedAs("m_range")] public float Radius = 149f;
        [Tooltip("Share of the travel that gives no input.")]
        [Range(0f, 0.5f)] public float DeadZone = 0.08f;
        [Tooltip("Off: any travel past the dead zone is full speed (reference). On: speed grows with travel.")]
        public bool Analog;
        [Tooltip("Handle travel per unit of finger travel.")]
        [Range(0.5f, 2f)] public float HandleSensitivity = 1f;
        [Tooltip("Seconds of smoothing on the output; 0 = none (reference shows no need for it).")]
        [Range(0f, 0.3f)] public float InputSmoothing;
        [Header("Rest")]
        [Tooltip("Keep the stick on screen while nobody touches it (reference).")]
        public bool ShowAtRest = true;
        [Tooltip("Rest place in screen fractions, from the bottom left.")]
        public Vector2 RestViewport = new Vector2(0.5f, 0.25f);

        /// <summary>The value the game reads: length 0..1, no faster on diagonals.</summary>
        public Vector2 Direction { get; private set; }
        /// <summary>Handle offset over the radius, before the dead zone.</summary>
        public Vector2 RawVector { get; private set; }
        public bool Held => m_pointer != NoPointer;

        Canvas m_canvas;
        Vector2 m_target;
        int m_pointer = NoPointer;

        void Awake()
        {
            m_canvas = GetComponentInParent<Canvas>();
            ResetStick();
        }

        void OnDisable() => ResetStick();

        // A touch that ends while the app is away never sends its up event.
        void OnApplicationFocus(bool focused) { if (!focused) ResetStick(); }

        public void ResetStick()
        {
            m_pointer = NoPointer;
            Direction = m_target = RawVector = Vector2.zero;
            if (!m_base) return;
            m_base.anchoredPosition = RestPosition();
            m_knob.anchoredPosition = Vector2.zero;
            m_base.gameObject.SetActive(ShowAtRest);
        }

        Vector2 RestPosition()
        {
            var size = ((RectTransform)m_base.parent).rect.size;
            return new Vector2((RestViewport.x - 0.5f) * size.x, (RestViewport.y - 0.5f) * size.y);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (Held) return;
            m_pointer = e.pointerId;
            m_base.gameObject.SetActive(true);
            if (Mode == JoystickMode.Fixed)
            {
                m_base.anchoredPosition = RestPosition();
                Move(e);
                return;
            }
            var parent = (RectTransform)m_base.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, Cam, out var local);
            // Keep the whole stick on screen.
            var half = parent.rect.size * 0.5f - Vector2.one * (Radius + 12f);
            local.x = Mathf.Clamp(local.x, -half.x, half.x);
            local.y = Mathf.Clamp(local.y, -half.y, half.y);
            m_base.anchoredPosition = local;
            m_knob.anchoredPosition = Vector2.zero;
            RawVector = m_target = Vector2.zero;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == m_pointer) Move(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == m_pointer) ResetStick();
        }

        void Move(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_base, e.position, Cam, out var local);
            local *= HandleSensitivity;
            float radius = Mathf.Max(1f, Radius);
            if (local.magnitude > radius)
            {
                var excess = local - local.normalized * radius;
                // Dragging past the ring pulls the base along, so turning back is instant instead of crossing the ring.
                if (Mode == JoystickMode.Dynamic) m_base.anchoredPosition += excess / HandleSensitivity;
                local -= excess;
            }
            m_knob.anchoredPosition = local;
            RawVector = local / radius;
            float m = RawVector.magnitude;
            if (m < DeadZone) m_target = Vector2.zero;
            else m_target = RawVector.normalized * (Analog ? Mathf.InverseLerp(DeadZone, 1f, m) : 1f);
            if (InputSmoothing <= 0f) Direction = m_target;
        }

        void Update()
        {
            if (InputSmoothing > 0f)
                Direction = Vector2.Lerp(Direction, m_target, 1f - Mathf.Exp(-Time.unscaledDeltaTime / InputSmoothing));
        }

        Camera Cam => m_canvas && m_canvas.renderMode != RenderMode.ScreenSpaceOverlay ? m_canvas.worldCamera : null;
    }
}
