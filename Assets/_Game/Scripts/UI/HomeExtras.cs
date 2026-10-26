using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Additions to the Home screen built at runtime: SHOP button (with the equipped skin as its badge),
    /// vibration toggle and the daily reward popup.
    /// </summary>
    public class HomeExtras : MonoBehaviour
    {
        ShopScreen m_shop;
        Image m_skinBadge;
        Image m_haptics;
        RectTransform m_daily;
        bool m_dailyChecked;

        public static HomeExtras Attach(HomeScreen home, Transform canvas)
        {
            var extras = home.gameObject.AddComponent<HomeExtras>();
            extras.Build(home.transform, canvas);
            return extras;
        }

        void Build(Transform root, Transform canvas)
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

            var haptics = UIKit.Button("Haptics", root, art.VibrateOn, "", new Vector2(1f, 1f), new Vector2(-90, -235), new Vector2(130, 130), 0, ToggleHaptics);
            m_haptics = haptics.GetComponent<Image>();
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
            if (m_haptics) m_haptics.sprite = Meta.HapticsOn ? GameArt.I.VibrateOn : GameArt.I.VibrateOff;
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

        void ToggleHaptics()
        {
            Meta.HapticsOn = !Meta.HapticsOn;
            AudioManager.Instance?.Click();
            Haptics.Play(Haptics.Strength.Medium);
            Refresh();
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
