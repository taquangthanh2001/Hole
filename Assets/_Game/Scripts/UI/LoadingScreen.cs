using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// First scene of the build. The UI lives in the scene (Loading.unity, edit it there); SDKs start from
    /// SdkBootstrap on the same object. The Game scene loads underneath at once; this screen survives the switch
    /// and stays on top for at least the set time and until the Game scene has Home ready, so the player never sees
    /// the Game scene's own loading overlay.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] float m_duration = 15f;
        [SerializeField] string m_nextScene = "Game";
        [Header("UI (in the scene)")]
        [SerializeField] CanvasGroup m_group;
        [SerializeField] Slider m_slider;
        [SerializeField] TMP_Text m_percent;
        [SerializeField] TMP_Text m_tip;
        [SerializeField] float m_tipSeconds = 3.5f;
        [SerializeField] string[] m_tips =
        {
            "Eat small things first to grow bigger!",
            "Bigger holes can swallow other holes.",
            "Stay away from holes bigger than you!",
            "Grab power-ups for speed and a magnet.",
            "Finish the goal early for 3 stars.",
        };

        static bool s_loadLogged;

        void Awake()
        {
            Application.targetFrameRate = 60;
            DontDestroyOnLoad(gameObject);
            SetProgress(0f);
        }

        IEnumerator Start()
        {
            // Switch at once: the Game scene loads its first map behind this screen during the wait.
            SceneManager.LoadSceneAsync(m_nextScene);
            float t = 0f, shown = 0f, nextTip = 0f;
            int tip = m_tips.Length > 0 ? Random.Range(0, m_tips.Length) : 0;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                // Never ahead of the real load: the bar waits near the end until Home is ready.
                bool ready = GameManager.Instance && GameManager.Instance.IsReady;
                float target = Mathf.Min(t / Mathf.Max(0.1f, m_duration), ready ? 1f : 0.95f);
                shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 0.5f);
                SetProgress(shown);
                if (m_tip && m_tips.Length > 0 && t >= nextTip)
                {
                    nextTip = t + m_tipSeconds;
                    m_tip.text = m_tips[tip++ % m_tips.Length];
                }
                if (ready && !s_loadLogged)
                {
                    s_loadLogged = true;
                    bool first = PlayerPrefs.GetInt("hole.analytics.launched", 0) == 0;
                    PlayerPrefs.SetInt("hole.analytics.launched", 1);
                    GameAnalytics.AppLoaded(Time.realtimeSinceStartup, first);
                }
                if (t >= m_duration && ready && shown >= 0.999f) break;
                yield return null;
            }
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.3f)
            {
                if (m_group) m_group.alpha = a;
                yield return null;
            }
            Destroy(gameObject);
        }

        void SetProgress(float p)
        {
            if (m_slider) m_slider.value = p;
            if (m_percent) m_percent.text = Mathf.FloorToInt(p * 100f) + "%";
        }
    }
}
