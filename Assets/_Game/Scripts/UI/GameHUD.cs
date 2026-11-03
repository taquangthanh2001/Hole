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
        [Header("Goal hint: big in the middle first, then fades so it does not cover the play area")]
        [SerializeField] float m_hintIntroSeconds = 4f;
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
        RectTransform m_pause;

        /// <summary>The skull sprite of the kill counter, reused for kill feedback.</summary>
        public Sprite SkullSprite
        {
            get
            {
                var icon = m_killsText ? m_killsText.transform.parent.Find("SkullIcon") : null;
                return icon ? icon.GetComponent<Image>().sprite : null;
            }
        }

        /// <summary>Home button left of the level badge (the badge narrows to make room). Built once, at runtime.</summary>
        public void AddHomeButton(System.Action onClick)
        {
            var badge = (RectTransform)m_levelText.transform.parent;
            badge.anchoredPosition = new Vector2(-305f, badge.anchoredPosition.y);
            badge.sizeDelta = new Vector2(185f, badge.sizeDelta.y);
            m_levelText.rectTransform.sizeDelta = new Vector2(175f, m_levelText.rectTransform.sizeDelta.y);
            UIKit.Button("HomeButton", badge.parent, GameArt.I.Home, "", new Vector2(0.5f, 0.5f), new Vector2(-462f, badge.anchoredPosition.y), new Vector2(88f, 88f), 0, onClick);
        }

        /// <summary>Pause popup over the match: keep playing, or leave to Home (the match is lost).</summary>
        public void ShowPause(System.Action resume, System.Action home)
        {
            HidePause();
            var art = GameArt.I;
            m_pause = UIKit.Stretch("Pause", transform);
            var dim = m_pause.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.12f, 0.78f);
            var panel = UIKit.Image("Panel", m_pause, art.Panel, new Color(0.2f, 0.15f, 0.42f, 1f), new Vector2(0, 40), new Vector2(780, 660), true).rectTransform;
            UIKit.Text("Title", panel, "PAUSED", 80, new Color(1f, 0.85f, 0.25f), new Vector2(0, 230), new Vector2(700, 100), 0.3f);
            UIKit.Text("Info", panel, "Leaving now ends this match.", 34, new Color(0.8f, 0.9f, 1f), new Vector2(0, 140), new Vector2(700, 50), 0.2f);
            UIKit.Button("PauseResume", panel, art.ButtonGreen, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(480, 140), 60, resume);
            UIKit.Button("PauseHome", panel, art.ButtonRed, "HOME", new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(480, 140), 60, home);
        }

        public void HidePause()
        {
            if (m_pause) Destroy(m_pause.gameObject);
            m_pause = null;
        }

        public void Begin(string levelName, int goal, string goalHint = null)
        {
            m_levelText.text = levelName.ToUpperInvariant();
            // The bar already reads "score/goal": the old SCORE caption only collided with it.
            var scoreLabel = m_scoreFill ? m_scoreFill.transform.parent.parent.Find("ScoreLabel") : null;
            if (scoreLabel) scoreLabel.gameObject.SetActive(false);
            m_displayScore = 0;
            m_matchSeconds = 1f;
            SetScore(0, goal, true);
            m_killsText.text = "0";
            m_streakText.gameObject.SetActive(false);
            m_subStreakText.gameObject.SetActive(false);
            m_bannerText.gameObject.SetActive(false);
            m_respawnText.gameObject.SetActive(false);
            if (m_skullRow) m_skullRow.gameObject.SetActive(false);
            ClearBoosts();
            SetEatGoals(null);
            ShowGoalHint(goalHint ?? $"<color=#7CFF4F>Eat everything</color> until you get <color=#7CFF4F>{goal} points</color>!");
        }

        /// <summary>Goal reminder: shown big for a few seconds, then fades out (the score bar keeps showing the goal).</summary>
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
            // Fly up into the score bar while fading: the bar itself shows the goal from then on.
            const float move = 0.45f;
            for (float t = 0; t < move; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / move);
                rt.anchoredPosition = Vector2.Lerp(intro, m_hintDocked + Vector2.up * 120f, k);
                rt.localScale = Vector3.one * Mathf.Lerp(m_hintIntroScale, 0.5f, k);
                m_hint.alpha = 1f - k;
                yield return null;
            }
            m_hint.gameObject.SetActive(false);
            rt.anchoredPosition = m_hintDocked;
            rt.localScale = Vector3.one;
        }

        public void SetTime(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0, seconds));
            m_matchSeconds = Mathf.Max(m_matchSeconds, seconds);
            m_timerText.text = $"{s / 60:00}:{s % 60:00}";
            var c = s <= 10 ? new Color(1f, 0.35f, 0.3f) : Color.white;
            m_timerText.color = c;
            // Last 10 seconds: the timer throbs once per second.
            float beat = s <= 10 && seconds > 0f ? Mathf.Pow(Mathf.Repeat(seconds, 1f), 4f) : 0f;
            m_timerText.transform.localScale = Vector3.one * (1f + beat * 0.3f);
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
            SetProgress(m_displayScore / Mathf.Max(1, goal), $"{Mathf.RoundToInt(m_displayScore)}/{goal}");
        }

        /// <summary>Battle mode: the bar shows the player's score against the leader (or the runner-up when leading).</summary>
        public void SetBattle(int rank, int score, int rivalScore)
        {
            m_displayScore = Mathf.Lerp(m_displayScore, score, Time.deltaTime * 8f);
            float progress = rank == 1 ? 1f : m_displayScore / Mathf.Max(1f, rivalScore);
            string color = rank == 1 ? "#FFD84A" : "#FFFFFF";
            SetProgress(progress, $"<color={color}>#{rank}</color>  {Mathf.RoundToInt(m_displayScore)}");
        }

        public void SetProgress(float progress, string text)
        {
            progress = Mathf.Clamp01(progress);
            m_scoreFill.rectTransform.anchorMax = new Vector2(progress, 1f);
            m_scoreFill.rectTransform.offsetMax = new Vector2(-5f, -5f);
            m_scoreFill.gameObject.SetActive(progress > 0.005f);
            if (m_scoreReflection)
            {
                m_scoreReflection.gameObject.SetActive(progress > 0.02f);
                m_scoreReflection.anchorMax = new Vector2(progress, 1f);
                m_scoreReflection.offsetMax = new Vector2(-7f, -7f);
            }
            m_scoreText.text = text;
        }

        // ---------------------------------------------------------------- eat-by-type goals (original game's goal row)

        class GoalSlot { public RectTransform Root; public Image Icon, Check; public TMP_Text Count; public int Shown = -1; public float Pop; }
        readonly List<GoalSlot> m_goalSlots = new List<GoalSlot>();
        RectTransform m_goalRow;
        const float GoalSlotWidth = 150f;

        /// <summary>One icon + "count/target" per goal under the score bar (null or empty hides the row).</summary>
        public void SetEatGoals(List<EatGoal> goals)
        {
            if (!m_goalRow)
            {
                m_goalRow = UIKit.Rect("EatGoals", transform, new Vector2(0.5f, 1f), new Vector2(0f, -275f), new Vector2(600f, 150f));
                m_goalRow.pivot = new Vector2(0.5f, 1f);
            }
            int n = goals?.Count ?? 0;
            m_goalRow.gameObject.SetActive(n > 0);
            while (m_goalSlots.Count < n)
            {
                var root = UIKit.Rect("Goal", m_goalRow, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(GoalSlotWidth - 10f, 150f));
                UIKit.Image("Bg", root, GameArt.I.Circle, new Color(0.1f, 0.07f, 0.22f, 0.8f), new Vector2(0f, 20f), new Vector2(104f, 104f));
                var icon = UIKit.Image("Icon", root, null, Color.white, new Vector2(0f, 20f), new Vector2(96f, 96f));
                var check = UIKit.Image("Check", root, GameArt.I.Check, Color.white, new Vector2(38f, -16f), new Vector2(48f, 48f));
                var count = UIKit.Text("Count", root, "", 34f, Color.white, new Vector2(0f, -50f), new Vector2(GoalSlotWidth, 44f));
                m_goalSlots.Add(new GoalSlot { Root = root, Icon = icon, Check = check, Count = count });
            }
            for (int i = 0; i < m_goalSlots.Count; i++)
            {
                var s = m_goalSlots[i];
                bool on = i < n;
                s.Root.gameObject.SetActive(on);
                if (!on) continue;
                s.Root.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * GoalSlotWidth, -75f);
                s.Icon.sprite = goals[i].Icon;
                s.Icon.enabled = goals[i].Icon;
                s.Shown = -1;
            }
            UpdateEatGoals(goals);
        }

        public void UpdateEatGoals(List<EatGoal> goals)
        {
            if (goals == null) return;
            for (int i = 0; i < goals.Count && i < m_goalSlots.Count; i++)
            {
                var g = goals[i];
                var s = m_goalSlots[i];
                int count = Mathf.Min(g.Count, g.Target);
                if (count != s.Shown)
                {
                    // Pop on every new item (not on the first fill).
                    if (s.Shown >= 0) s.Pop = 1f;
                    s.Shown = count;
                    s.Count.text = $"{count}/{g.Target}";
                    s.Count.color = g.Done ? new Color(0.5f, 1f, 0.3f) : Color.white;
                    s.Check.gameObject.SetActive(g.Done);
                }
                s.Pop = Mathf.Max(0f, s.Pop - Time.deltaTime * 4f);
                s.Root.localScale = Vector3.one * (1f + 0.18f * s.Pop);
            }
        }

        // ---------------------------------------------------------------- active boosts (icons with a draining ring)

        class BoostIcon { public GameObject Root; public Image Ring; }
        readonly Dictionary<PowerType, BoostIcon> m_boosts = new Dictionary<PowerType, BoostIcon>();
        RectTransform m_boostRow;

        public void SetBoost(PowerType type, float remaining01)
        {
            if (!m_boosts.TryGetValue(type, out var b))
            {
                if (!m_boostRow)
                {
                    m_boostRow = UIKit.Rect("Boosts", transform, new Vector2(0f, 1f), new Vector2(70f, -300f), new Vector2(100f, 100f));
                    m_boostRow.pivot = new Vector2(0.5f, 1f);
                }
                var root = UIKit.Rect(type.ToString(), m_boostRow, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(92f, 92f));
                UIKit.Image("Bg", root, GameArt.I.Circle, new Color(0.1f, 0.07f, 0.22f, 0.85f), Vector2.zero, new Vector2(92f, 92f));
                var ring = UIKit.Image("Ring", root, GameArt.I.Circle, PowerUps.TypeColors[(int)type], Vector2.zero, new Vector2(92f, 92f));
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                UIKit.Image("Inner", root, GameArt.I.Circle, new Color(0.1f, 0.07f, 0.22f, 1f), Vector2.zero, new Vector2(74f, 74f));
                UIKit.Image("Icon", root, PowerUps.IconFor(type), Color.white, Vector2.zero, new Vector2(56f, 56f));
                b = new BoostIcon { Root = root.gameObject, Ring = ring };
                m_boosts[type] = b;
            }
            bool on = remaining01 > 0f;
            b.Root.SetActive(on);
            if (!on) return;
            b.Ring.fillAmount = remaining01;
            // Stack the active icons vertically.
            float y = 0f;
            foreach (var kv in m_boosts)
            {
                if (!kv.Value.Root.activeSelf) continue;
                ((RectTransform)kv.Value.Root.transform).anchoredPosition = new Vector2(0f, -y - 46f);
                y += 100f;
            }
        }

        void ClearBoosts()
        {
            foreach (var kv in m_boosts) kv.Value.Root.SetActive(false);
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
            StopBanner();
            if (m_skullRow) m_skullRow.gameObject.SetActive(false);
            if (m_streakRoutine != null) StopCoroutine(m_streakRoutine);
            m_streakRoutine = StartCoroutine(PopRoutine(m_streakText, main, m_subStreakText, sub, 1.4f));
        }

        /// <summary>Kill announcement with one skull per kill under it (reference video 132s-252s).</summary>
        public void ShowKillStreak(string main, int kills)
        {
            if (m_streakRoutine != null) StopCoroutine(m_streakRoutine);
            StopBanner();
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

        /// <summary>Only one centre message at a time: a banner replaces a running streak and vice versa.</summary>
        public void ShowBanner(string text, float duration = 1.6f)
        {
            if (m_streakRoutine != null) StopCoroutine(m_streakRoutine);
            m_streakText.gameObject.SetActive(false);
            m_subStreakText.gameObject.SetActive(false);
            if (m_skullRow) m_skullRow.gameObject.SetActive(false);
            if (m_bannerRoutine != null) StopCoroutine(m_bannerRoutine);
            m_bannerRoutine = StartCoroutine(PopRoutine(m_bannerText, text, null, null, duration));
        }

        void StopBanner()
        {
            if (m_bannerRoutine != null) StopCoroutine(m_bannerRoutine);
            m_bannerText.gameObject.SetActive(false);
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
