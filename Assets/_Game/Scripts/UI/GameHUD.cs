using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] TMP_Text m_levelText;
        [SerializeField] TMP_Text m_timerText;
        [SerializeField] TMP_Text m_killsText;
        [SerializeField] Image m_scoreFill;
        [SerializeField] TMP_Text m_scoreText;
        [SerializeField] CanvasGroup m_hint;
        [SerializeField] TMP_Text m_hintText;
        [SerializeField] TMP_Text m_streakText;
        [SerializeField] TMP_Text m_subStreakText;
        [SerializeField] TMP_Text m_bannerText;
        [SerializeField] TMP_Text m_respawnText;
        [SerializeField] Image m_timerIcon;

        float m_displayScore;
        Coroutine m_streakRoutine, m_bannerRoutine, m_hintRoutine;

        public void Begin(string levelName, int goal)
        {
            m_levelText.text = levelName.ToUpperInvariant();
            m_displayScore = 0;
            SetScore(0, goal, true);
            m_killsText.text = "0";
            m_streakText.gameObject.SetActive(false);
            m_subStreakText.gameObject.SetActive(false);
            m_bannerText.gameObject.SetActive(false);
            m_respawnText.gameObject.SetActive(false);
            ShowHint($"<color=#7CFF4F>Eat everything</color> until you get <color=#7CFF4F>{goal} points</color>!", 5f);
        }

        public void SetTime(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0, seconds));
            m_timerText.text = $"{s / 60:00}:{s % 60:00}";
            var c = s <= 10 ? new Color(1f, 0.35f, 0.3f) : Color.white;
            m_timerText.color = c;
            if (m_timerIcon) m_timerIcon.color = s <= 10 ? c : new Color(0.3f, 0.9f, 0.3f);
        }

        public void SetKills(int kills) => m_killsText.text = kills.ToString();

        public void SetScore(int score, int goal, bool instant = false)
        {
            m_displayScore = instant ? score : Mathf.Lerp(m_displayScore, score, Time.deltaTime * 8f);
            if (Mathf.Abs(m_displayScore - score) < 0.5f) m_displayScore = score;
            m_scoreFill.fillAmount = Mathf.Clamp01(m_displayScore / Mathf.Max(1, goal));
            m_scoreText.text = $"{Mathf.RoundToInt(m_displayScore)}/{goal}";
        }

        public void ShowHint(string text, float duration)
        {
            m_hintText.text = text;
            if (m_hintRoutine != null) StopCoroutine(m_hintRoutine);
            m_hintRoutine = StartCoroutine(HintRoutine(duration));
        }

        IEnumerator HintRoutine(float duration)
        {
            m_hint.gameObject.SetActive(true);
            m_hint.alpha = 1;
            yield return new WaitForSeconds(duration);
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                m_hint.alpha = 1 - t / 0.5f;
                yield return null;
            }
            m_hint.gameObject.SetActive(false);
        }

        public void ShowStreak(string main, string sub)
        {
            if (m_streakRoutine != null) StopCoroutine(m_streakRoutine);
            m_streakRoutine = StartCoroutine(PopRoutine(m_streakText, main, m_subStreakText, sub, 1.4f));
        }

        public void ShowBanner(string text, float duration = 1.6f)
        {
            if (m_bannerRoutine != null) StopCoroutine(m_bannerRoutine);
            m_bannerRoutine = StartCoroutine(PopRoutine(m_bannerText, text, null, null, duration));
        }

        public void SetRespawn(string text)
        {
            m_respawnText.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (!string.IsNullOrEmpty(text)) m_respawnText.text = text;
        }

        static IEnumerator PopRoutine(TMP_Text main, string mainText, TMP_Text sub, string subText, float duration)
        {
            main.text = mainText;
            main.gameObject.SetActive(true);
            if (sub)
            {
                sub.gameObject.SetActive(!string.IsNullOrEmpty(subText));
                sub.text = subText ?? "";
            }
            var t0 = Time.time;
            while (Time.time - t0 < duration)
            {
                float t = (Time.time - t0) / duration;
                float s = t < 0.12f ? Mathf.Lerp(0.4f, 1.15f, t / 0.12f) : t < 0.22f ? Mathf.Lerp(1.15f, 1f, (t - 0.12f) / 0.1f) : 1f;
                float a = t > 0.8f ? 1f - (t - 0.8f) / 0.2f : 1f;
                main.transform.localScale = Vector3.one * s;
                main.alpha = a;
                if (sub) sub.alpha = a;
                yield return null;
            }
            main.gameObject.SetActive(false);
            if (sub) sub.gameObject.SetActive(false);
        }
    }
}
