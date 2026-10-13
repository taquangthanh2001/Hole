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

        public event Action OnPrimary;
        public event Action OnHome;

        void Awake()
        {
            m_primary.onClick.AddListener(() => OnPrimary?.Invoke());
            m_home.onClick.AddListener(() => OnHome?.Invoke());
        }

        public void Show(bool win, string subtitle, int reward)
        {
            gameObject.SetActive(true);
            m_title.text = win ? "Well Done!" : "Time's Up!";
            m_title.color = win ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.45f, 0.4f);
            m_subtitle.text = subtitle;
            m_rewardRoot.SetActive(win && reward > 0);
            m_reward.text = "+" + reward;
            m_primaryLabel.text = win ? "NEXT" : "RETRY";
            if (m_confetti)
            {
                if (win) m_confetti.Play();
                else m_confetti.Stop();
            }
            StartCoroutine(PopIn());
        }

        IEnumerator PopIn()
        {
            var t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 0.35f)
            {
                float t = (Time.unscaledTime - t0) / 0.35f;
                float s = t < 0.7f ? Mathf.Lerp(0.3f, 1.12f, t / 0.7f) : Mathf.Lerp(1.12f, 1f, (t - 0.7f) / 0.3f);
                m_title.transform.localScale = Vector3.one * s;
                yield return null;
            }
            m_title.transform.localScale = Vector3.one;
        }

        public void Hide()
        {
            if (m_confetti) m_confetti.Stop();
            gameObject.SetActive(false);
        }
    }
}
