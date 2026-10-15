using System.Collections;
using System.Collections.Generic;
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
        [SerializeField] RectTransform m_scoreReflection;
        [Header("Goal hint (reference video: big in the middle first, then docked under the score bar)")]
        [SerializeField] float m_hintIntroSeconds = 8f;
        [SerializeField] float m_hintIntroDrop = 330f;
        [SerializeField] float m_hintIntroScale = 1.05f;
        [Header("Kill streak skull row")]
        [SerializeField] int m_maxSkulls = 12;
        [SerializeField] float m_skullSize = 40f;

        float m_displayScore;
        float m_matchSeconds = 1f;
        Coroutine m_streakRoutine, m_bannerRoutine, m_hintRoutine;
        Vector2 m_hintDocked;
        bool m_hintDockedKnown;
        RectTransform m_skullRow;
        CanvasGroup m_skullGroup;
        readonly List<Image> m_skulls = new List<Image>();

        /// <summary>The skull sprite of the kill counter, reused for kill feedback.</summary>
        public Sprite SkullSprite
        {
            get
            {
                var icon = m_killsText ? m_killsText.transform.parent.Find("SkullIcon") : null;
                return icon ? icon.GetComponent<Image>().sprite : null;
            }
        }

        public void Begin(string levelName, int goal)
        {
            m_levelText.text = levelName.ToUpperInvariant();
            m_displayScore = 0;
            m_matchSeconds = 1f;
            SetScore(0, goal, true);
            m_killsText.text = "0";
            m_streakText.gameObject.SetActive(false);
            m_subStreakText.gameObject.SetActive(false);
            m_bannerText.gameObject.SetActive(false);
            m_respawnText.gameObject.SetActive(false);
            if (m_skullRow) m_skullRow.gameObject.SetActive(false);
            ShowGoalHint($"<color=#7CFF4F>Eat everything</color> until you get <color=#7CFF4F>{goal} points</color>!");
        }

        /// <summary>Goal reminder: shown big for a few seconds, then stays docked under the score bar all match.</summary>
        public void ShowGoalHint(string text)
        {
            m_hintText.text = text;
            if (m_hintRoutine != null) StopCoroutine(m_hintRoutine);
            m_hintRoutine = StartCoroutine(GoalHintRoutine());
        }

        IEnumerator GoalHintRoutine()
        {
            var rt = (RectTransform)m_hint.transform;
            if (!m_hintDockedKnown) { m_hintDocked = rt.anchoredPosition; m_hintDockedKnown = true; }
            var intro = m_hintDocked + Vector2.down * m_hintIntroDrop;
            m_hint.gameObject.SetActive(true);
            m_hint.alpha = 1f;
            rt.anchoredPosition = intro;
            rt.localScale = Vector3.one * m_hintIntroScale;
            yield return new WaitForSeconds(m_hintIntroSeconds);
            const float move = 0.35f;
            for (float t = 0; t < move; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / move);
                rt.anchoredPosition = Vector2.Lerp(intro, m_hintDocked, k);
                rt.localScale = Vector3.one * Mathf.Lerp(m_hintIntroScale, 0.85f, k);
                yield return null;
            }
            rt.anchoredPosition = m_hintDocked;
            rt.localScale = Vector3.one * 0.85f;
        }

        public void SetTime(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0, seconds));
            m_matchSeconds = Mathf.Max(m_matchSeconds, seconds);
            m_timerText.text = $"{s / 60:00}:{s % 60:00}";
            var c = s <= 10 ? new Color(1f, 0.35f, 0.3f) : Color.white;
            m_timerText.color = c;
            if (m_timerIcon)
            {
                m_timerIcon.color = s <= 10 ? c : new Color(0.3f, 0.95f, 0.15f);
                m_timerIcon.fillAmount = Mathf.Clamp01(seconds / m_matchSeconds);
            }
        }

        public void SetTimeText(string text)
        {
            m_timerText.text = text;
            m_timerText.color = Color.white;
        }

        public void SetKills(int kills) => m_killsText.text = kills.ToString();

        public void SetScore(int score, int goal, bool instant = false)
        {
            m_displayScore = instant ? score : Mathf.Lerp(m_displayScore, score, Time.deltaTime * 8f);
            if (Mathf.Abs(m_displayScore - score) < 0.5f) m_displayScore = score;
            float progress = Mathf.Clamp01(m_displayScore / Mathf.Max(1, goal));
            m_scoreFill.rectTransform.anchorMax = new Vector2(progress, 1f);
            m_scoreFill.rectTransform.offsetMax = new Vector2(-5f, -5f);
            m_scoreFill.gameObject.SetActive(progress > 0.005f);
            if (m_scoreReflection)
            {
                m_scoreReflection.gameObject.SetActive(progress > 0.02f);
                m_scoreReflection.anchorMax = new Vector2(progress, 1f);
                m_scoreReflection.offsetMax = new Vector2(-7f, -7f);
            }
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
            if (m_skullRow) m_skullRow.gameObject.SetActive(false);
            if (m_streakRoutine != null) StopCoroutine(m_streakRoutine);
            m_streakRoutine = StartCoroutine(PopRoutine(m_streakText, main, m_subStreakText, sub, 1.4f));
        }

        /// <summary>Kill announcement with one skull per kill under it (reference video 132s-252s).</summary>
        public void ShowKillStreak(string main, int kills)
        {
            if (m_streakRoutine != null) StopCoroutine(m_streakRoutine);
            m_subStreakText.gameObject.SetActive(false);
            BuildSkullRow(Mathf.Clamp(kills, 1, m_maxSkulls));
            m_streakRoutine = StartCoroutine(SkullStreakRoutine(main));
        }

        IEnumerator SkullStreakRoutine(string main)
        {
            m_skullRow.gameObject.SetActive(true);
            var pop = PopRoutine(m_streakText, main, null, null, 1.6f);
            while (pop.MoveNext())
            {
                m_skullGroup.alpha = m_streakText.alpha;
                yield return pop.Current;
            }
            m_skullRow.gameObject.SetActive(false);
        }

        void BuildSkullRow(int count)
        {
            if (!m_skullRow)
            {
                var go = new GameObject("SkullRow", typeof(RectTransform), typeof(CanvasGroup));
                m_skullRow = (RectTransform)go.transform;
                m_skullRow.SetParent(m_subStreakText.transform.parent, false);
                var sub = (RectTransform)m_subStreakText.transform;
                m_skullRow.anchorMin = sub.anchorMin;
                m_skullRow.anchorMax = sub.anchorMax;
                m_skullRow.pivot = sub.pivot;
                m_skullRow.anchoredPosition = sub.anchoredPosition + Vector2.up * 10f;
                m_skullRow.sizeDelta = sub.sizeDelta;
                m_skullGroup = go.GetComponent<CanvasGroup>();
                m_skullGroup.blocksRaycasts = false;
            }
            var sprite = SkullSprite;
            while (m_skulls.Count < count)
            {
                var img = new GameObject("Skull", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(m_skullRow, false);
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = Vector2.one * m_skullSize;
                m_skulls.Add(img);
            }
            float spacing = m_skullSize * 1.1f;
            for (int i = 0; i < m_skulls.Count; i++)
            {
                bool on = i < count;
                m_skulls[i].gameObject.SetActive(on);
                if (on) m_skulls[i].rectTransform.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * spacing, 0f);
            }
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
