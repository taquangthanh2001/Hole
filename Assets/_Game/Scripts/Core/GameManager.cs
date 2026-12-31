using System.Collections;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoleGame
{
    /// <summary>
    /// Game flow: load map and spawn the match -> Home over the live match (no joystick, holes wait) -> PLAY starts
    /// it in place -> result -> next level.
    /// </summary>
    public partial class GameManager : MonoBehaviour
    {
        enum State { Boot, Home, Loading, Playing, Result }

        [Header("Data")]
        [SerializeField] LevelDatabase m_levels;
        [Header("Scene refs")]
        [SerializeField] HoleManager m_holes;
        [SerializeField] HoleCameraController m_camera;
        [SerializeField] GameHUD m_hud;
        [SerializeField] WorldOverlay m_overlay;
        [SerializeField] MobileJoystick m_joystick;
        [SerializeField] HomeScreen m_home;
        [SerializeField] ResultScreen m_result;
        [SerializeField] GameObject m_hudRoot;
        [Tooltip("Vertex-animation materials; characters get matched to these by vertex count.")]
        [SerializeField] Material[] m_vatMaterials;

        const string KeyUnlocked = "hole.unlocked";
        /// <summary>Test mode: no timer, reaching the goal does not end the match (toggled from Tools/Hole Game).</summary>
        public const string KeyEndless = "hole.endless";

        State m_state = State.Boot;
        int m_selected;
        int m_unlocked;
        int m_loadedLevel = -1;
        Scene m_mapScene;
        MapRuntime m_map;
        LevelDef m_def;
        int m_goal;
        /// <summary>Eat-by-type goals of a classic level (null: the level asks for points).</summary>
        List<EatGoal> m_eatGoals;
        float m_goalDoneFraction, m_nextGoalCheck;
        bool EatMode => m_eatGoals != null;
        float m_timeLeft;
        bool m_almostShown, m_halfwayShown;
        bool m_endless, m_goalShown;
        bool m_warn30Shown;
        LevelMode m_mode;
        float m_matchTime;
        // Combo: swallows chained within ComboWindow seconds of each other.
        int m_combo;
        float m_lastSwallowTime;
        const float ComboWindow = 0.75f;
        const int ComboStep = 10, ComboBonus = 5;
        /// <summary>Lowest goal a Classic / Solo level asks for (the city permitting).</summary>
        public static int MinGoal = 210;
        /// <summary>
        /// Shortest round. Was 300 s (reference video plays 9 minutes, goals grew with it); now 0: every level runs for the
        /// time its row in the level Excel gives (LevelDef.TimeLimit, 120 s on levels 1-10).
        /// </summary>
        public static float LongRoundSeconds = 0f;
        float RoundSeconds => Mathf.Max(m_def.TimeLimit, LongRoundSeconds);
        /// <summary>Stars by final score / goal: 2 stars from x1.25, 3 from x1.6 (Classic: 3 also needs #1).</summary>
        public static float TwoStarGoal = 1.25f, ThreeStarGoal = 1.6f;
        float m_nextLeftCheck;
        const float SizeEndDelay = 10f;
        float m_sizeEndAt = -1f;      // when the round ends after the hole reached TrainArmSize (10 s later, asked 2026-12-07)

        LiveLeaderboard m_leaderboard;
        // Analytics: deaths, frames and wall-clock start of the running match, next progress save.
        int m_deaths, m_matchFrames;
        float m_matchStartReal, m_nextProgressSave;
        int m_lastStars;
        PowerUps m_powerUps;
        /// <summary>Saved match waiting on Home (CONTINUE), or null.</summary>
        MatchSave m_resume;
        /// <summary>The match on screen behind Home: ready to start (PLAY / CONTINUE), and the save it came from.</summary>
        bool m_prepared;
        MatchSave m_preparedResume;
        string m_hint;

        public static GameManager Instance { get; private set; }
        static AudioManager Sfx => AudioManager.Instance;
        OccluderFader m_fader;
        OccluderFader Fader
        {
            get
            {
                if (!m_fader && !m_camera.TryGetComponent(out m_fader)) m_fader = m_camera.gameObject.AddComponent<OccluderFader>();
                return m_fader;
            }
        }
        RenderCuller m_culler;
        RenderCuller Culler
        {
            get
            {
                if (!m_culler && !m_camera.TryGetComponent(out m_culler)) m_culler = m_camera.gameObject.AddComponent<RenderCuller>();
                return m_culler;
            }
        }

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = false;
            GameLayers.ConfigureCollisionMatrix();
            PerfMonitor.Create();
            m_unlocked = Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlocked, 0), 0, m_levels.Levels.Count - 1);
            m_selected = m_unlocked;
            m_resume = MatchSave.Load();
            if (m_resume != null && (m_resume.Level < 0 || m_resume.Level > m_unlocked)) DropSave();
            if (m_resume != null && NoResumeInEditor) DropSave();
            if (m_resume != null) m_selected = m_resume.Level;

            // Runtime-built additions: live ranking in the HUD, power-ups, shop / daily reward on Home.
            m_leaderboard = LiveLeaderboard.Create(m_hudRoot.transform);
            m_powerUps = new GameObject("PowerUps").AddComponent<PowerUps>();
            m_powerUps.Collected += OnPowerUp;
            Meta.Changed += () =>
            {
                if (m_state != State.Home) return;
                RefreshHome();
                // A skin bought or equipped in the shop shows on the hole waiting behind Home.
                m_holes.ApplyPlayerSkin();
            };

            m_home.OnPlay += () =>
            {
                Sfx?.Click();
                if (m_preparedResume == null && GameplayVFXProfile.I.Intro.Enabled) StartCoroutine(IntroFromHome());
                else StartMatch();
            };
            m_home.OnSound += () => { if (Sfx) { Sfx.Muted = !Sfx.Muted; Sfx.Click(); } RefreshHome(); };
            m_home.OnBrowse += d =>
            {
                if (m_state != State.Home) return;
                Sfx?.Click();
                int next = Mathf.Clamp(m_selected + d, 0, Mathf.Min(m_unlocked, m_levels.Levels.Count - 1));
                if (next == m_selected) return;
                m_selected = next;
                StartCoroutine(HomeRoutine());
            };
            m_result.OnPrimary += () =>
            {
                Sfx?.Click();
                GameAnalytics.ResultAction(m_lastWin ? "next" : "retry", m_selected + 1, m_lastWin, m_lastStars);
                OnResultPrimary();
            };
            m_result.OnHome += () =>
            {
                Sfx?.Click();
                GameAnalytics.ResultAction("home", m_selected + 1, m_lastWin, m_lastStars);
                StartCoroutine(HomeRoutine());
            };
            m_holes.OnHoleKilled += HandleKill;
            m_hud.HomeButton.onClick.AddListener(QuitToHome);
            m_transition = HoleTransition.Create(transform);
            var movement = gameObject.AddComponent<HoleMovementController>();
            TestButtons.Create(gameObject); // TEMPORARY test buttons in every build
            m_intro = m_camera.gameObject.AddComponent<GameplayIntroCameraController>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<GameplayVFXDebugPanel>();
            GameplayCalibrationPanel.Create(gameObject, m_joystick, movement, m_camera);
            GameplayDebugOverlay.Create(gameObject, m_joystick, m_camera);
