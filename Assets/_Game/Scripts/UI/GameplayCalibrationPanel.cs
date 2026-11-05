#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Live tuning of joystick, movement and camera while playing, without a rebuild (Editor and development builds).
    /// F2 or the small TUNE button shows it. Changes last until Play stops; Print writes the values to the console.
    /// </summary>
    public class GameplayCalibrationPanel : MonoBehaviour
    {
        MobileJoystick m_stick;
        HoleMovementController m_move;
        HoleCameraController m_cam;
        bool m_open;
        Vector2 m_scroll;
        GUIStyle m_label;

        public static GameplayCalibrationPanel Create(GameObject host, MobileJoystick stick, HoleMovementController move, HoleCameraController cam)
        {
            var panel = host.AddComponent<GameplayCalibrationPanel>();
            panel.m_stick = stick;
            panel.m_move = move;
            panel.m_cam = cam;
            return panel;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F2)) m_open = !m_open;
        }

        float Row(string name, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{name}  {value:0.###}", m_label, GUILayout.Width(Screen.width * 0.42f));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return value;
        }

        void OnGUI()
        {
            float u = Screen.height / 1000f;
            m_label ??= new GUIStyle(GUI.skin.label);
            m_label.fontSize = Mathf.RoundToInt(13 * u);
            if (GUI.Button(new Rect(Screen.width - 62 * u, Screen.height * 0.22f, 58 * u, 24 * u), m_open ? "CLOSE" : "TUNE")) m_open = !m_open;
            if (!m_open) return;

            GUILayout.BeginArea(new Rect(4 * u, Screen.height * 0.26f, Screen.width - 8 * u, Screen.height * 0.5f), GUI.skin.box);
            m_scroll = GUILayout.BeginScrollView(m_scroll);
            GUILayout.Label("JOYSTICK", m_label);
            GUILayout.BeginHorizontal();
            foreach (JoystickMode mode in System.Enum.GetValues(typeof(JoystickMode)))
                if (GUILayout.Toggle(m_stick.Mode == mode, mode.ToString())) m_stick.Mode = mode;
            m_stick.Analog = GUILayout.Toggle(m_stick.Analog, "Analog");
            GUILayout.EndHorizontal();
            m_stick.Radius = Row("Radius", m_stick.Radius, 60f, 260f);
            m_stick.DeadZone = Row("Dead zone", m_stick.DeadZone, 0f, 0.5f);
            m_stick.HandleSensitivity = Row("Handle sensitivity", m_stick.HandleSensitivity, 0.5f, 2f);
            m_stick.InputSmoothing = Row("Input smoothing", m_stick.InputSmoothing, 0f, 0.3f);

            GUILayout.Label("MOVEMENT", m_label);
            m_move.SpeedScale = Row("Speed scale", m_move.SpeedScale, 0.3f, 1.5f);
            m_move.AccelerationTime = Row("Acceleration s", m_move.AccelerationTime, 0f, 0.5f);
            m_move.DecelerationTime = Row("Deceleration s", m_move.DecelerationTime, 0f, 0.5f);
            m_move.TurnTime = Row("Turn s", m_move.TurnTime, 0f, 0.5f);

            GUILayout.Label("CAMERA", m_label);
            m_cam.Pitch = Row("Pitch", m_cam.Pitch, 25f, 89f);
            m_cam.Yaw = Row("Yaw", m_cam.Yaw, -180f, 180f);
            m_cam.FieldOfView = Row("Field of view", m_cam.FieldOfView, 20f, 100f);
            m_cam.BaseDistance = Row("Base distance", m_cam.BaseDistance, 2f, 60f);
            m_cam.DistancePerRadius = Row("Distance per radius", m_cam.DistancePerRadius, 0f, 30f);
            m_cam.ZoomWithSize = GUILayout.Toggle(m_cam.ZoomWithSize, "Zoom with size");
            m_cam.FollowDamping = Row("Follow damping s", m_cam.FollowDamping, 0f, 0.6f);
            m_cam.DeadZone = new Vector2(Row("Dead zone X", m_cam.DeadZone.x, 0f, 0.4f), Row("Dead zone Y", m_cam.DeadZone.y, 0f, 0.4f));
            m_cam.ScreenTarget = new Vector2(Row("Target X", m_cam.ScreenTarget.x, 0.2f, 0.8f), Row("Target Y", m_cam.ScreenTarget.y, 0.2f, 0.8f));
            m_cam.LeadSeconds = Row("Look ahead s", m_cam.LeadSeconds, 0f, 1f);
            m_cam.LeadSharpness = Row("Look ahead sharpness", m_cam.LeadSharpness, 0.5f, 12f);
            if (GUILayout.Button("Print values to the console")) Print();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void Print()
        {
            Debug.Log($"[Calibration] stick mode={m_stick.Mode} radius={m_stick.Radius:0.#} dead={m_stick.DeadZone:0.###} analog={m_stick.Analog} " +
                      $"move scale={m_move.SpeedScale:0.##} accel={m_move.AccelerationTime:0.###} decel={m_move.DecelerationTime:0.###} turn={m_move.TurnTime:0.###} " +
                      $"cam pitch={m_cam.Pitch:0.#} yaw={m_cam.Yaw:0.#} fov={m_cam.FieldOfView:0.#} base={m_cam.BaseDistance:0.##} perRadius={m_cam.DistancePerRadius:0.##} " +
                      $"damping={m_cam.FollowDamping:0.###} dead={m_cam.DeadZone} target={m_cam.ScreenTarget} lead={m_cam.LeadSeconds:0.##}");
        }
    }
}
#endif
