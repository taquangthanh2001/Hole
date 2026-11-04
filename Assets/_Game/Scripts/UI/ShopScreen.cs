using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Coin shop opened from the Home screen: hole skins (rim colours) and permanent upgrades.
    /// A scene object under the Canvas (Tools/Hole Game/Build UI In Scene runs Build), styled after Docs/ArtStyle.md:
    /// cream popup with a blue title ribbon, cyan / cream tabs, cream cards, green buy buttons.
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        [Serializable] class SkinCard { public int Index; public Image Ring, Frame; public Button Button; public TMP_Text Label; public GameObject PriceIcon; }
        [Serializable] class UpgradeRow { public Meta.Upgrade Type; public TMP_Text Desc; public Button Button; public TMP_Text Label; public GameObject PriceIcon; public Image[] Pips; }

        static readonly Color Lime = new Color32(0x89, 0xF0, 0x00, 255);
        static readonly Color PipOff = new Color(0.78f, 0.68f, 0.55f);
        static readonly Color CantAfford = new Color(0.62f, 0.62f, 0.66f);

        [SerializeField] List<SkinCard> m_cards = new List<SkinCard>();
        [SerializeField] List<UpgradeRow> m_rows = new List<UpgradeRow>();
        [SerializeField] RectTransform m_skinsPage, m_upgradesPage;
        [SerializeField] Button m_tabSkins, m_tabUpgrades, m_close;
        [SerializeField] TMP_Text m_coins;

        void Awake()
        {
            m_close.onClick.AddListener(Close);
            m_tabSkins.onClick.AddListener(() => { AudioManager.Instance?.Click(); ShowTab(true); });
            m_tabUpgrades.onClick.AddListener(() => { AudioManager.Instance?.Click(); ShowTab(false); });
            foreach (var c in m_cards)
            {
                int index = c.Index;
                c.Button.onClick.AddListener(() => OnSkin(index));
            }
            foreach (var r in m_rows)
            {
                var type = r.Type;
                r.Button.onClick.AddListener(() => OnUpgrade(type));
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ShowTab(true);
            Refresh();
            GameAnalytics.Screen("shop");
        }

        public void Close()
        {
            AudioManager.Instance?.Click();
            gameObject.SetActive(false);
        }

        void OnEnable() => Meta.Changed += Refresh;
        void OnDisable() => Meta.Changed -= Refresh;

        // ---------------------------------------------------------------- building (edit time)

        /// <summary>Builds the shop's objects under this one. Called by the editor (Build UI In Scene), not at runtime.</summary>
        public void Build()
        {
            var art = GameArt.I;
            for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);
            m_cards.Clear();
            m_rows.Clear();
            if (!TryGetComponent<Image>(out var dim)) dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.12f, 0.8f);

            var panel = UIKit.Popup("Panel", transform, "Shop", new Vector2(0, -20), new Vector2(1000, 1500));
            m_close = UIKit.Button("Close", panel, art.Close, null, new Vector2(0.5f, 0.5f), new Vector2(450, 770), new Vector2(120, 120), 0, null);

            var coins = UIKit.Image("Coins", panel, art.Counter, Color.white, new Vector2(0, 600), new Vector2(330, 90), true);
            UIKit.Image("Icon", coins.transform, art.Coin, Color.white, new Vector2(-118, 0), new Vector2(76, 76));
            m_coins = UIKit.Text("Text", coins.transform, "0", 44, Color.white, new Vector2(30, 0), new Vector2(210, 70));

            m_tabSkins = UIKit.Button("TabSkins", panel, art.ButtonBlue, "SKINS", new Vector2(0.5f, 0.5f), new Vector2(-230, 470), new Vector2(430, 130), 52, null);
            m_tabUpgrades = UIKit.Button("TabUpgrades", panel, art.ButtonCream, "UPGRADES", new Vector2(0.5f, 0.5f), new Vector2(230, 470), new Vector2(430, 130), 52, null);

            m_skinsPage = UIKit.Rect("Skins", panel, new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(940, 1000));
            m_upgradesPage = UIKit.Rect("Upgrades", panel, new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(940, 1000));
            BuildSkins();
            BuildUpgrades();
            m_upgradesPage.gameObject.SetActive(false);
        }

        void BuildSkins()
        {
            var art = GameArt.I;
            const int cols = 4;
            const float w = 220f, h = 250f;
            for (int i = 0; i < Meta.Skins.Length; i++)
            {
                float x = (i % cols - (cols - 1) * 0.5f) * (w + 12f);
                float y = 380f - (i / cols) * (h + 12f);
                var frame = UIKit.Image("Card" + i, m_skinsPage, art.ButtonCream, Color.white, new Vector2(x, y), new Vector2(w, h), true);
                // Preview: dark hole inside the coloured glowing rim, or inside the skin's textured rim.
                var skinArt = art.HoleSkin(Meta.Skins[i].Art);
                var ring = skinArt
                    ? UIKit.Image("Ring", frame.transform, skinArt, Color.white, new Vector2(0, 45), new Vector2(150, 150))
                    : UIKit.Image("Ring", frame.transform, art.RingGlow, Meta.Skins[i].Color, new Vector2(0, 45), new Vector2(140, 140));
                UIKit.Image("Hole", frame.transform, art.Circle, new Color(0.02f, 0.02f, 0.06f), new Vector2(0, 45), new Vector2(skinArt ? 104 : 92, skinArt ? 104 : 92));
                var nameText = UIKit.Text("Name", frame.transform, Meta.Skins[i].Name, 28, UIKit.TextBrown, new Vector2(0, -42), new Vector2(w - 16f, 38), 0f);
                nameText.enableAutoSizing = true;
                nameText.fontSizeMin = 18f;
                nameText.fontSizeMax = 28f;
                var btn = UIKit.Button("Buy", frame.transform, art.ButtonGreen, "", new Vector2(0.5f, 0.5f), new Vector2(0, -92), new Vector2(w - 20f, 66), 30, null);
                var label = UIKit.Text("Label", btn.transform, "", 30, Color.white, new Vector2(16, 3), new Vector2(w, 60));
                var icon = UIKit.Image("Coin", btn.transform, art.Coin, Color.white, new Vector2(-62, 3), new Vector2(40, 40)).gameObject;
                m_cards.Add(new SkinCard { Index = i, Ring = ring, Frame = frame, Button = btn, Label = label, PriceIcon = icon });
            }
        }

        void BuildUpgrades()
        {
            var art = GameArt.I;
            Sprite[] icons = { art.PowerSpeed, art.PowerMagnet, art.PowerTime };
            for (int i = 0; i < Meta.UpgradeCount; i++)
            {
                var type = (Meta.Upgrade)i;
                float y = 360f - i * 280f;
                var row = UIKit.Image("Row" + i, m_upgradesPage, art.ButtonCream, Color.white, new Vector2(0, y), new Vector2(920, 250), true);
                UIKit.Image("Icon", row.transform, art.Circle, new Color32(0x47, 0x7D, 0xFA, 255), new Vector2(-345, 5), new Vector2(160, 160));
                UIKit.Image("Glyph", row.transform, icons[i], Color.white, new Vector2(-345, 5), new Vector2(110, 110));
                var name = UIKit.Text("Name", row.transform, Meta.Name(type), 46, UIKit.TextBrown, new Vector2(-50, 60), new Vector2(400, 60), 0f);
                name.alignment = TextAlignmentOptions.MidlineLeft;
                var desc = UIKit.Text("Desc", row.transform, "", 30, UIKit.TextBrown, new Vector2(-50, 5), new Vector2(400, 44), 0f);
                desc.alignment = TextAlignmentOptions.MidlineLeft;
                var pips = new Image[Meta.Max(type)];
                for (int p = 0; p < pips.Length; p++)
                    pips[p] = UIKit.Image("Pip" + p, row.transform, art.Circle, PipOff, new Vector2(-230 + p * 44f, -55), new Vector2(34, 34));
                var btn = UIKit.Button("Buy", row.transform, art.ButtonGreen, "", new Vector2(0.5f, 0.5f), new Vector2(300, 5), new Vector2(250, 130), 36, null);
                var label = UIKit.Text("Label", btn.transform, "", 40, Color.white, new Vector2(22, 4), new Vector2(240, 110));
                var icon = UIKit.Image("Coin", btn.transform, art.Coin, Color.white, new Vector2(-74, 4), new Vector2(50, 50)).gameObject;
                m_rows.Add(new UpgradeRow { Type = type, Desc = desc, Button = btn, Label = label, PriceIcon = icon, Pips = pips });
            }
        }

        // ---------------------------------------------------------------- runtime

        void ShowTab(bool skins)
        {
            var art = GameArt.I;
            m_skinsPage.gameObject.SetActive(skins);
            m_upgradesPage.gameObject.SetActive(!skins);
            // Selected tab cyan, the other cream (Docs/ArtStyle.md).
            m_tabSkins.image.sprite = skins ? art.ButtonBlue : art.ButtonCream;
            m_tabUpgrades.image.sprite = skins ? art.ButtonCream : art.ButtonBlue;
        }

        void OnSkin(int i)
        {
            if (Meta.OwnsSkin(i))
            {
                AudioManager.Instance?.Click();
                Meta.SelectedSkin = i;
            }
            else if (Meta.BuySkin(i))
            {
                AudioManager.Instance?.Coin();
                Haptics.Play(Haptics.Strength.Medium);
            }
            else Deny(m_cards[i].Button.transform);
        }

        void OnUpgrade(Meta.Upgrade u)
        {
            if (Meta.BuyUpgrade(u))
            {
                AudioManager.Instance?.Coin();
                Haptics.Play(Haptics.Strength.Medium);
            }
            else Deny(m_rows[(int)u].Button.transform);
        }

        void Deny(Transform t)
        {
            Haptics.Play(Haptics.Strength.Light);
            if (m_deny) m_deny.localPosition -= new Vector3(m_denyX, 0f, 0f);
            m_denyX = 0f;
            m_deny = t;
            m_denyTime = 0.35f;
        }

        Transform m_deny;
        float m_denyTime;

        void Refresh()
        {
            var art = GameArt.I;
            int coins = Meta.Coins;
            m_coins.text = UIKit.Thousands(coins);
            int selected = Meta.SelectedSkin;
            foreach (var c in m_cards)
            {
                bool owned = Meta.OwnsSkin(c.Index);
                bool equipped = owned && c.Index == selected;
                int price = Meta.Skins[c.Index].Price;
                c.PriceIcon.SetActive(!owned);
                c.Label.text = equipped ? "EQUIPPED" : owned ? "EQUIP" : UIKit.Thousands(price);
                c.Label.rectTransform.anchoredPosition = new Vector2(owned ? 0 : 16, 3);
                c.Button.image.sprite = equipped ? art.ButtonBlue : art.ButtonGreen;
                c.Button.interactable = !equipped;
                c.Button.image.color = owned || coins >= price ? Color.white : CantAfford;
                // The equipped card stands out in cyan.
                c.Frame.sprite = equipped ? art.ButtonBlue : art.ButtonCream;
            }
            foreach (var r in m_rows)
            {
                int lvl = Meta.Level(r.Type);
                bool maxed = Meta.IsMaxed(r.Type);
                r.Desc.text = maxed ? Meta.Describe(r.Type, lvl) + "  (MAX)" : $"{Meta.Describe(r.Type, lvl)}  >  <color=#2E9E00>{Meta.Describe(r.Type, lvl + 1)}</color>";
                for (int p = 0; p < r.Pips.Length; p++) r.Pips[p].color = p < lvl ? Lime : PipOff;
                r.PriceIcon.SetActive(!maxed);
                r.Label.text = maxed ? "MAX" : UIKit.Thousands(Meta.Cost(r.Type));
                r.Label.rectTransform.anchoredPosition = new Vector2(maxed ? 0 : 22, 4);
                r.Button.interactable = !maxed;
                r.Button.image.color = maxed || coins >= Meta.Cost(r.Type) ? Color.white : CantAfford;
            }
        }

        void Update()
        {
            // Rainbow skin preview and the "not enough coins" shake.
            foreach (var c in m_cards)
                if (Meta.Skins[c.Index].Rainbow) c.Ring.color = Meta.SkinColor(c.Index, Time.unscaledTime);
            if (m_deny && m_denyTime > 0f)
            {
                m_denyTime -= Time.unscaledDeltaTime;
                float x = m_denyTime > 0f ? Mathf.Sin(m_denyTime * 70f) * 14f * (m_denyTime / 0.35f) : 0f;
                m_deny.localPosition = new Vector3(m_deny.localPosition.x - m_denyX + x, m_deny.localPosition.y, 0f);
                m_denyX = x;
            }
        }

        float m_denyX;
    }
}
