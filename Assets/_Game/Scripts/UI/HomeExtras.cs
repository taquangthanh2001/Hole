using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Additions to the Home screen built at runtime: SETTINGS button and panel (sound, vibration), SHOP button
    /// (with the equipped skin as its badge; hidden while the shop is unfinished) and the daily reward popup.
    /// </summary>
    public class HomeExtras : MonoBehaviour
    {
        /// <summary>Shop button on Home. Off until the shop is finished.</summary>
        public static bool ShopEnabled = false;

        HomeScreen m_home;
        ShopScreen m_shop;
        Image m_skinBadge;
        RectTransform m_settings;
        Image m_soundIcon, m_hapticsIcon;
        TextMeshProUGUI m_soundState, m_hapticsState;
        RectTransform m_daily;
        bool m_dailyChecked;

        public static HomeExtras Attach(HomeScreen home, Transform canvas)
        {
            var extras = home.gameObject.AddComponent<HomeExtras>();
            extras.m_home = home;
            extras.Build(home.transform, canvas);
            return extras;
        }

        void Build(Transform root, Transform canvas)
        {
            var art = GameArt.I;
            if (ShopEnabled)
            {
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

            // Sound and vibration live in Settings: one gear in the corner instead of two toggles.
            if (m_home.SoundButton) m_home.SoundButton.gameObject.SetActive(false);
            UIKit.Button("Settings", root, art.Settings, "", new Vector2(1f, 1f), new Vector2(-90, -90), new Vector2(130, 130), 0, OpenSettings);
            Refresh();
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
            RefreshSettings();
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

        // ---------------------------------------------------------------- settings

        void OpenSettings()
        {
            AudioManager.Instance?.Click();
            GameAnalytics.Screen("settings");
            var art = GameArt.I;
            if (m_settings) Destroy(m_settings.gameObject);
            m_settings = UIKit.Stretch("Settings", transform);
            var dim = m_settings.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.12f, 0.78f);
            var panel = UIKit.Image("Panel", m_settings, art.Panel, new Color(0.2f, 0.15f, 0.42f, 1f), new Vector2(0, 40), new Vector2(780, 760), true).rectTransform;
            UIKit.Text("Title", panel, "SETTINGS", 72, new Color(1f, 0.85f, 0.25f), new Vector2(0, 290), new Vector2(700, 100), 0.3f);
            UIKit.Button("Close", panel, art.Close, null, new Vector2(0.5f, 0.5f), new Vector2(340, 330), new Vector2(96, 96), 0, CloseSettings);

            (m_soundIcon, m_soundState) = SettingRow(panel, "SOUND", 110, ToggleSound);
            (m_hapticsIcon, m_hapticsState) = SettingRow(panel, "VIBRATION", -90, ToggleHaptics);
            UIKit.Text("Version", panel, "v" + Application.version, 28, new Color(0.7f, 0.75f, 0.9f), new Vector2(0, -310), new Vector2(700, 40), 0f);
            RefreshSettings();
        }

        /// <summary>One toggle line: round icon, name, ON / OFF. The whole line is tappable.</summary>
        (Image Icon, TextMeshProUGUI State) SettingRow(RectTransform panel, string name, float y, UnityEngine.Events.UnityAction onClick)
        {
            var row = UIKit.Image(name, panel, GameArt.I.Pill, new Color(1f, 1f, 1f, 0.12f), new Vector2(0, y), new Vector2(660, 170), true);
            row.raycastTarget = true;
            row.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
            var icon = UIKit.Image("Icon", row.transform, null, Color.white, new Vector2(-230, 0), new Vector2(140, 140));
            icon.raycastTarget = false;
            var label = UIKit.Text("Name", row.transform, name, 44, Color.white, new Vector2(10, 0), new Vector2(330, 80));
            label.alignment = TextAlignmentOptions.Left;
            var state = UIKit.Text("State", row.transform, "", 46, Color.white, new Vector2(255, 0), new Vector2(110, 80));
            state.alignment = TextAlignmentOptions.Right;
            return (icon, state);
        }

        void RefreshSettings()
        {
            if (!m_settings) return;
            var art = GameArt.I;
            bool sound = !(AudioManager.Instance && AudioManager.Instance.Muted);
            m_soundIcon.sprite = sound ? art.SoundOn : art.SoundOff;
            SetState(m_soundState, sound);
            m_hapticsIcon.sprite = Meta.HapticsOn ? art.VibrateOn : art.VibrateOff;
            SetState(m_hapticsState, Meta.HapticsOn);
        }

        static void SetState(TextMeshProUGUI text, bool on)
        {
            text.text = on ? "ON" : "OFF";
            text.color = on ? new Color(0.49f, 1f, 0.31f) : new Color(1f, 0.42f, 0.42f);
        }

        void CloseSettings()
        {
            AudioManager.Instance?.Click();
            if (m_settings) Destroy(m_settings.gameObject);
        }

        void ToggleSound()
        {
            var audio = AudioManager.Instance;
            if (audio) audio.Muted = !audio.Muted;
            audio?.Click();
            RefreshSettings();
        }

        void ToggleHaptics()
        {
            Meta.HapticsOn = !Meta.HapticsOn;
            AudioManager.Instance?.Click();
            Haptics.Play(Haptics.Strength.Medium);
            RefreshSettings();
        }

        // ---------------------------------------------------------------- daily reward

        IEnumerator CheckDaily()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            m_dailyChecked = true;
            int reward = Meta.PendingDaily(out int day);
            if (reward > 0) ShowDaily(reward, day);
        }

        void ShowDaily(int reward, int day)
        {
            GameAnalytics.Screen("daily_reward");
            var art = GameArt.I;
            if (m_daily) Destroy(m_daily.gameObject);
            m_daily = UIKit.Stretch("DailyReward", transform);
            var dim = m_daily.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.12f, 0.78f);
            var panel = UIKit.Image("Panel", m_daily, art.Panel, new Color(0.2f, 0.15f, 0.42f, 1f), new Vector2(0, 40), new Vector2(820, 900), true).rectTransform;
            UIKit.Text("Title", panel, "DAILY REWARD", 72, new Color(1f, 0.85f, 0.25f), new Vector2(0, 360), new Vector2(780, 100), 0.3f);
            UIKit.Text("Day", panel, $"Day {day + 1}  -  come back tomorrow for more!", 32, new Color(0.8f, 0.9f, 1f), new Vector2(0, 280), new Vector2(780, 50), 0.2f);
            var rays = UIKit.Image("Rays", panel, art.GlowRays, new Color(1f, 0.85f, 0.3f, 0.6f), new Vector2(0, 50), new Vector2(560, 560));
            var gift = UIKit.Image("Gift", panel, art.Gift, Color.white, new Vector2(0, 60), new Vector2(300, 300));
            var amount = UIKit.Image("Amount", panel, art.Pill, Color.white, new Vector2(0, -170), new Vector2(340, 100), true);
            UIKit.Image("Coin", amount.transform, art.Coin, Color.white, new Vector2(-110, 0), new Vector2(76, 76));
            UIKit.Text("Text", amount.transform, "+" + reward, 60, Color.white, new Vector2(40, 0), new Vector2(220, 90));
            UIKit.Button("Claim", panel, art.ButtonGreen, "CLAIM", new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(460, 150), 64, () =>
            {
                Meta.ClaimDaily();
                AudioManager.Instance?.Coin();
                Haptics.Play(Haptics.Strength.Heavy);
                Destroy(m_daily.gameObject);
            });
            StartCoroutine(AnimateDaily(rays.rectTransform, gift.rectTransform));
        }

        IEnumerator AnimateDaily(RectTransform rays, RectTransform gift)
        {
            float t0 = Time.unscaledTime;
            while (rays && gift)
            {
                float t = Time.unscaledTime - t0;
                rays.localRotation = Quaternion.Euler(0, 0, -t * 30f);
                float pop = t < 0.35f ? Mathf.Lerp(0.2f, 1.1f, t / 0.35f) : 1f + Mathf.Sin(t * 3f) * 0.04f;
                gift.localScale = Vector3.one * pop;
                gift.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6f) * 4f);
                yield return null;
            }
        }
    }
}