#endif
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            DevPerfRun.Create(gameObject);
#endif
            GameAnalytics.Init();
            GameAnalytics.UpdateUserProperties(m_unlocked + 1);
        }

        /// <summary>Mode name sent with every match event.</summary>
        string AnalyticsMode => m_mode switch
        {
            LevelMode.Battle => "battle",
            LevelMode.Solo => "solo",
            _ => EatMode ? "classic_eat" : "classic_score",
        };

        float MatchElapsed => m_matchTime - Mathf.Max(0f, m_timeLeft);

        float GoalProgress(Hole player) =>
            EatMode ? EatProgress(out _, out _) : m_goal > 0 && player ? player.Score / (float)m_goal : 0f;

        void SaveMatchProgress()
        {
            var player = m_holes.Player;
            GameAnalytics.SaveProgress(m_selected + 1, AnalyticsMode, MatchElapsed, GoalProgress(player), player ? player.SizeLevel : 1, m_deaths);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && m_state == State.Playing)
            {
                SaveMatchProgress();
                SaveMatch();
            }
        }

        void OnApplicationQuit()
        {
            if (m_state == State.Playing) SaveMatch();
        }

        // ---------------------------------------------------------------- continue a match

        MatchSave ResumeFor(int level) => m_resume != null && m_resume.Level == level ? m_resume : null;

        void DropSave()
        {
            m_resume = null;
            MatchSave.Delete();
        }

        /// <summary>Writes the running match so Home can offer CONTINUE (app to background or closed, HOME from pause).</summary>
        /// <summary>Editor only (Tools/Hole Dev/No Continue In Editor): every Play starts a fresh match, no CONTINUE.</summary>
        public const string NoResumeKey = "hole.dev.noResume";
#if UNITY_EDITOR
        static bool NoResumeInEditor => UnityEditor.EditorPrefs.GetBool(NoResumeKey, false);
#else
        static bool NoResumeInEditor => false;
