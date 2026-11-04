using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Additions to the Home screen. The SETTINGS button, the settings popup and the daily reward popup are scene
    /// objects under Home (Tools/Hole Game/Build UI In Scene). The SHOP button (equipped skin as its badge) is still
    /// built at runtime and stays off while the shop is unfinished.
    /// </summary>
    public class HomeExtras : MonoBehaviour
    {
        /// <summary>Shop button on Home. Off until the shop is finished.</summary>
        public static bool ShopEnabled = false;

        [SerializeField] Button m_settingsButton;
        [SerializeField] SettingsPopup m_settings;
        [SerializeField] DailyRewardPopup m_daily;

        ShopScreen m_shop;
        Image m_skinBadge;
        bool m_dailyChecked;

        void Awake()
        {
            m_settingsButton.onClick.AddListener(() =>
            {
                AudioManager.Instance?.Click();
                m_settings.Open();
            });
            if (ShopEnabled) BuildShop(transform, transform.parent);
        }

        void BuildShop(Transform root, Transform canvas)
        {
            var art = GameArt.I;
            m_shop = ShopScreen.Create(canvas);
            var shop = UIKit.Button("Shop", root, art.ButtonBlue, "", new Vector2(0f, 0f), new Vector2(120, 1060), new Vector2(180, 180), 0, OpenShop);
            UIKit.Image("Icon", shop.transform, art.Shop, Color.white, new Vector2(0, 14), new Vector2(130, 130));
            UIKit.Text("Label", shop.transform, "SHOP", 34, Color.white, new Vector2(0, -66), new Vector2(180, 44));
            // Equipped skin: a solid ring in the skin colour around a dark hole (the glow sprite read as a lone black dot).
            UIKit.Image("SkinOutline", shop.transform, art.Circle, new Color(0.09f, 0.06f, 0.18f), new Vector2(66, 66), new Vector2(66, 66));
            var badge = UIKit.Image("Skin", shop.transform, art.Circle, Color.white, new Vector2(66, 66), new Vector2(56, 56));
            UIKit.Image("Hole", badge.transform, art.Circle, new Color(0.02f, 0.02f, 0.06f), Vector2.zero, new Vector2(32, 32));
            m_skinBadge = badge;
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
            if (m_skinBadge) m_skinBadge.color = Meta.SkinColor(Meta.SelectedSkin, Time.unscaledTime);
        }

        void Update()
        {
            if (m_skinBadge && Meta.Skins[Meta.SelectedSkin].Rainbow) m_skinBadge.color = Meta.SkinColor(Meta.SelectedSkin, Time.unscaledTime);
        }

        void OpenShop()
        {
            AudioManager.Instance?.Click();
            m_shop.Open();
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
