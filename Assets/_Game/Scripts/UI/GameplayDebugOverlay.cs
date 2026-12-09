#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace HoleGame
{
    /// <summary>Joystick, hole and camera numbers on screen (Editor and development builds). F3 shows it.</summary>
    public class GameplayDebugOverlay : MonoBehaviour
    {
        MobileJoystick m_stick;
        HoleCameraController m_cam;
        Camera m_camera;
        bool m_open;
        GUIStyle m_style;

        public static GameplayDebugOverlay Create(GameObject host, MobileJoystick stick, HoleCameraController cam)
        {
            var overlay = host.AddComponent<GameplayDebugOverlay>();
            overlay.m_stick = stick;
            overlay.m_cam = cam;
            overlay.m_camera = cam.GetComponent<Camera>();
            return overlay;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3)) m_open = !m_open;
        }

        void OnGUI()
        {
            float u = Screen.height / 1000f;
            if (GUI.Button(new Rect(Screen.width - 62 * u, Screen.height * 0.22f + 28 * u, 58 * u, 24 * u), m_open ? "HIDE" : "DEBUG")) m_open = !m_open;
            // Test button: straight to the next level (unlocked on the way), back to level 1 after the last.
            var gm = GameManager.Instance;
            if (gm && GUI.Button(new Rect(Screen.width - 62 * u, Screen.height * 0.22f + 84 * u, 58 * u, 24 * u), "NEXT LV")) gm.DebugNextLevel();
            // Test button: one size up at once, to try a big hole in a dense spot (performance tests).
            if (gm && m_cam.Target && GUI.Button(new Rect(Screen.width - 62 * u, Screen.height * 0.22f + 112 * u, 58 * u, 24 * u), "SIZE+"))
                m_cam.Target.ForceLevel(m_cam.Target.SizeLevel + 1);
            // Test button: play this level again from the start.
            if (gm && GUI.Button(new Rect(Screen.width - 62 * u, Screen.height * 0.22f + 140 * u, 58 * u, 24 * u), "RESET")) gm.DebugRestartLevel();
            // Test button: the player's hole plays itself (bot), kept on for the next levels; for repeatable FPS runs.
            if (gm && GUI.Button(new Rect(Screen.width - 62 * u, Screen.height * 0.22f + 168 * u, 58 * u, 24 * u), GameManager.DebugAutopilot ? "AUTO ON" : "AUTO"))
            {
                GameManager.DebugAutopilot = !GameManager.DebugAutopilot;
                gm.DebugSetAutopilot(GameManager.DebugAutopilot);
            }
            if (!m_open) return;
            var hole = m_cam.Target;
            if (!hole) return;
            m_style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
            m_style.fontSize = Mathf.RoundToInt(13 * u);
            var view = m_camera.WorldToViewportPoint(hole.Position);
            var error = m_cam.TrackingError;
            string text =
                $"stick raw {m_stick.RawVector:F2}  |{m_stick.RawVector.magnitude:F2}|\n" +
                $"stick out {m_stick.Direction:F2}  held {m_stick.Held}  {m_stick.Mode}\n" +
                $"hole speed {hole.Velocity.magnitude:F2} m/s  top {hole.MoveSpeed:F2}\n" +
                $"hole pos {hole.Position:F1}  size {hole.SizeLevel}  r {hole.Radius:F2}\n" +
                $"hole on screen {view.x:F3}, {view.y:F3}\n" +
                $"camera pos {m_camera.transform.position:F1}\n" +
                $"tracking error {error.magnitude:F2} m\n" +
                $"pitch {m_cam.Pitch:F1}  yaw {m_cam.Yaw:F1}  fov {m_camera.fieldOfView:F1}";
            GUI.Box(new Rect(4 * u, Screen.height * 0.5f, Screen.width * 0.72f, 150 * u), text, m_style);
        }
    }
}
#endif
