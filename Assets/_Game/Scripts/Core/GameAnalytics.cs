using System.Collections.Generic;
using System.Globalization;
using Firebase.Analytics;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Player analytics (Firebase), designed in GameDesign.md section 10: how long people play, where they quit,
    /// which levels are too hard. Every call is safe before Firebase is ready (events wait in a queue) and in the
    /// Editor (events only go to the console as "[Analytics] ...").
    /// </summary>
    public static class GameAnalytics
    {
        const string KeyMatch = "hole.analytics.match";
        const string KeyMatches = "hole.analytics.matches";
        const string KeyAttempt = "hole.analytics.attempt.";
        // 15 is the top item level of the generated maps; the hole keeps growing past it (LevelGrowth.ExtraSizes).
        static readonly int[] SizeMilestones = { 3, 5, 8, 11, 15, 18, 22, 26, 30 };
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static bool s_started;
#if !UNITY_EDITOR
        static bool s_ready;
#endif
        static readonly List<(string Name, Parameter[] Args, string Text)> s_queue = new List<(string, Parameter[], string)>();
        static readonly Dictionary<string, string> s_pendingProps = new Dictionary<string, string>();

        // ---------------------------------------------------------------- setup

        /// <summary>Reports a match the player left last time and sends queued events once Firebase is ready (FirebaseService).</summary>
        public static void Init()
        {
            if (s_started) return;
            s_started = true;
            ReportAbandonedMatch();
#if UNITY_EDITOR
            Debug.Log("[Analytics] Editor: events are logged here, not sent");
#else
            FirebaseService.Init();
            FirebaseService.WhenReady(() =>
            {
                s_ready = true;
                // Copies: a failing call clears the queues while they are being sent.
                var queued = s_queue.ToArray();
                var props = new List<KeyValuePair<string, string>>(s_pendingProps);
                s_queue.Clear();
                s_pendingProps.Clear();
                foreach (var e in queued) Send(e.Name, e.Args);
                foreach (var kv in props) SendProperty(kv.Key, kv.Value);
            });
#endif
        }

        static void Log(string name, params Parameter[] args) => Log(name, args, null);

        static void Log(string name, Parameter[] args, string text)
        {
#if UNITY_EDITOR
            Debug.Log($"[Analytics] {name} {text}");
#else
            if (s_ready) Send(name, args);
            // Firebase may never come up (no network, bad config): keep only the first events.
            else if (!s_failed && s_queue.Count < 200) s_queue.Add((name, args, text));
#endif
        }

#if !UNITY_EDITOR
        /// <summary>Set when a Firebase call throws (e.g. the app could not be created): analytics stops, the game never breaks over it.</summary>
        static bool s_failed;

        static void Send(string name, Parameter[] args)
        {
            if (s_failed) return;
            try { FirebaseAnalytics.LogEvent(name, args); }
            catch (System.Exception e) { Fail(e); }
        }

        static void SendProperty(string name, string value)
        {
            if (s_failed) return;
            try { FirebaseAnalytics.SetUserProperty(name, value); }
            catch (System.Exception e) { Fail(e); }
        }

        static void Fail(System.Exception e)
        {
            s_failed = true;
            s_ready = false;
            s_queue.Clear();
            s_pendingProps.Clear();
            Debug.LogError("[Analytics] Firebase call failed, analytics off for this session: " + e.Message);
        }
#endif

        /// <summary>Builds the event from name/value pairs: ints and floats go as numbers, the rest as text.</summary>
        static void Event(string name, params object[] kv)
        {
            var args = new Parameter[kv.Length / 2];
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < args.Length; i++)
            {
                var key = (string)kv[i * 2];
                var v = kv[i * 2 + 1];
                args[i] = v switch
                {
                    int n => new Parameter(key, n),
                    long n => new Parameter(key, n),
                    float f => new Parameter(key, System.Math.Round(f, 2)),
                    double d => new Parameter(key, System.Math.Round(d, 2)),
                    bool b => new Parameter(key, b ? 1 : 0),
                    _ => new Parameter(key, v?.ToString() ?? ""),
                };
                text.Append(key).Append('=').Append(System.Convert.ToString(v, Inv)).Append(' ');
            }
            Log(name, args, text.ToString());
        }

        static void UserProperty(string name, string value)
        {
#if UNITY_EDITOR
            Debug.Log($"[Analytics] user {name}={value}");
#else
            if (s_ready) SendProperty(name, value);
            else if (!s_failed) s_pendingProps[name] = value;
#endif
        }

        // ---------------------------------------------------------------- match

        /// <summary>Times this level has been started, this one included (1 = first try).</summary>
        public static int Attempt { get; private set; }

        public static void LevelStart(int level, string mode, string map, int startSize, string skin)
        {
            Attempt = PlayerPrefs.GetInt(KeyAttempt + level, 0) + 1;
            PlayerPrefs.SetInt(KeyAttempt + level, Attempt);
            PlayerPrefs.SetInt(KeyMatches, PlayerPrefs.GetInt(KeyMatches, 0) + 1);
            Event("level_start", "level", level, "mode", mode, "map", map, "attempt", Attempt, "start_size", startSize,
                "upg_speed", Meta.Level(Meta.Upgrade.SpeedBoost), "upg_magnet", Meta.Level(Meta.Upgrade.Magnet),
                "upg_time", Meta.Level(Meta.Upgrade.TimeBonus), "skin", skin);
            SaveProgress(level, mode, 0f, 0f, startSize, 0);
        }

        /// <summary>A saved match continued from Home (CONTINUE): same attempt as when it started.</summary>
        public static void LevelResume(int level, string mode, int attempt, float timeSec, int size)
        {
            Attempt = Mathf.Max(1, attempt);
            Event("level_resume", "level", level, "mode", mode, "attempt", Attempt, "time_sec", Mathf.RoundToInt(timeSec), "size", size);
            SaveProgress(level, mode, timeSec, 0f, size, 0);
        }

        public static void GoalReached(int level, string mode, float timeSec, int size) =>
            Event("goal_reached", "level", level, "mode", mode, "attempt", Attempt, "time_sec", Mathf.RoundToInt(timeSec), "size", size);

        /// <summary>One eat goal ("25 seashell_02") done: which goals hold players up, and when.</summary>
        public static void EatGoalDone(int level, string mode, int goal, string model, int target, float timeSec, int size) =>
            Event("eat_goal_done", "level", level, "mode", mode, "attempt", Attempt, "goal", goal, "model", model, "target", target,
                "time_sec", Mathf.RoundToInt(timeSec), "size", size);

        /// <summary>A power-up picked up in a match.</summary>
        public static void PowerUpPick(int level, string mode, string type, float timeSec, int size) =>
            Event("powerup_pick", "level", level, "mode", mode, "type", type, "time_sec", Mathf.RoundToInt(timeSec), "size", size);

        /// <summary>Seconds from launch to Home ready behind the loading screen (slow phones, first launch).</summary>
        public static void AppLoaded(float seconds, bool firstLaunch) =>
            Event("app_loaded", "load_sec", seconds, "first_launch", firstLaunch);

        public static void PlayerEaten(int level, string mode, float timeSec, int size, int killerSize) =>
            Event("player_eaten", "level", level, "mode", mode, "attempt", Attempt, "time_sec", Mathf.RoundToInt(timeSec), "size", size, "killer_size", killerSize);

        /// <summary>Only the milestone sizes are sent, to keep the event count low.</summary>
        public static void SizeUp(int level, string mode, int size, float timeSec)
        {
            if (System.Array.IndexOf(SizeMilestones, size) < 0) return;
            Event("size_up", "level", level, "mode", mode, "attempt", Attempt, "size", size, "time_sec", Mathf.RoundToInt(timeSec));
        }

        /// <param name="goalPcts">Progress of each eat goal (0..1), "g1_pct", "g2_pct"...; null on score levels.</param>
        /// <param name="eaten">Things the player swallowed; powerUps: power-ups picked up.</param>
        public static void LevelEnd(int level, string mode, bool win, int stars, int rank, float durationSec, float goalPct,
            int finalSize, int kills, int deaths, int coins, float fpsAvg, float[] goalPcts = null, int eaten = 0, int powerUps = 0)
        {
            PlayerPrefs.DeleteKey(KeyMatch);
            PlayerPrefs.Save();
            Event("level_end", "level", level, "mode", mode, "attempt", Attempt, "result", win ? "win" : "lose", "stars", stars,
                "rank", rank, "duration_sec", Mathf.RoundToInt(durationSec), "goal_pct", Mathf.RoundToInt(goalPct * 100f),
                "final_size", finalSize, "kills", kills, "deaths", deaths, "coins", coins, "fps_avg", Mathf.RoundToInt(fpsAvg),
                "g1_pct", GoalPct(goalPcts, 0), "g2_pct", GoalPct(goalPcts, 1), "eaten", eaten, "powerups", powerUps);
            if (coins > 0) EarnCoins(coins, "level_end");
            UserProperty("perf_tier", fpsAvg < 30f ? "lt30" : fpsAvg < 50f ? "30_50" : "50plus");
        }

        /// <summary>-1 when the level has no such goal (a score level, or one goal only).</summary>
        static int GoalPct(float[] pcts, int i) => pcts != null && i < pcts.Length ? Mathf.RoundToInt(Mathf.Clamp01(pcts[i]) * 100f) : -1;

        /// <summary>
        /// Progress of the running match, kept in PlayerPrefs (every few seconds and when the app goes to the
        /// background). If the app is closed mid-match it is still there at the next launch: that is the abandon.
        /// </summary>
        public static void SaveProgress(int level, string mode, float timeSec, float goalPct, int size, int deaths)
        {
            PlayerPrefs.SetString(KeyMatch, string.Join("|", level.ToString(Inv), mode, Attempt.ToString(Inv),
                Mathf.RoundToInt(timeSec).ToString(Inv), Mathf.RoundToInt(goalPct * 100f).ToString(Inv), size.ToString(Inv), deaths.ToString(Inv)));
            PlayerPrefs.Save();
        }

        /// <summary>The player left the match from the pause popup (HOME): a quit, not an abandon.</summary>
        public static void LevelQuit(int level, string mode, float timeSec, float goalPct, int size, int deaths)
        {
            ClearProgress();
            Event("level_quit", "level", level, "mode", mode, "attempt", Attempt, "time_sec", Mathf.RoundToInt(timeSec),
                "goal_pct", Mathf.RoundToInt(goalPct * 100f), "size", size, "deaths", deaths);
        }

        /// <summary>The match was left another way than finishing it (dev level switch): drop it without reporting.</summary>
        public static void ClearProgress() => PlayerPrefs.DeleteKey(KeyMatch);

        static void ReportAbandonedMatch()
        {
            var saved = PlayerPrefs.GetString(KeyMatch, "");
            PlayerPrefs.DeleteKey(KeyMatch);
            var p = saved.Split('|');
            if (p.Length < 7) return;
            int I(int i) => int.TryParse(p[i], NumberStyles.Integer, Inv, out var v) ? v : 0;
            Event("level_abandon", "level", I(0), "mode", p[1], "attempt", I(2), "time_sec", I(3), "goal_pct", I(4), "size", I(5), "deaths", I(6));
        }

        // ---------------------------------------------------------------- outside the match

        public static void Screen(string name) =>
            Log(FirebaseAnalytics.EventScreenView, new[] { new Parameter(FirebaseAnalytics.ParameterScreenName, name) }, name);

        /// <summary>Button pressed on the result screen: next / retry / home.</summary>
        public static void ResultAction(string action, int level, bool win, int stars) =>
            Event("result_action", "action", action, "level", level, "result", win ? "win" : "lose", "stars", stars);

        public static void DailyReward(int day, int coins)
        {
            Event("daily_reward_claim", "day", day, "coins", coins);
            EarnCoins(coins, "daily_reward");
        }

        static void EarnCoins(int coins, string source) => Log(FirebaseAnalytics.EventEarnVirtualCurrency, new[]
        {
            new Parameter(FirebaseAnalytics.ParameterVirtualCurrencyName, "coin"),
            new Parameter(FirebaseAnalytics.ParameterValue, coins),
            new Parameter("source", source),
        }, $"coin +{coins} {source}");

        public static void SpendCoins(int coins, string item) => Log(FirebaseAnalytics.EventSpendVirtualCurrency, new[]
        {
            new Parameter(FirebaseAnalytics.ParameterVirtualCurrencyName, "coin"),
            new Parameter(FirebaseAnalytics.ParameterValue, coins),
            new Parameter(FirebaseAnalytics.ParameterItemName, item),
        }, $"coin -{coins} {item}");

        /// <summary>Player properties used to filter reports (refreshed at launch and after each match).</summary>
        public static void UpdateUserProperties(int maxLevel)
        {
            int coins = Meta.Coins;
            int upgrades = Meta.Level(Meta.Upgrade.SpeedBoost) + Meta.Level(Meta.Upgrade.Magnet) + Meta.Level(Meta.Upgrade.TimeBonus);
            UserProperty("max_level", maxLevel.ToString(Inv));
            UserProperty("matches_played", PlayerPrefs.GetInt(KeyMatches, 0).ToString(Inv));
            UserProperty("coins_bucket", coins < 500 ? "0_500" : coins < 2000 ? "500_2k" : "2k_plus");
            UserProperty("skin", Meta.Skins[Meta.SelectedSkin].Name);
            UserProperty("upg_total", upgrades.ToString(Inv));
            UserProperty("haptics_on", Meta.HapticsOn ? "1" : "0");
            int ram = SystemInfo.systemMemorySize;
            UserProperty("ram_bucket", ram < 3000 ? "lt3gb" : ram < 5000 ? "3_5gb" : ram < 7000 ? "5_7gb" : "7gb_plus");
        }
    }
}
