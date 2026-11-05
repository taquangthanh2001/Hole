using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    public class ResultScreen : MonoBehaviour
    {
        [SerializeField] TMP_Text m_title;
        [SerializeField] TMP_Text m_subtitle;
        [SerializeField] TMP_Text m_reward;
        [SerializeField] GameObject m_rewardRoot;
        [SerializeField] Button m_primary;
        [SerializeField] TMP_Text m_primaryLabel;
        [SerializeField] Button m_home;
        [SerializeField] UIConfetti m_confetti;
        [Header("Stars above the title, coin rays, loss progress bar")]
        [SerializeField] Image[] m_stars = new Image[3];
        [SerializeField] RectTransform m_rays;
        [SerializeField] RectTransform m_progressRoot;
        [SerializeField] RectTransform m_progressFill;
        [SerializeField] TMP_Text m_progressText;

        public event Action OnPrimary;
        public event Action OnHome;

        Coroutine m_routine;

        void Awake()
        {
            m_primary.onClick.AddListener(() => OnPrimary?.Invoke());
            m_home.onClick.AddListener(() => OnHome?.Invoke());
        }

        /// <summary>Show the result. stars: 0 on a loss, 1..3 on a win. goalProgress (0..1, loss only) draws a bar of how close it was.</summary>
        public void Show(bool win, string subtitle, int reward, int stars = 0, string titleOverride = null, float goalProgress = -1f)
        {
            PopupFx.Of(this).Show();
            m_progressRoot.gameObject.SetActive(!win && goalProgress >= 0f);
            SetProgress(0f);
            m_title.text = titleOverride ?? (win ? "Well Done!" : "Time's Up!");
            m_title.color = win ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.45f, 0.4f);
            m_subtitle.text = subtitle;
            m_rewardRoot.SetActive(win && reward > 0);
            if (m_rays) m_rays.gameObject.SetActive(win && reward > 0);
            m_reward.text = "+0";
            m_primaryLabel.text = win ? "NEXT" : "RETRY";
            if (m_confetti)
            {
                if (win) m_confetti.Play();
                else m_confetti.Stop();
            }
            foreach (var s in m_stars) if (s) s.gameObject.SetActive(false);
            if (m_stars[0]) m_stars[0].transform.parent.gameObject.SetActive(win);
            if (m_routine != null) StopCoroutine(m_routine);
            m_routine = StartCoroutine(Reveal(win, reward, stars, goalProgress));
        }

        void SetProgress(float p)
        {
            p = Mathf.Clamp01(p);
            m_progressFill.anchorMax = new Vector2(p, 1f);
            m_progressFill.offsetMax = new Vector2(p > 0.02f ? -8f : 0f, -8f);
            m_progressText.text = Mathf.FloorToInt(p * 100f) + "% of the goal";
        }

        IEnumerator Reveal(bool win, int reward, int stars, float goalProgress)
        {
            m_primary.interactable = m_home.interactable = false;
            yield return Pop(m_title.transform, 0.35f);
            if (!win && goalProgress >= 0f)
            {
                for (float t = 0; t < 0.7f; t += Time.unscaledDeltaTime)
                {
                    SetProgress(goalProgress * Mathf.SmoothStep(0, 1, t / 0.7f));
                    yield return null;
                }
                SetProgress(goalProgress);
            }
            if (win)
            {
                for (int i = 0; i < Mathf.Clamp(stars, 0, 3); i++)
                {
                    yield return new WaitForSecondsRealtime(0.18f);
                    var s = m_stars[i];
                    if (!s) continue;
                    s.gameObject.SetActive(true);
                    AudioManager.Instance?.SizeUp();
                    Haptics.Play(Haptics.Strength.Medium);
                    yield return Pop(s.transform, 0.3f, 2.2f);
                }
                if (reward > 0)
                {
                    // Count the coins up with ticks.
                    const float dur = 0.8f;
                    int shown = -1;
                    for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
                    {
                        int v = Mathf.RoundToInt(Mathf.Lerp(0, reward, Mathf.SmoothStep(0, 1, t / dur)));
                        if (v != shown)
                        {
                            if (v / 10 != shown / 10) AudioManager.Instance?.Coin();
                            shown = v;
                            m_reward.text = "+" + v;
                        }
                        yield return null;
                    }
                    m_reward.text = "+" + reward;
                    Haptics.Play(Haptics.Strength.Light);
                    yield return Pop(m_rewardRoot.transform, 0.25f, 1.2f);
                }
            }
            m_primary.interactable = m_home.interactable = true;
            m_routine = null;
        }

        static IEnumerator Pop(Transform t, float duration, float from = 0.3f)
        {
            var t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < duration)
            {
                float k = (Time.unscaledTime - t0) / duration;
                float s = k < 0.7f ? Mathf.Lerp(from, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f);
                t.localScale = Vector3.one * s;
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        void Update()
        {
            if (m_rays && m_rays.gameObject.activeSelf) m_rays.Rotate(0, 0, -25f * Time.unscaledDeltaTime);
        }

        public void Hide()
        {
            if (m_confetti) m_confetti.Stop();
            // Called behind the level wipe or at start up: nothing to animate.
            PopupFx.Of(this).HideNow();
        }
    }
}