#endif

        void SaveMatch()
        {
            if (NoResumeInEditor) return;
            var player = m_holes.Player;
            if (m_state != State.Playing || m_map == null || !player) return;
            var save = new MatchSave
            {
                Level = m_selected,
                Scene = m_def.SceneName,
                EdibleCount = m_map.Edibles.Count,
                Attempt = GameAnalytics.Attempt,
                Goal = m_goal,
                TimeLeft = m_timeLeft,
                MatchTime = m_matchTime,
                GoalDoneFraction = m_goalDoneFraction,
                GoalShown = m_goalShown,
                HalfwayShown = m_halfwayShown,
                AlmostShown = m_almostShown,
                Warn30Shown = m_warn30Shown,
                Deaths = m_deaths,
                Player = SaveHole(player),
            };
            foreach (var h in m_holes.Holes)
                if (h && !h.IsPlayer) save.Bots.Add(SaveHole(h));
            foreach (var e in m_map.Edibles)
            {
                if (!e) continue;
                // Still dropping: it is gone, its points are not worth the bookkeeping.
                if (e.Current == Edible.State.Eaten || e.Current == Edible.State.Falling) save.Eaten.Add(e.SaveKey);
                else if (e.IsGolden) save.Golden.Add(e.SaveKey);
            }
            if (m_eatGoals != null)
                foreach (var g in m_eatGoals)
                {
                    save.GoalCounts.Add(g.Count);
                    save.GoalTargets.Add(g.Target);
                }
            save.Write();
            m_resume = save;
        }

        static HoleSave SaveHole(Hole h) => new HoleSave
        {
            Name = h.DisplayName,
            Position = h.Position,
            Score = h.Score,
            Xp = h.Xp,
            Kills = h.Kills,
            Skill = h.TryGetComponent<BotBrain>(out var brain) ? brain.Skill : 0f,
            SpeedLeft = Mathf.Max(0f, h.SpeedBoostUntil - Time.time),
            MagnetLeft = Mathf.Max(0f, h.MagnetUntil - Time.time),
        };

        static void RestoreHole(Hole h, HoleSave s)
        {
            h.Restore(s.Position, s.Score, s.Xp, s.Kills);
            if (s.SpeedLeft > 0f) h.SpeedBoostUntil = Time.time + s.SpeedLeft;
            if (s.MagnetLeft > 0f) h.MagnetUntil = Time.time + s.MagnetLeft;
        }

        /// <summary>Hides what was eaten; whatever stood on an eaten floor comes down, as it did when the floor went.</summary>
        void RestoreEaten(MatchSave s)
        {
            var byKey = EdiblesByKey();
            var groups = new HashSet<EdibleGroup>();
            int missing = 0;
            foreach (var key in s.Eaten)
            {
                var e = TakeByKey(byKey, key);
                if (!e) { missing++; continue; }
                if (e.Group != null) groups.Add(e.Group);
                e.MarkEaten();
            }
            foreach (var g in groups) g.WakeAll();
            if (missing > 0) Debug.Log($"[Game] Continue: {missing} of {s.Eaten.Count} eaten items not on the map");
        }

        List<Edible> SavedGolden(MatchSave s)
        {
            var byKey = EdiblesByKey();
            var list = new List<Edible>();
            foreach (var key in s.Golden)
            {
                var e = TakeByKey(byKey, key);
                if (e && e.Current != Edible.State.Eaten) list.Add(e);
            }
            return list;
        }

        /// <summary>Items by SaveKey; two items can share one (same model at the same spot), each is taken once.</summary>
        Dictionary<string, Queue<Edible>> EdiblesByKey()
        {
            var byKey = new Dictionary<string, Queue<Edible>>();
            foreach (var e in m_map.Edibles)
            {
                if (!e || e.SaveKey == null) continue;
                if (!byKey.TryGetValue(e.SaveKey, out var q)) byKey[e.SaveKey] = q = new Queue<Edible>();
                q.Enqueue(e);
            }
            return byKey;
        }

        static Edible TakeByKey(Dictionary<string, Queue<Edible>> byKey, string key) =>
            key != null && byKey.TryGetValue(key, out var q) && q.Count > 0 ? q.Dequeue() : null;

        /// <summary>Model name and spawn position (10 cm grid): the same item at every load of the map.</summary>
        static string EdibleKey(Edible e)
        {
            var p = e.transform.position;
            return $"{e.name}@{Mathf.RoundToInt(p.x * 10f)},{Mathf.RoundToInt(p.y * 10f)},{Mathf.RoundToInt(p.z * 10f)}";
        }

        /// <summary>Same seed at every load of a level: the map's random picks (traffic models, props) mostly repeat,
        /// so a continued match finds its moving items where they were spawned.</summary>
        static int MapSeed(int index) => 9173 + index * 7919;

        // ---------------------------------------------------------------- pause / back to home

        bool m_paused;

        /// <summary>HUD home button or Android back: freezes the match and asks resume / home.</summary>
        void OpenPause()
        {
            if (m_state != State.Playing || m_paused) return;
            Sfx?.Click();
            m_paused = true;
            Time.timeScale = 0f;
            m_joystick.ResetStick();
            GameAnalytics.Screen("pause");
            m_hud.ShowPause(ClosePause, QuitToHome);
        }

        void ClosePause() => ClosePause(null);

        void ClosePause(System.Action hidden)
        {
            Sfx?.Click();
            m_paused = false;
            Time.timeScale = 1f;
            m_hud.HidePause(hidden);
        }

        void QuitToHome()
        {
            if (m_state != State.Playing) return;
            var player = m_holes.Player;
            SaveMatch();
            GameAnalytics.LevelQuit(m_selected + 1, AnalyticsMode, MatchElapsed, GoalProgress(player), player ? player.SizeLevel : 1, m_deaths);
            m_holes.Running = false;
            PerfMonitor.Playing = false;
            m_joystick.ResetStick();
            if (player) player.MoveInput = Vector2.zero;
            // The match stays on screen as it is, frozen behind Home: CONTINUE picks it up with no reload.
            m_prepared = true;
            m_preparedResume = m_resume;
            m_state = State.Home;
            // After the state change: with no popup open the callback runs at once. From the pause popup the HUD goes
            // once it has animated out, unless CONTINUE already brought the match back.
            ClosePause(() => { if (m_state != State.Playing) m_hudRoot.SetActive(false); });
            RefreshHome();
            GameAnalytics.Screen("home");
        }

        // ---------------------------------------------------------------- level change wipe

        HoleTransition m_transition;

        /// <summary>Where the wipe closes and opens: on the player's hole, or the screen centre without one.</summary>
        Vector2 WipePoint()
        {
            var player = m_holes.Player;
            return HoleTransition.ScreenPoint(player ? player.Position : (Vector3?)null);
        }

        string WipeTitle(int index) => $"LEVEL {index + 1}";

        string WipeSubtitle(int index) => m_levels.Levels[index].DisplayName;

        IEnumerator Start()
        {
            m_hudRoot.SetActive(false);
            m_result.Hide();
            m_home.Hide();
#if UNITY_EDITOR
            // Level Designer "Play This Level": jump straight into that map.
            var devScene = PlayerPrefs.GetString("hole.dev.playScene", "");
            if (!string.IsNullOrEmpty(devScene))
            {
                PlayerPrefs.DeleteKey("hole.dev.playScene");
                int idx = m_levels.Levels.FindIndex(l => l.SceneName == devScene);
                if (idx >= 0)
                {
                    m_selected = idx;
                    yield return PrepareMatch(idx, null);
                    StartMatch();
                    yield break;
                }
            }
#endif
            // First map load: the Loading screen is on top until Home is ready, no wipe.
            yield return HomeRoutine(false);
        }

        // ---------------------------------------------------------------- flow

        /// <summary>Home over the live match of the selected level: map loaded, holes spawned and waiting, no joystick.</summary>
        GameplayIntroCameraController m_intro;

        /// <summary>PLAY on a new match: Home goes, the view rises and flies back in, then the match starts.</summary>
        IEnumerator IntroFromHome()
        {
            m_state = State.Loading;
            m_home.Hide(true);
            yield return m_intro.Play(true);
            m_state = State.Home;
            StartMatch();
        }

        IEnumerator HomeRoutine(bool wipe = true)
        {
            if (m_state == State.Loading) yield break;
            m_state = State.Loading;
            m_holes.Running = false;
            if (wipe) yield return m_transition.Close(WipePoint(), WipeTitle(m_selected), WipeSubtitle(m_selected));
            m_result.Hide();
            m_hudRoot.SetActive(false);
            yield return PrepareMatch(m_selected, ResumeFor(m_selected));
            m_state = State.Home;
            RefreshHome();
            GameAnalytics.Screen("home");
            if (wipe) yield return m_transition.Open(WipePoint());
        }

        /// <summary>Result NEXT / RETRY: a fresh match straight away (no Home in between).</summary>
        IEnumerator PlayRoutine(int index)
        {
            if (m_state == State.Loading) yield break;
            m_state = State.Loading;
            yield return m_transition.Close(WipePoint(), WipeTitle(index), WipeSubtitle(index));
            m_home.Hide();
            m_result.Hide();
            yield return PrepareMatch(index, null);
            if (GameplayVFXProfile.I.Intro.Enabled)
            {
                // Still behind the wipe, so the jump to the aerial view does not show. The fly-in runs as it opens.
                m_state = State.Loading;
                m_intro.JumpToAerial();
                StartCoroutine(m_transition.Open(WipePoint()));
                yield return m_intro.Play(false);
                m_state = State.Home;
                StartMatch();
            }
            else
            {
                StartMatch();
                yield return m_transition.Open(WipePoint());
            }
        }

        void RefreshHome()
        {
            var def = m_levels.Levels[m_selected];
            m_home.Show(m_selected, m_unlocked, m_levels.Levels.Count, ModeLabel(def.Mode) + def.DisplayName, Meta.Coins, !(Sfx && Sfx.Muted));
            m_home.SetPlayLabel(ResumeFor(m_selected) != null ? "CONTINUE" : "PLAY");
        }

        static string ModeLabel(LevelMode mode) => mode switch
        {
            LevelMode.Battle => "<color=#FF6B6B>BATTLE</color>  ",
            LevelMode.Solo => "<color=#7CFF4F>SOLO</color>  ",
            _ => "",
        };

        /// <summary>
        /// Loads the map if needed and sets the match up (goal, timer, holes, power-ups) without starting it:
        /// holes stay still until StartMatch. A saved match (resume) is put back as it was.
        /// </summary>
        IEnumerator PrepareMatch(int index, MatchSave resume)
        {
            m_state = State.Loading;
            m_prepared = false;
            if (m_loadedLevel != index || m_map == null || m_holes.Holes.Count > 0)
                yield return LoadLevelMap(index);

            m_def = m_levels.Levels[index];
            // The level now uses another map: the save does not belong to it, start over.
            if (resume != null && resume.Scene != m_def.SceneName)
            {
                Debug.LogWarning("[Game] Saved match is for another map, starting a new one");
                resume = null;
                DropSave();
            }
            m_mode = m_def.Mode;
            m_eatGoals = null;
            m_goalDoneFraction = 0f;
            string hint = null;
            switch (m_mode)
            {
                case LevelMode.Solo:
                    // No rivals: eat a share of the whole city.
                    m_goal = DebugGoalOverride ?? Mathf.RoundToInt(Mathf.Max(MinGoal, Mathf.Min(m_map.TotalScore * SoloShare, m_map.TotalScore * 0.8f)) / 10f) * 10;
                    hint = $"<color=#7CFF4F>Solo!</color> Eat <color=#7CFF4F>{Mathf.RoundToInt(SoloShare * 100)}%</color> of the city!";
                    break;
                case LevelMode.Battle:
                    m_goal = 0;
                    hint = "<color=#FF6B6B>Battle!</color> Be <color=#FFD84A>#1</color> when time runs out!";
                    break;
                default:
                    // Later levels ask for more: x1 on level 1 up to x1.25 from level 21 (playtests finished L11 with 73% of the time left),
                    // but never more than 1.4x a fair share of the city's base score: every bot eats from the same pool
                    // (kills, gold and combos add on top of it; L11 autopilot runs ended at 300-500 against 5 bots).
                    // Never under MinGoal (a round lasts the whole timer now, an easy goal left nothing to chase),
                    // unless the city is too small for it: then 1.6x a fair share is the most it asks.
                    float ramp = 1f + 0.0125f * Mathf.Min(index, 20);
                    float cap = Mathf.Min(0.7f, 1.4f / (m_def.Bots + 1)) * m_map.TotalScore;
                    float floor = Mathf.Min(MinGoal, Mathf.Min(0.8f, 1.6f / (m_def.Bots + 1)) * m_map.TotalScore);
                    // The level's goal was tuned for its own timer: scale it to the longer round.
                    float lengthen = RoundSeconds / Mathf.Max(1f, m_def.TimeLimit);
                    m_goal = DebugGoalOverride ?? Mathf.Max(30, Mathf.RoundToInt(Mathf.Max(floor, Mathf.Min(m_def.Goal * ramp * lengthen, cap)) / 10f) * 10);
                    // Original game: most levels are "eat N of these" rather than a score.
                    if (!m_def.ScoreGoal && !DebugGoalOverride.HasValue)
                    {
                        // The level Excel's goals ("eat 25 seashell_02, 20 beach_ball_02") when it gives them.
                        m_eatGoals = m_def.GoalModels != null && m_def.GoalModels.Count > 0
                            ? EatGoals.FromModels(m_map, m_def.GoalModels, m_def.GoalCounts) : null;
                        if (m_eatGoals == null) m_eatGoals = EatGoals.Build(m_map, index, m_def.Bots);
                        if (m_eatGoals.Count == 0) m_eatGoals = null;
                        else
                        {
                            foreach (var g in m_eatGoals) g.Icon = IconRenderer.For(EatGoals.Sample(g));
                            hint = "Eat " + string.Join(", ", m_eatGoals.Select(g => $"<color=#7CFF4F>{g.Target} {g.Label}</color>")) + "!";
                        }
                    }
                    break;
            }
            m_timeLeft = m_matchTime = RoundSeconds;
            m_eatenCount = m_powerUpCount = 0;
            m_almostShown = m_halfwayShown = m_goalShown = m_warn30Shown = false;
            m_sizeEndAt = -1f;
            SetupFinale();
            m_combo = 0;
            m_endless = PlayerPrefs.GetInt(KeyEndless, 0) == 1;
            if (resume != null)
            {
                m_goal = resume.Goal;
                if (m_eatGoals != null)
                    for (int i = 0; i < m_eatGoals.Count && i < resume.GoalCounts.Count; i++)
                    {
                        m_eatGoals[i].Count = resume.GoalCounts[i];
                        m_eatGoals[i].Target = resume.GoalTargets[i];
                    }
                m_timeLeft = resume.TimeLeft;
                m_matchTime = resume.MatchTime;
                m_goalDoneFraction = resume.GoalDoneFraction;
                m_goalShown = resume.GoalShown;
                m_halfwayShown = resume.HalfwayShown;
                m_almostShown = resume.AlmostShown;
                m_warn30Shown = resume.Warn30Shown;
                // Before the holes spawn: spawn points look for food that is still there.
                RestoreEaten(resume);
                hint = "<color=#7CFF4F>Welcome back!</color> " + (hint ?? $"Get <color=#7CFF4F>{m_goal} points</color>!");
            }

            if (m_def.UseSpawn) m_map.SetPlayerStart(new Vector3(m_def.Spawn.x, 0f, m_def.Spawn.y));
            var player = m_holes.SpawnHole(true, 0, 1);
            if (resume != null) RestoreHole(player, resume.Player);
            player.OnAte += OnPlayerAte;
            player.OnSwallowed += OnPlayerSwallowed;
            HoleWake.Attach(player);
            HoleDirectionArrow.Attach(player);
            player.OnSizeUp += (h, lvl) =>
            {
                if (m_state != State.Playing) return;
                // Reference video: gold "Size N" + rising arrows, a warm glow blooming round the rim, sparkles.
                m_overlay.SizeUp(h, lvl);
                SwallowEventDispatcher.RaiseSizeUp(h, lvl);
                h.FlashGrowth();
                SizeUpGlow.Play(h);
                Fx.I.Ring(h.Position, Color.Lerp(h.Color, SizeUpGlow.GlowColor, 0.6f), h.Radius, 32, 7f + h.Radius);
                for (int i = 0; i < 10; i++)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    var at = h.Position + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * h.Radius * Random.Range(1.05f, 1.5f);
                    Fx.I.Burst(at, SizeUpGlow.GlowColor, 1, 1.5f, 0.35f + h.Radius * 0.08f, 0.8f);
                }
                Haptics.Play("size up");
                Sfx?.SizeUp();
                GameAnalytics.SizeUp(m_selected + 1, AnalyticsMode, lvl, MatchElapsed);
            };
            int bots = resume != null ? resume.Bots.Count : m_mode == LevelMode.Solo ? 0 : m_def.Bots;
            for (int i = 0; i < bots; i++)
            {
                var bot = m_holes.SpawnHole(false, i, Mathf.Max(1, m_def.BotStartLevel + Random.Range(-1, 1)));
                HoleWake.Attach(bot);
                float skill = Mathf.Clamp01(m_def.BotSkill + Random.Range(-0.15f, 0.15f));
                if (resume != null)
                {
                    var saved = resume.Bots[i];
                    bot.DisplayName = saved.Name;
                    skill = saved.Skill;
                    RestoreHole(bot, saved);
                }
                bot.gameObject.AddComponent<BotBrain>().Init(bot, m_holes, skill);
            }
            m_camera.Target = player;
            m_camera.Snap();
            Fader.Target = player;
            Fader.Map = m_map;
            Culler.Bind(m_map);
            PerfMonitor.Level = $"L{index + 1}";
            PerfMonitor.Player = player;
            PerfMonitor.Culler = Culler;
            PerfMonitor.Map = m_map;
            m_overlay.Bind(m_holes, m_camera.GetComponent<Camera>());
            m_leaderboard.Bind(m_mode == LevelMode.Solo ? null : m_holes);
            m_powerUps.Begin(m_holes, m_camera.GetComponent<Camera>(), !m_endless, resume != null ? SavedGolden(resume) : null);
            m_deaths = resume != null ? resume.Deaths : 0;
            m_hint = hint;
            m_preparedResume = resume;
            m_prepared = true;
            // Done loading: the match waits (behind Home, or for StartMatch right away after a result).
            m_state = State.Home;
        }

        void FadeInHud()
        {
            if (!m_hudRoot.TryGetComponent<CanvasGroup>(out var group)) group = m_hudRoot.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            DG.Tweening.DOTween.To(() => group.alpha, v => group.alpha = v, 1f, 0.35f).SetUpdate(true).SetLink(m_hudRoot);
        }

        /// <summary>PLAY / CONTINUE: the match behind Home starts where it stands, joystick and HUD on.</summary>
        void StartMatch()
        {
            if (!m_prepared || m_state == State.Loading || m_state == State.Playing) return;
            var resume = m_preparedResume;
            m_prepared = false;
            m_preparedResume = null;
            if (resume == null) DropSave();
            var player = m_holes.Player;
            m_home.Hide(true);
            m_result.Hide();
            m_hudRoot.SetActive(true);
            m_joystick.ResetStick();
            m_hud.Begin($"LEVEL {m_selected + 1}", m_goal, m_hint);
            m_hud.SetEatGoals(m_eatGoals);
            if (m_endless) m_hud.SetTimeText("--:--"); else m_hud.SetTime(m_timeLeft);
            m_hud.SetKills(player.Kills);
            Sfx?.PlayMusic(true);
            m_holes.Running = true;
            m_state = State.Playing;
            FadeInHud();
            SwallowEventDispatcher.RaiseGameplayStarted();
            PerfMonitor.Playing = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DebugAutopilot) DebugSetAutopilot(true);
