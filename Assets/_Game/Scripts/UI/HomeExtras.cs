using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Additions to the Home screen, all scene objects (Tools/Hole Game/Build UI In Scene): SHOP and SETTINGS buttons,
    /// the settings popup and the daily reward popup under Home, the shop under the Canvas.
    /// </summary>
    public class HomeExtras : MonoBehaviour
    {
        /// <summary>Shop button on Home (turn off to hide the shop).</summary>
        public static bool ShopEnabled = true;

        [SerializeField] Button m_shopButton;
        [SerializeField] ShopScreen m_shop;
        [SerializeField] Button m_settingsButton;
        [SerializeField] SettingsPopup m_settings;
        [SerializeField] DailyRewardPopup m_daily;

        bool m_dailyChecked;

        void Awake()
        {
            m_settingsButton.onClick.AddListener(() =>
            {
                AudioManager.Instance?.Click();
                m_settings.Open();
            });
            m_shopButton.gameObject.SetActive(ShopEnabled);
            m_shopButton.onClick.AddListener(() =>
            {
                AudioManager.Instance?.Click();
                m_shop.Open();
            });
        }

        void OnEnable()
        {
            Meta.Changed += Refresh;
            Refresh();
            // Offer the daily reward once per Home visit after loading finished.
            if (!m_dailyChecked) StartCoroutine(CheckDaily());
        }

        void OnDisable() => Meta.Changed -= Refresh;

        void Refresh()
        {
            if (m_settings && m_settings.gameObject.activeSelf) m_settings.Refresh();
        }

        IEnumerator CheckDaily()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            m_dailyChecked = true;
            int reward = Meta.PendingDaily(out int day);
            if (reward > 0) m_daily.Open(reward, day);
        }
    }
}
