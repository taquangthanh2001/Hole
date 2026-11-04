using System;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Saved meta progression: coins, hole skins, permanent upgrades, daily reward, haptics setting.
    /// </summary>
    public static class Meta
    {
        /// <summary>A hole skin: a rim colour, or a textured rim (Art = sprite name in GameArt.HoleSkins) whose Color tints the hole's inside.</summary>
        public struct Skin
        {
            public string Name; public Color Color; public int Price; public bool Rainbow; public string Art;
            public Skin(string name, Color color, int price, bool rainbow = false, string art = null) { Name = name; Color = color; Price = price; Rainbow = rainbow; Art = art; }
        }

        public static readonly Skin[] Skins =
        {
            new Skin("Ocean",     new Color(0.16f, 0.55f, 1f),   0),
            new Skin("Mint",      new Color(0.15f, 0.9f, 0.55f), 300),
            new Skin("Sunny",     new Color(1f, 0.8f, 0.12f),    300),
            new Skin("Bubblegum", new Color(1f, 0.38f, 0.75f),   500),
            new Skin("Lava",      new Color(1f, 0.32f, 0.1f),    500),
            new Skin("Violet",    new Color(0.6f, 0.3f, 1f),     800),
            new Skin("Ice",       new Color(0.55f, 0.95f, 1f),   800),
            new Skin("Lime",      new Color(0.65f, 1f, 0.15f),   1200),
            new Skin("Shadow",    new Color(0.25f, 0.22f, 0.35f), 1500),
            new Skin("Gold",      new Color(1f, 0.72f, 0.2f),    2500),
            new Skin("Rainbow",   Color.white,                   5000, true),
            // Textured rims (Assets/Art/Generated/Skins, from the concepts in Assets/Templates).
            new Skin("Neon Classic", new Color(0.1f, 0.75f, 1f),  1000, art: "skin_neon"),
            new Skin("Toxic Slime",  new Color(0.55f, 1f, 0.1f),  2000, art: "skin_slime"),
            new Skin("Candy Donut",  new Color(1f, 0.45f, 0.7f),  3000, art: "skin_donut"),
            new Skin("Royal Gold",   new Color(1f, 0.75f, 0.2f),  4000, art: "skin_royal"),
        };

        /// <summary>
        /// Upgrades make the power-ups picked up during a match stronger; they never change the hole's base stats
        /// (every match starts at size 1, base speed, base time).
        /// </summary>
        public enum Upgrade { SpeedBoost, Magnet, TimeBonus }
        public const int UpgradeCount = 3;
        static readonly int[] MaxLevel = { 5, 5, 5 };
        static readonly string[] UpgradeNames = { "Speed Boost", "Magnet", "Time Bonus" };

        const string KeyCoins = "hole.coins";
        const string KeySkin = "hole.skin";
        const string KeyOwned = "hole.skins.owned";
        const string KeyUpgrade = "hole.upgrade.";
        const string KeyDaily = "hole.daily.last";
        const string KeyDailyStreak = "hole.daily.streak";
        const string KeyHaptics = "hole.haptics";

        public static event Action Changed;

        public static int Coins
        {
            get => PlayerPrefs.GetInt(KeyCoins, 0);
            set { PlayerPrefs.SetInt(KeyCoins, Mathf.Max(0, value)); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static bool HapticsOn
        {
            get => PlayerPrefs.GetInt(KeyHaptics, 1) == 1;
            set { PlayerPrefs.SetInt(KeyHaptics, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // ---------------------------------------------------------------- skins

        public static int SelectedSkin
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeySkin, 0), 0, Skins.Length - 1);
            set { PlayerPrefs.SetInt(KeySkin, value); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static bool OwnsSkin(int i)
        {
            if (i == 0) return true;
            var owned = PlayerPrefs.GetString(KeyOwned, "");
            return owned.Contains("|" + i + "|");
        }

        public static bool BuySkin(int i)
        {
            if (OwnsSkin(i) || Coins < Skins[i].Price) return false;
            Coins -= Skins[i].Price;
            GameAnalytics.SpendCoins(Skins[i].Price, "skin_" + Skins[i].Name.ToLowerInvariant());
            var owned = PlayerPrefs.GetString(KeyOwned, "");
            PlayerPrefs.SetString(KeyOwned, (owned.Length == 0 ? "|" : owned) + i + "|");
            SelectedSkin = i;
            return true;
        }

        /// <summary>Colour of a skin at a point in time (the rainbow skin cycles its hue).</summary>
        public static Color SkinColor(int i, float time)
        {
            var s = Skins[Mathf.Clamp(i, 0, Skins.Length - 1)];
            return s.Rainbow ? Color.HSVToRGB(Mathf.Repeat(time * 0.12f, 1f), 0.75f, 1f) : s.Color;
        }

        // ---------------------------------------------------------------- upgrades

        public static int Level(Upgrade u) => Mathf.Clamp(PlayerPrefs.GetInt(KeyUpgrade + u, 0), 0, MaxLevel[(int)u]);
        public static int Max(Upgrade u) => MaxLevel[(int)u];
        public static string Name(Upgrade u) => UpgradeNames[(int)u];
        public static bool IsMaxed(Upgrade u) => Level(u) >= Max(u);

        public static int Cost(Upgrade u)
        {
            int l = Level(u);
            return 150 + l * 150;
        }

        public static bool BuyUpgrade(Upgrade u)
        {
            if (IsMaxed(u) || Coins < Cost(u)) return false;
            GameAnalytics.SpendCoins(Cost(u), $"upg_{u.ToString().ToLowerInvariant()}_{Level(u) + 1}");
            Coins -= Cost(u);
            PlayerPrefs.SetInt(KeyUpgrade + u, Level(u) + 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        public static string Describe(Upgrade u, int level) => u switch
        {
            Upgrade.SpeedBoost => $"{SpeedBoostSeconds(level):0.#}s",
            Upgrade.Magnet => $"{MagnetSeconds(level):0.#}s",
            _ => $"+{TimeBonusSeconds(level):0}s",
        };

        // Power-up strength by upgrade level (PowerUps holds the level 0 values).
        public static float SpeedBoostSeconds(int level) => PowerUps.SpeedDuration + level * 1.5f;
        public static float MagnetSeconds(int level) => PowerUps.MagnetDuration + level * 1.5f;
        public static float TimeBonusSeconds(int level) => PowerUps.TimeBonus + level * 2f;
        public static float SpeedBoostSeconds() => SpeedBoostSeconds(Level(Upgrade.SpeedBoost));
        public static float MagnetSeconds() => MagnetSeconds(Level(Upgrade.Magnet));
        public static float TimeBonusSeconds() => TimeBonusSeconds(Level(Upgrade.TimeBonus));

        // ---------------------------------------------------------------- daily reward

        static readonly int[] DailyRewards = { 100, 150, 200, 250, 300, 400, 600 };

        /// <summary>Returns the reward for today if not claimed yet (streak resets after a missed day), else 0.</summary>
        public static int PendingDaily(out int day)
        {
            var today = DateTime.Now.Date;
            var lastStr = PlayerPrefs.GetString(KeyDaily, "");
            int streak = PlayerPrefs.GetInt(KeyDailyStreak, 0);
            day = 0;
            if (DateTime.TryParse(lastStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var last))
            {
                if (last.Date == today) return 0;
                if ((today - last.Date).TotalDays > 1.5) streak = 0;
            }
            else streak = 0;
            day = streak % DailyRewards.Length;
            return DailyRewards[day];
        }

        public static int ClaimDaily()
        {
            int reward = PendingDaily(out int day);
            if (reward <= 0) return 0;
            PlayerPrefs.SetString(KeyDaily, DateTime.Now.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.SetInt(KeyDailyStreak, day + 1);
            Coins += reward;
            GameAnalytics.DailyReward(day + 1, reward);
            return reward;
        }
    }
}
