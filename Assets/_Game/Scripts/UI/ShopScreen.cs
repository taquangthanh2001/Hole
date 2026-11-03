using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// Coin shop opened from the Home screen: hole skins (rim colours) and permanent upgrades.
    /// Built entirely in code on first open.
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        class SkinCard { public int Index; public Image Ring, Frame; public Button Button; public TMP_Text Label; public GameObject PriceIcon; }
        class UpgradeRow { public Meta.Upgrade Type; public TMP_Text Desc; public Button Button; public TMP_Text Label; public GameObject PriceIcon; public Image[] Pips; }

        readonly List<SkinCard> m_cards = new List<SkinCard>();
        readonly List<UpgradeRow> m_rows = new List<UpgradeRow>();
        RectTransform m_skinsPage, m_upgradesPage;
        Button m_tabSkins, m_tabUpgrades;
        TMP_Text m_coins;
        bool m_built;

        public static ShopScreen Create(Transform canvas)
        {
            var rt = UIKit.Stretch("Shop", canvas);
            var shop = rt.gameObject.AddComponent<ShopScreen>();
            rt.gameObject.SetActive(false);
            return shop;
        }

        public void Open()
        {
            if (!m_built) Build();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ShowTab(true);
            Refresh();
            GameAnalytics.Screen("shop");
        }

        public void Close() => gameObject.SetActive(false);

        void OnEnable() => Meta.Changed += Refresh;
        void OnDisable() => Meta.Changed -= Refresh;

        void Build()
        {
            m_built = true;
            var art = GameArt.I;
            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.12f, 0.8f);

            var frame = UIKit.Image("Panel", transform, art.Panel, new Color(0.2f, 0.15f, 0.42f, 1f), new Vector2(0, 40), new Vector2(1000, 1250), true).rectTransform;
            // Content coordinates below span y -480..720; shift them so they sit centred in the frame.
            var panel = UIKit.Rect("Content", frame, new Vector2(0.5f, 0.5f), new Vector2(0, -125), new Vector2(1000, 1250));
            UIKit.Text("Title", panel, "SHOP", 84, new Color(1f, 0.85f, 0.25f), new Vector2(0, 660), new Vector2(600, 110), 0.3f);
            UIKit.Button("Close", panel, art.Close, null, new Vector2(0.5f, 0.5f), new Vector2(430, 680), new Vector2(96, 96), 0, Close);

            var coins = UIKit.Image("Coins", panel, art.Pill, Color.white, new Vector2(0, 560), new Vector2(300, 72), true);
            UIKit.Image("Icon", coins.transform, art.Coin, Color.white, new Vector2(-110, 0), new Vector2(60, 60));
            m_coins = UIKit.Text("Text", coins.transform, "0", 40, Color.white, new Vector2(30, 0), new Vector2(200, 64));

            m_tabSkins = UIKit.Button("TabSkins", panel, art.ButtonBlue, "SKINS", new Vector2(0.5f, 0.5f), new Vector2(-220, 450), new Vector2(400, 110), 48, () => { AudioManager.Instance?.Click(); ShowTab(true); });
            m_tabUpgrades = UIKit.Button("TabUpgrades", panel, art.ButtonBlue, "UPGRADES", new Vector2(0.5f, 0.5f), new Vector2(220, 450), new Vector2(400, 110), 48, () => { AudioManager.Instance?.Click(); ShowTab(false); });

            m_skinsPage = UIKit.Rect("Skins", panel, new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(940, 1100));
            m_upgradesPage = UIKit.Rect("Upgrades", panel, new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(940, 1100));
            BuildSkins();
            BuildUpgrades();
        }

        void BuildSkins()
        {
            var art = GameArt.I;
            const int cols = 4;
            const float w = 220f, h = 250f;
            for (int i = 0; i < Meta.Skins.Length; i++)
            {
                int index = i;
                float x = (i % cols - (cols - 1) * 0.5f) * (w + 12f);
                float y = 420f - (i / cols) * (h + 22f);
                var frame = UIKit.Image("Card" + i, m_skinsPage, art.Pill, Color.white, new Vector2(x, y), new Vector2(w, h), true);
                // Preview: dark hole inside the coloured glowing rim.
                var ring = UIKit.Image("Ring", frame.transform, art.RingGlow, Meta.Skins[i].Color, new Vector2(0, 40), new Vector2(150, 150));
                UIKit.Image("Hole", frame.transform, art.Circle, new Color(0.02f, 0.02f, 0.06f), new Vector2(0, 40), new Vector2(100, 100));
                UIKit.Text("Name", frame.transform, Meta.Skins[i].Name, 28, Color.white, new Vector2(0, -50), new Vector2(w, 36), 0.22f);
                var btn = UIKit.Button("Buy", frame.transform, art.ButtonGreen, "", new Vector2(0.5f, 0.5f), new Vector2(0, -98), new Vector2(w - 24f, 62), 30, () => OnSkin(index));
                var label = UIKit.Text("Label", btn.transform, "", 30, Color.white, new Vector2(14, 3), new Vector2(w, 60));
                var icon = UIKit.Image("Coin", btn.transform, art.Coin, Color.white, new Vector2(-62, 3), new Vector2(38, 38)).gameObject;
                m_cards.Add(new SkinCard { Index = i, Ring = ring, Frame = frame, Button = btn, Label = label, PriceIcon = icon });
            }
        }

        void BuildUpgrades()
        {
            var art = GameArt.I;
            Sprite[] icons = { art.PowerGrow, art.PowerSpeed, art.PowerTime };
            for (int i = 0; i < Meta.UpgradeCount; i++)
            {
                var type = (Meta.Upgrade)i;
                float y = 380f - i * 260f;
                var row = UIKit.Image("Row" + i, m_upgradesPage, art.Pill, Color.white, new Vector2(0, y), new Vector2(900, 230), true);
                UIKit.Image("Icon", row.transform, art.Circle, new Color(0.1f, 0.07f, 0.22f), new Vector2(-350, 0), new Vector2(150, 150));
                UIKit.Image("Glyph", row.transform, icons[i], PowerUps.TypeColors[i == 0 ? 2 : i == 1 ? 0 : 3], new Vector2(-350, 0), new Vector2(100, 100));
                var name = UIKit.Text("Name", row.transform, Meta.Name(type), 44, Color.white, new Vector2(-60, 55), new Vector2(380, 56));
                name.alignment = TextAlignmentOptions.MidlineLeft;
                var desc = UIKit.Text("Desc", row.transform, "", 30, new Color(0.8f, 0.9f, 1f), new Vector2(-60, 0), new Vector2(380, 44), 0.2f);
                desc.alignment = TextAlignmentOptions.MidlineLeft;
                var pips = new Image[Meta.Max(type)];
                for (int p = 0; p < pips.Length; p++)
                    pips[p] = UIKit.Image("Pip" + p, row.transform, art.Circle, Color.white, new Vector2(-235 + p * 44f, -58), new Vector2(32, 32));
                var btn = UIKit.Button("Buy", row.transform, art.ButtonGreen, "", new Vector2(0.5f, 0.5f), new Vector2(300, 0), new Vector2(240, 120), 36, () => OnUpgrade(type));
                var label = UIKit.Text("Label", btn.transform, "", 40, Color.white, new Vector2(20, 4), new Vector2(240, 110));
                var icon = UIKit.Image("Coin", btn.transform, art.Coin, Color.white, new Vector2(-72, 4), new Vector2(48, 48)).gameObject;
                m_rows.Add(new UpgradeRow { Type = type, Desc = desc, Button = btn, Label = label, PriceIcon = icon, Pips = pips });
            }
        }

        void ShowTab(bool skins)
        {
            m_skinsPage.gameObject.SetActive(skins);
            m_upgradesPage.gameObject.SetActive(!skins);
            m_tabSkins.image.color = skins ? Color.white : new Color(0.55f, 0.55f, 0.7f);
            m_tabUpgrades.image.color = skins ? new Color(0.55f, 0.55f, 0.7f) : Color.white;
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
            if (!m_built) return;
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
                c.Label.rectTransform.anchoredPosition = new Vector2(owned ? 0 : 14, 3);
                c.Button.image.sprite = equipped ? GameArt.I.ButtonBlue : GameArt.I.ButtonGreen;
                c.Button.interactable = !equipped;
                c.Button.image.color = owned || coins >= price ? Color.white : new Color(0.6f, 0.6f, 0.65f);
                c.Frame.color = equipped ? new Color(0.6f, 0.85f, 1f) : Color.white;
            }
            foreach (var r in m_rows)
            {
                int lvl = Meta.Level(r.Type);
                bool maxed = Meta.IsMaxed(r.Type);
                r.Desc.text = maxed ? Meta.Describe(r.Type, lvl) + "  (MAX)" : $"{Meta.Describe(r.Type, lvl)}  >  <color=#7CFF4F>{Meta.Describe(r.Type, lvl + 1)}</color>";
                for (int p = 0; p < r.Pips.Length; p++) r.Pips[p].color = p < lvl ? new Color(0.45f, 1f, 0.35f) : new Color(0.25f, 0.22f, 0.4f);
                r.PriceIcon.SetActive(!maxed);
                r.Label.text = maxed ? "MAX" : UIKit.Thousands(Meta.Cost(r.Type));
                r.Label.rectTransform.anchoredPosition = new Vector2(maxed ? 0 : 20, 4);
                r.Button.interactable = !maxed;
                r.Button.image.color = maxed || coins >= Meta.Cost(r.Type) ? Color.white : new Color(0.6f, 0.6f, 0.65f);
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
