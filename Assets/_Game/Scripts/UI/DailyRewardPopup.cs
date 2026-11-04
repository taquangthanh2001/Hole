using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>Daily reward popup (in the scene under Home): day line, spinning rays behind the gift, amount, CLAIM.</summary>
    public class DailyRewardPopup : MonoBehaviour
    {
        [SerializeField] TMP_Text m_day;
        [SerializeField] TMP_Text m_amount;
        [SerializeField] Button m_claim;
        [SerializeField] RectTransform m_rays;
        [SerializeField] RectTransform m_gift;

        float m_openedAt;

        void Awake() => m_claim.onClick.AddListener(Claim);

        public void Open(int reward, int day)
        {
            GameAnalytics.Screen("daily_reward");
            m_day.text = $"Day {day + 1}  -  come back tomorrow for more!";
            m_amount.text = "+" + reward;
            m_openedAt = Time.unscaledTime;
            gameObject.SetActive(true);
        }

        void Claim()
        {
            Meta.ClaimDaily();
            AudioManager.Instance?.Coin();
            Haptics.Play(Haptics.Strength.Heavy);
            gameObject.SetActive(false);
        }

        void Update()
        {
            float t = Time.unscaledTime - m_openedAt;
            if (m_rays) m_rays.localRotation = Quaternion.Euler(0, 0, -t * 30f);
            if (m_gift)
            {
                float pop = t < 0.35f ? Mathf.Lerp(0.2f, 1.1f, t / 0.35f) : 1f + Mathf.Sin(t * 3f) * 0.04f;
                m_gift.localScale = Vector3.one * pop;
                m_gift.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6f) * 4f);
            }
        }
    }
}
