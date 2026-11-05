#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Live sliders for GameplayVFXProfile plus measured fall times per object class (Editor and development builds).
    /// F4 or the VFX button shows it. In the Editor, changes made to the profile asset stay after Play.
    /// </summary>
    public class GameplayVFXDebugPanel : MonoBehaviour
    {
        public static readonly Dictionary<SwallowClass, List<float>> FallSeconds = new Dictionary<SwallowClass, List<float>>();

        bool m_open;
        Vector2 m_scroll;
        GUIStyle m_label;

        void OnEnable() => SwallowEventDispatcher.SwallowCompleted += Record;
        void OnDisable() => SwallowEventDispatcher.SwallowCompleted -= Record;

        void Record(Edible e, Hole h, float seconds)
        {
            if (!h || !h.IsPlayer) return;
            if (!FallSeconds.TryGetValue(e.SwallowKind, out var list)) FallSeconds[e.SwallowKind] = list = new List<float>();
            list.Add(seconds);
        }

        public static string FallReport()
        {
            var lines = FallSeconds.OrderBy(k => k.Key).Select(k =>
            {
                var s = k.Value.OrderBy(v => v).ToList();
                return $"{k.Key}: n={s.Count} median {s[s.Count / 2]:0.00}s p90 {s[(int)(s.Count * 0.9f)]:0.00}s";
            });
            return string.Join("\n", lines);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F4)) m_open = !m_open;
        }

        float Row(string name, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{name}  {value:0.##}", m_label, GUILayout.Width(Screen.width * 0.42f));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return value;
        }

        void Swallow(string name, SwallowProfile p)
        {
            GUILayout.Label(name, m_label);
            p.TipSeconds = Row("Rim s", p.TipSeconds, 0f, 1f);
            p.Acceleration = Row("Acceleration", p.Acceleration, 2f, 120f);
            p.Centering = Row("Centering", p.Centering, 0f, 15f);
            p.TipSpeed = Row("Tip speed", p.TipSpeed, 0f, 360f);
            p.MaxTipAngle = Row("Max tip", p.MaxTipAngle, 0f, 110f);
        }

        void OnGUI()
        {
            float u = Screen.height / 1000f;
            m_label ??= new GUIStyle(GUI.skin.label);
            m_label.fontSize = Mathf.RoundToInt(13 * u);
            if (GUI.Button(new Rect(Screen.width - 62 * u, Screen.height * 0.22f + 56 * u, 58 * u, 24 * u), m_open ? "CLOSE" : "VFX")) m_open = !m_open;
            if (!m_open) return;
            var p = GameplayVFXProfile.I;
            GUILayout.BeginArea(new Rect(4 * u, Screen.height * 0.26f, Screen.width - 8 * u, Screen.height * 0.5f), GUI.skin.box);
            m_scroll = GUILayout.BeginScrollView(m_scroll);
            GUILayout.Label(FallReport(), m_label);
            GUILayout.Label("INTRO", m_label);
            p.Intro.Enabled = GUILayout.Toggle(p.Intro.Enabled, "Enabled");
            p.Intro.FlySeconds = Row("Fly s", p.Intro.FlySeconds, 0.5f, 6f);
            p.Intro.DistanceScale = Row("Aerial distance", p.Intro.DistanceScale, 1f, 10f);
            p.Intro.PitchOffset = Row("Aerial pitch +", p.Intro.PitchOffset, 0f, 40f);
            Swallow("SMALL", p.Swallow.Small);
            Swallow("MEDIUM", p.Swallow.Medium);
            Swallow("VEHICLE", p.Swallow.Vehicle);
            Swallow("BUILDING", p.Swallow.Building);
            GUILayout.Label("SCORE POPUP", m_label);
            p.Score.LifeSeconds = Row("Life s", p.Score.LifeSeconds, 0.2f, 2f);
            p.Score.PopScale = Row("Pop", p.Score.PopScale, 1f, 2f);
            p.Score.Rise = Row("Rise", p.Score.Rise, 0f, 200f);
            p.Score.FadeShare = Row("Fade share", p.Score.FadeShare, 0f, 1f);
            GUILayout.Label("SIZE UP", m_label);
            p.SizeUp.Punch = Row("Punch", p.SizeUp.Punch, 0f, 0.6f);
            p.SizeUp.PunchRiseSeconds = Row("Rise s", p.SizeUp.PunchRiseSeconds, 0.02f, 0.6f);
            p.SizeUp.PunchSettleSeconds = Row("Settle s", p.SizeUp.PunchSettleSeconds, 0.02f, 0.8f);
            p.SizeUp.GlowSeconds = Row("Glow s", p.SizeUp.GlowSeconds, 0.1f, 1.5f);
            p.SizeUp.TextSeconds = Row("Text s", p.SizeUp.TextSeconds, 0.2f, 2f);
            GUILayout.Label("OCCLUSION", m_label);
            p.Occlusion.Alpha = Row("Alpha", p.Occlusion.Alpha, 0.05f, 1f);
            p.Occlusion.FadeSeconds = Row("Fade s", p.Occlusion.FadeSeconds, 0.02f, 1f);
            p.Occlusion.RestoreSeconds = Row("Restore s", p.Occlusion.RestoreSeconds, 0.02f, 1f);
            GUILayout.Label("FEEDBACK", m_label);
            p.Feedback.CameraShake = GUILayout.Toggle(p.Feedback.CameraShake, "Camera shake");
            p.Feedback.ComboPopup = GUILayout.Toggle(p.Feedback.ComboPopup, "Combo popup");
            p.Feedback.DirectionArrow = GUILayout.Toggle(p.Feedback.DirectionArrow, "Direction arrow");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
#endif