#endif
            m_matchFrames = 0;
            m_matchStartReal = Time.realtimeSinceStartup;
            m_nextProgressSave = Time.time + 10f;
            if (resume != null) GameAnalytics.LevelResume(m_selected + 1, AnalyticsMode, resume.Attempt, MatchElapsed, player.SizeLevel);
            else GameAnalytics.LevelStart(m_selected + 1, AnalyticsMode, m_def.SceneName, player.SizeLevel, Meta.Skins[Meta.SelectedSkin].Name);
        }

        IEnumerator LoadLevelMap(int index)
        {
            m_overlay.Clear();
            m_powerUps.Clear();
            Fx.I.Clear();
            Fader.ResetAll();
            Fader.Target = null;
            Culler.ResetAll();
            PerfMonitor.Playing = false;
            m_holes.Clear();
            m_camera.Target = null;
            Debug.Log($"[Game] Loading level {index}");
            if (m_mapScene.IsValid() && m_mapScene.isLoaded)
            {
                SceneManager.SetActiveScene(gameObject.scene);
                var unload = SceneManager.UnloadSceneAsync(m_mapScene);
                while (unload != null && !unload.isDone) yield return null;
            }
            m_map = null;
            WaterShore.Clear();
            NightMode.Clear();
            LevelGrowth.Clear();

            var def = m_levels.Levels[index];
            var op = SceneManager.LoadSceneAsync(def.SceneName, LoadSceneMode.Additive);
            if (op == null) { Debug.LogError($"[Game] Cannot load scene {def.SceneName} (missing from Build Settings?)"); yield break; }
            while (!op.isDone) yield return null;
            m_mapScene = SceneManager.GetSceneByName(def.SceneName);
            SceneManager.SetActiveScene(m_mapScene);
            Random.InitState(MapSeed(index));
            // Fixed points per item level and growth table, when the level has them (design sheet test level).
            Edible.FixedItemPoints = def.PointLevels != null && def.PointLevels.Count > 0
                ? def.PointLevels.Select((l, k) => (l, v: k < def.PointValues.Count ? def.PointValues[k] : 1)).GroupBy(x => x.l).ToDictionary(g => g.Key, g => g.First().v)
                : null;
            LevelGrowth.FixedXp = def.GrowthPoints != null && def.GrowthPoints.Count > 0 ? def.GrowthPoints.ToArray() : null;
            LevelGrowth.FixedWidths = def.HoleSizes != null && def.HoleSizes.Count > 0 ? def.HoleSizes.ToArray() : null;
            m_map = MapRuntime.Build(m_mapScene, m_vatMaterials);
            Random.InitState(System.Environment.TickCount);
            foreach (var e in m_map.Edibles) if (e) e.SaveKey = EdibleKey(e);
            if (def.FreeRoam) m_map.EnableFreeRoam();
            WaterShore.Apply(m_map);
            NightMode.Apply(m_map, m_camera.GetComponent<Camera>(), def.Night);
            // Before any hole exists: on generated levels the hole sizes come from the item levels.
            LevelGrowth.Apply(m_map);
            m_holes.Setup(m_map);
            EnsureSunShadows();
            m_loadedLevel = index;
            yield return Resources.UnloadUnusedAssets();
            System.GC.Collect();
        }

        /// <summary>
        /// The ripped maps ship without shadow settings: make sure one directional light casts soft shadows
        /// (the map shader tints them, so full strength still looks soft). Creates a sun if the map has none.
        /// </summary>
        void EnsureSunShadows()
        {
            Light sun = RenderSettings.sun;
            if (!sun)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional && l.isActiveAndEnabled) { sun = l; break; }
            if (!sun)
            {
                var go = new GameObject("Sun");
                SceneManager.MoveGameObjectToScene(go, m_mapScene);
                go.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1f;
            }
            // The lowest quality level has shadows off; shadows are part of the look, so force them on.
            if (QualitySettings.shadows == ShadowQuality.Disable) QualitySettings.shadows = ShadowQuality.All;
            // Hard shadows (2026-12-30, user's choice): soft filtering cost ~40% of the frame on a Redmi Note 13
            // at hole size 7 (17 -> 26 fps; 31 with MSAA off in GamePipeline.asset).
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.6f;
            sun.shadowNormalBias = 0.6f;
            RenderSettings.sun = sun;

            // Most ripped renderers come with casting off: props and buildings cast, flat ground pieces don't.
            foreach (var root in m_mapScene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    bool flat = r.bounds.size.y < 0.25f || r.gameObject.layer == GameLayers.Ground;
                    r.shadowCastingMode = flat ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
        }

        void OnResultPrimary()
        {
            if (m_lastWin) m_selected = Mathf.Min(m_selected + 1, m_levels.Levels.Count - 1);
            StartCoroutine(PlayRoutine(m_selected));
        }

        bool m_lastWin;

        IEnumerator EndRoutine(bool win)
        {
            m_state = State.Result;
            DropSave();
            m_holes.Running = false;
            PerfMonitor.Playing = false;
            m_joystick.ResetStick();
            var player = m_holes.Player;
            if (player) player.MoveInput = Vector2.zero;
            int rank = m_leaderboard.PlayerRank;
            int stars = win ? StarsFor(player) : 0;

            if (win) Sfx?.Win(); else Sfx?.Lose();
            if (win)
            {
                m_hud.ShowBanner(m_mode == LevelMode.Battle ? "VICTORY!" : "LEVEL COMPLETE!", 1.4f);
                if (player) Fx.I.Ring(player.Position, player.Color, player.Radius, 48, 12f + player.Radius);
                Time.timeScale = 0.4f;
                yield return new WaitForSecondsRealtime(1.2f);
                Time.timeScale = 1f;
            }
            else
            {
                m_hud.ShowBanner(m_mode == LevelMode.Battle ? $"YOU FINISHED #{rank}" : "TIME'S UP!", 1.2f);
                yield return new WaitForSecondsRealtime(1.2f);
            }

            m_lastWin = win;
            int reward = 0;
            if (win)
            {
                // Base reward scaled by stars (1 star = 60%, 3 stars = 140%) plus kills.
                reward = Mathf.RoundToInt(m_def.CoinReward * (0.2f + 0.4f * stars)) + (player ? player.Kills * 10 : 0);
                Meta.Coins += reward;
                if (m_selected == m_unlocked && m_unlocked < m_levels.Levels.Count - 1) m_unlocked++;
                PlayerPrefs.SetInt(KeyUnlocked, m_unlocked);
                PlayerPrefs.Save();
            }
            m_hudRoot.SetActive(false);
            m_lastStars = stars;
            float realSecs = Mathf.Max(1f, Time.realtimeSinceStartup - m_matchStartReal);
            GameAnalytics.LevelEnd(m_selected + 1, AnalyticsMode, win, stars, rank, MatchElapsed, GoalProgress(player),
                player ? player.SizeLevel : 1, player ? player.Kills : 0, m_deaths, reward, m_matchFrames / realSecs,
                m_eatGoals?.Select(g => g.Target > 0 ? g.Count / (float)g.Target : 0f).ToArray(), m_eatenCount, m_powerUpCount);
            GameAnalytics.UpdateUserProperties(m_unlocked + 1);
            GameAnalytics.Screen("result");
            int score = player ? player.Score : 0;
            string sub = win
                ? $"Score {score}  •  Size {player.SizeLevel}  •  Kills {player.Kills}"
                : m_mode == LevelMode.Battle ? $"You finished #{rank} with {score} points"
                : EatMode ? $"Goals done: {m_eatGoals.Count(g => g.Done)}/{m_eatGoals.Count}"
                : $"You reached {score}/{m_goal} points";
            string title = m_mode == LevelMode.Battle ? (win ? "Victory!" : rank == 2 ? "So Close!" : $"#{rank} Place")
                : win && m_mode == LevelMode.Classic && rank > 1 && !EatMode ? "Goal Reached!" : null;
            if (win && EatMode && stars < 3) sub += "\n<size=80%><color=#FFD84A>Finish the goals sooner for 3 stars</color></size>";
            else if (win && m_mode == LevelMode.Classic && rank > 1) sub += $"\n<size=80%><color=#FFD84A>Finish #1 for 3 stars</color></size>";
            else if (win && m_mode != LevelMode.Battle && stars < 3)
                sub += $"\n<size=80%><color=#FFD84A>Score {Mathf.CeilToInt(m_goal * ThreeStarGoal)} for 3 stars</color></size>";
            float goalProgress = win || m_mode == LevelMode.Battle ? -1f : EatMode ? EatProgress(out _, out _) : score / (float)Mathf.Max(1, m_goal);
            if (!win && goalProgress >= 0.85f) title = "So Close!";
            m_result.Show(win, sub, reward, stars, title, goalProgress);
        }

        /// <summary>Items eaten towards all eat goals (each capped at its target) over the total asked.</summary>
        float EatProgress(out int got, out int need)
        {
            got = need = 0;
            foreach (var g in m_eatGoals) { got += Mathf.Min(g.Count, g.Target); need += g.Target; }
            return got / (float)Mathf.Max(1, need);
        }

        /// <summary>
        /// Bots eat goal items too: once a second, a goal never asks for more than is still on the map
        /// (the original game respawns them; lowering the count keeps every level winnable).
        /// </summary>
        void UpdateEatGoals()
        {
            if (Time.time < m_nextGoalCheck) return;
            m_nextGoalCheck = Time.time + 1f;
            foreach (var g in m_eatGoals)
                if (!g.Done) g.Target = Mathf.Max(1, Mathf.Min(g.Target, g.Count + EatGoals.Remaining(m_map, g)));
        }

        /// <summary>
        /// 1-3 stars: how far past the goal the player got by the end of the timer (rounds no longer stop at the
        /// goal), or the lead over the runner-up in a battle. Eat goals: how early they were all done.
        /// </summary>
        int StarsFor(Hole player)
        {
            if (EatMode) return m_goalDoneFraction >= EatThreeStarTimeLeft ? 3 : m_goalDoneFraction >= EatTwoStarTimeLeft ? 2 : 1;
            if (m_mode == LevelMode.Battle)
            {
                var rival = m_leaderboard.RunnerUp;
                float lead = player.Score / Mathf.Max(1f, rival ? rival.Score : 0f);
                return lead >= 1.5f ? 3 : lead >= 1.2f ? 2 : 1;
            }
            float over = player.Score / (float)Mathf.Max(1, m_goal);
            int stars = over >= ThreeStarGoal ? 3 : over >= TwoStarGoal ? 2 : 1;
            // Reaching the goal while a rival out-scores you is a pass, not a perfect run.
            if (m_mode == LevelMode.Classic && m_leaderboard.PlayerRank > 1) stars = Mathf.Min(stars, 2);
            return stars;
        }

        // ---------------------------------------------------------------- debug hooks (used by editor dev tools)

        public string DebugState => m_state.ToString();
        /// <summary>First map loaded and Home (or a match already) on screen: the Loading scene waits for it.</summary>
        public bool IsReady => m_state != State.Boot && m_state != State.Loading;
        public HoleManager DebugHoles => m_holes;
        public LevelDef DebugDef => m_def;
        public int DebugGoal => m_goal;
        public List<EatGoal> DebugEatGoals => m_eatGoals;
        public string DebugLevelName => m_def != null ? $"L{m_selected + 1} {m_def.DisplayName} ({m_def.SceneName})" : "-";
        public float DebugTimeLeft => m_timeLeft;
        public Vector2? DebugInputOverride { get; set; }
        /// <summary>Calibration runs: replaces the level goal so a match always lasts the full timer.</summary>
        public static int? DebugGoalOverride { get; set; }

        /// <summary>Test builds: the AUTO button keeps the bot driving the player's hole in every match.</summary>
        public static bool DebugAutopilot;

        public void DebugSetAutopilot(bool on)
        {
            var p = m_holes.Player;
            if (!p) return;
            var brain = p.GetComponent<BotBrain>();
            if (on && !brain) p.gameObject.AddComponent<BotBrain>().Init(p, m_holes, 1f);
            if (!on && brain) Destroy(brain);
            if (!on) p.SpeedMultiplier = 1f;
        }

        /// <summary>Ends the running match now as a win or a loss (Tools/Hole Dev/End Match).</summary>
        public void DebugEnd(bool win)
        {
            if (m_state == State.Playing) StartCoroutine(EndRoutine(win));
        }

        public int DebugLevelCount => m_levels.Levels.Count;

        /// <summary>Test button (NEXT LV): plays the next level now, unlocking it; after the last one, level 1.</summary>
        public void DebugNextLevel()
        {
            int next = (m_selected + 1) % m_levels.Levels.Count;
            if (next > m_unlocked)
            {
                m_unlocked = next;
                PlayerPrefs.SetInt(KeyUnlocked, m_unlocked);
                PlayerPrefs.Save();
            }
            DebugPlay(next);
        }

        /// <summary>Test button (PREV LV): plays the level before this one now; before level 1, the last level.</summary>
        public void DebugPrevLevel() => DebugPlay((m_selected - 1 + m_levels.Levels.Count) % m_levels.Levels.Count);

        /// <summary>Test button: the level being played starts over (fresh map, time and size).</summary>
        public void DebugRestartLevel() => DebugPlay(m_selected);

        public void DebugPlay(int index)
        {
            m_selected = Mathf.Clamp(index, 0, m_levels.Levels.Count - 1);
            if (m_state == State.Playing) { m_state = State.Result; m_holes.Running = false; GameAnalytics.ClearProgress(); }
            DropSave();
            m_hudRoot.SetActive(false);
            StartCoroutine(PlayRoutine(m_selected));
        }

        // ---------------------------------------------------------------- gameplay loop

        void Update()
        {
            switch (m_state)
            {
                case State.Playing:
                    if (Input.GetKeyDown(KeyCode.Escape)) { if (m_paused) ClosePause(); else OpenPause(); }
                    if (!m_paused) TickPlaying();
                    break;
            }
        }

        void TickPlaying()
        {
            var player = m_holes.Player;
            if (!player) return;
            m_matchFrames++;
            if (Time.time >= m_nextProgressSave)
            {
                m_nextProgressSave = Time.time + 10f;
                SaveMatchProgress();
                // Safety net for a crash or a kill without the background callback.
                SaveMatch();
            }

            // Input: joystick, or keyboard in the editor.
            var input = m_joystick.Direction;
            var kb = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (kb.sqrMagnitude > 0.01f) input = kb.normalized;
            if (DebugInputOverride.HasValue) input = DebugInputOverride.Value;
            if (!player.GetComponent<BotBrain>())
                player.MoveInput = player.Alive && !FinaleRunning ? HoleMovementController.ToGround(input) : Vector2.zero;

            if (!m_endless && !FinaleRunning)        // the clock stops while the finale train runs into the hole
            {
                int before = Mathf.CeilToInt(m_timeLeft);
                m_timeLeft -= Time.deltaTime;
                if (m_timeLeft <= 10f && Mathf.CeilToInt(m_timeLeft) != before && m_timeLeft > 0f)
                {
                    Sfx?.Tick();
                }
                if (!m_warn30Shown && m_timeLeft <= 30f && m_matchTime > 45f)
                {
                    m_warn30Shown = true;
                    m_hud.ShowBanner("30 SECONDS LEFT!", 1.4f);
                }
                m_hud.SetTime(m_timeLeft);
            }
            if (m_mode == LevelMode.Battle)
            {
                var rival = m_leaderboard.PlayerRank == 1 ? m_leaderboard.RunnerUp : m_leaderboard.Leader;
                m_hud.SetBattle(m_leaderboard.PlayerRank, player.Score, rival ? rival.Score : 0);
            }
            else if (EatMode)
            {
                UpdateEatGoals();
                m_hud.SetProgress(EatProgress(out int got, out int need), $"{got}/{need}");
                m_hud.UpdateEatGoals(m_eatGoals);
            }
            else m_hud.SetScore(player.Score, m_goal);

            // Active power-ups and the rainbow skin.
            m_hud.SetBoost(PowerType.Speed, Mathf.Max(0f, player.SpeedBoostUntil - Time.time) / Meta.SpeedBoostSeconds());
            m_hud.SetBoost(PowerType.Magnet, Mathf.Max(0f, player.MagnetUntil - Time.time) / Meta.MagnetSeconds());
            if (Meta.Skins[Meta.SelectedSkin].Rainbow) player.SetColor(Meta.SkinColor(Meta.SelectedSkin, Time.time));
            if (m_combo > 0 && Time.time - m_lastSwallowTime > ComboWindow) m_combo = 0;

            if (!player.Alive)
                m_hud.SetRespawn($"Respawning in {Mathf.CeilToInt(m_holes.RespawnTimeLeft(player))}...");
            else
                m_hud.SetRespawn(null);

            if (m_mode == LevelMode.Battle)
            {
                if (!m_endless && m_timeLeft <= 0f) StartCoroutine(EndRoutine(m_leaderboard.PlayerRank == 1));
                return;
            }

            float progress = EatMode ? EatProgress(out _, out _) : player.Score / (float)Mathf.Max(1, m_goal);
            if (!m_halfwayShown && progress >= HalfwayFraction)
            {
                m_halfwayShown = true;
                m_hud.ShowStreak("Halfway there!", null);
            }
            if (!m_almostShown && progress >= AlmostFraction)
            {
                m_almostShown = true;
                m_hud.ShowStreak("Almost there!", null);
            }

            // Reaching the goal wins the round but does not end it: keep eating until the hole reaches size 20 (the round
            // ends 10 s later; on the train map that size arms the train instead), the timer runs out (more points = more
            // stars and coins), or the city is all but eaten.
            if (!m_goalShown && progress >= 1f)
            {
                m_goalShown = true;
                m_goalDoneFraction = m_matchTime > 0f ? m_timeLeft / m_matchTime : 0f;
                m_hud.ShowBanner("GOAL! KEEP EATING!", 1.6f);
                Sfx?.Win();
                Haptics.Play("goal");
                GameAnalytics.GoalReached(m_selected + 1, AnalyticsMode, MatchElapsed, player.SizeLevel);
            }
            TickFinale(player);
            if (FinaleRunning) return;                // the finale ends the round itself
            if (m_endless) return;
            if (m_timeLeft <= 0f) StartCoroutine(EndRoutine(m_goalShown));
            // Asked 2026-12-07: the goal eaten and the hole at size TrainArmSize (20) ends the round, won, 10 s later.
            else if (m_goalShown && !m_train && (m_sizeEndAt >= 0f || player.SizeLevel >= TrainArmSize))
            {
                if (m_sizeEndAt < 0f) m_sizeEndAt = Time.time + SizeEndDelay;
                else if (Time.time >= m_sizeEndAt) StartCoroutine(EndRoutine(true));
            }
            else if (m_goalShown && Time.time >= m_nextLeftCheck)
            {
                m_nextLeftCheck = Time.time + 1f;
                int left = 0;
                foreach (var e in m_map.Edibles) if (e && e.Current != Edible.State.Eaten) left++;
                if (left <= m_map.Edibles.Count * 0.03f) StartCoroutine(EndRoutine(true));
            }
        }

        void OnPlayerAte(Hole h, int points, Vector3 pos)
        {
            m_overlay.Popup(pos, "+" + points, Color.white, points >= 10 ? 1.3f : 1f);
            Sfx?.Swallow(points);
        }

        /// <summary>Several houses in a row buzz once a second at most.</summary>
        const float BuildingHapticGap = 1f;
        float m_nextBuildingHaptic;

        /// <summary>Juice for every object the player swallows: sparkles, haptics, shake for big ones, golden popups, combos.</summary>
        /// <summary>Analytics: things the player swallowed and power-ups picked up this match.</summary>
        int m_eatenCount, m_powerUpCount;

        void OnPlayerSwallowed(Hole h, Edible e)
        {
            if (m_state != State.Playing) return;
            m_eatenCount++;
            if (EatMode)
                foreach (var g in m_eatGoals)
                    if (!g.Done && EatGoals.Counts(g, e))
                    {
                        g.Count++;
                        if (g.Done)
                        {
                            GameAnalytics.EatGoalDone(m_selected + 1, AnalyticsMode, m_eatGoals.IndexOf(g) + 1, g.Model ?? g.Kind.ToString(),
                                g.Target, MatchElapsed, h.SizeLevel);
                            m_hud.ShowStreak($"{g.Target} {g.Label}!", "Done!");
                            Sfx?.Coin();
                        }
                    }
            float size = e.Metric;
            bool big = size >= h.Radius * 1.1f || e.IsBuilding && size > 3f;
            var at = new Vector3(h.Position.x, m_holes.Map.GroundY + 0.3f, h.Position.z);
            Fx.I.Burst(at, e.IsGolden ? Edible.GoldColor : h.Color, big ? 18 : 5, big ? 9f : 5f, big ? 0.9f : 0.5f);
            if (e.IsSingleBuilding && Time.unscaledTime >= m_nextBuildingHaptic)
            {
                m_nextBuildingHaptic = Time.unscaledTime + BuildingHapticGap;
                m_camera.Shake(0.25f + Mathf.Min(size, 12f) * 0.03f, 0.3f);
                Haptics.Play("building " + e.NeonModel);
            }
            if (e.IsGolden)
            {
                m_overlay.Popup(at + HoleCameraController.ScreenUp * h.Radius, "GOLD x" + Edible.GoldenMultiplier, Edible.GoldColor, 1.4f);
                Sfx?.Gold();
            }

            m_combo = Time.time - m_lastSwallowTime <= ComboWindow ? m_combo + 1 : 1;
            m_lastSwallowTime = Time.time;
            if (m_combo >= ComboStep && m_combo % ComboStep == 0)
            {
                int bonus = ComboBonus * (m_combo / ComboStep);
                h.AddScore(bonus, 0);
                if (GameplayVFXProfile.I.Feedback.ComboPopup) m_overlay.Popup(at + HoleCameraController.ScreenUp * (h.Radius + 1.5f), $"COMBO x{m_combo}  +{bonus}", new Color(1f, 0.55f, 0.2f), 1.5f);
            }
        }

        void OnPowerUp(PowerType type, Vector3 pos)
        {
            var player = m_holes.Player;
            if (!player || m_state != State.Playing) return;
            m_powerUpCount++;
            GameAnalytics.PowerUpPick(m_selected + 1, AnalyticsMode, type.ToString().ToLowerInvariant(), MatchElapsed, player.SizeLevel);
            switch (type)
            {
                // Shop upgrades make the pickups last longer / give more time.
                case PowerType.Speed: player.SpeedBoostUntil = Time.time + Meta.SpeedBoostSeconds(); break;
                case PowerType.Magnet: player.MagnetUntil = Time.time + Meta.MagnetSeconds(); break;
                case PowerType.Grow: player.ForceLevel(player.SizeLevel + 1); break;
                case PowerType.Time: m_timeLeft += Meta.TimeBonusSeconds(); m_matchTime += Meta.TimeBonusSeconds(); break;
            }
            m_overlay.Popup(pos + Vector3.up * 2f, PowerUps.TypeNames[(int)type], PowerUps.TypeColors[(int)type], 1.6f);
            Sfx?.SizeUp();
            Haptics.Play("power-up");
        }

        const float SoloShare = 0.6f;

        const float HalfwayFraction = 0.5f, AlmostFraction = 0.85f;
        /// <summary>Eat goals: share of the timer still left when the last goal was met, for 3 / 2 stars.</summary>
        const float EatThreeStarTimeLeft = 0.4f, EatTwoStarTimeLeft = 0.15f;

        /// <summary>Kill announcement by the player's total kills this match (reference video 64s-252s).</summary>
        static readonly string[] KillNames =
        {
            "KILL!", "DOUBLE KILL!", "TRIPLE KILL!", "MULTI KILL!", "MEGA KILL!",
            "MONSTER KILL!", "MONSTER KILL!", "RAMPAGE!", "RAMPAGE!", "DOMINATION!", "UNSTOPPABLE!",
        };

        void HandleKill(Hole killer, Hole victim)
        {
            if (m_state != State.Playing) return;
            if (killer.IsPlayer)
            {
                m_hud.ShowKillStreak(KillNames[Mathf.Clamp(killer.Kills - 1, 0, KillNames.Length - 1)], killer.Kills);
                m_hud.SetKills(killer.Kills);
                m_overlay.IconPopup(victim.Position, m_hud.SkullSprite, Color.white, 90f + victim.Radius * 25f, 1.3f);
                Fx.I.Ring(victim.Position, victim.Color, victim.Radius + 0.5f, 36, 10f);
                Fx.I.Burst(victim.Position + Vector3.up * 0.3f, victim.Color, 30, 10f, 1f);
                m_camera.Shake(0.7f, 0.4f);
                Haptics.Play("kill");
                Sfx?.Kill();
            }
            else if (victim.IsPlayer)
            {
                m_camera.Shake(1f, 0.5f);
                Sfx?.Eaten();
                m_hud.ShowBanner($"Eaten by {killer.DisplayName}!", 1.8f);
                m_deaths++;
                GameAnalytics.PlayerEaten(m_selected + 1, AnalyticsMode, MatchElapsed, victim.SizeLevel, killer.SizeLevel);
            }
        }
    }
}
