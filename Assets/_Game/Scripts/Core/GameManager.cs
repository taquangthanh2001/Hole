using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoleGame
{
    /// <summary>
    /// Game flow: Home -> load map -> play (timer + score goal) -> result -> next level.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        enum State { Boot, Home, Loading, Playing, Result }

        [Header("Data")]
        [SerializeField] LevelDatabase m_levels;
        [Header("Scene refs")]
        [SerializeField] HoleManager m_holes;
        [SerializeField] FollowCamera m_camera;
        [SerializeField] GameHUD m_hud;
        [SerializeField] WorldOverlay m_overlay;
        [SerializeField] FloatingJoystick m_joystick;
        [SerializeField] HomeScreen m_home;
        [SerializeField] ResultScreen m_result;
        [SerializeField] GameObject m_hudRoot;
        [SerializeField] CanvasGroup m_loading;
        [SerializeField] TMP_Text m_loadingText;
        [Tooltip("Vertex-animation materials; characters get matched to these by vertex count.")]
        [SerializeField] Material[] m_vatMaterials;

        const string KeyUnlocked = "hole.unlocked";
        const string KeyCoins = "hole.coins";
        /// <summary>Test mode: no timer, reaching the goal does not end the match (toggled from Tools/Hole Game).</summary>
        public const string KeyEndless = "hole.endless";

        State m_state = State.Boot;
        int m_selected;
        int m_unlocked;
        int m_coins;
        int m_loadedLevel = -1;
        Scene m_mapScene;
        MapRuntime m_map;
        LevelDef m_def;
        int m_goal;
        float m_timeLeft;
        bool m_almostShown, m_halfwayShown;
        bool m_endless, m_goalShown;
        float m_orbitAngle;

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

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = false;
            GameLayers.ConfigureCollisionMatrix();
            m_unlocked = Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlocked, 0), 0, m_levels.Levels.Count - 1);
            m_coins = PlayerPrefs.GetInt(KeyCoins, 0);
            m_selected = m_unlocked;

            m_home.OnPlay += () => { Sfx?.Click(); StartCoroutine(PlayRoutine(m_selected)); };
            m_home.OnSound += () => { if (Sfx) { Sfx.Muted = !Sfx.Muted; Sfx.Click(); } RefreshHome(); };
            m_home.OnBrowse += d =>
            {
                Sfx?.Click();
                m_selected = Mathf.Clamp(m_selected + d, 0, Mathf.Min(m_unlocked, m_levels.Levels.Count - 1));
                RefreshHome();
            };
            m_result.OnPrimary += () => { Sfx?.Click(); OnResultPrimary(); };
            m_result.OnHome += () => { Sfx?.Click(); StartCoroutine(HomeRoutine()); };
            m_holes.OnHoleKilled += HandleKill;
        }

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
                    yield return PlayRoutine(idx);
                    yield break;
                }
            }
#endif
            yield return HomeRoutine();
        }

        // ---------------------------------------------------------------- flow

        IEnumerator HomeRoutine()
        {
            m_state = State.Loading;
            m_result.Hide();
            m_hudRoot.SetActive(false);
            m_holes.Running = false;
            if (m_loadedLevel != m_selected || m_map == null || m_holes.Holes.Count > 0)
                yield return LoadLevelMap(m_selected);
            m_state = State.Home;
            RefreshHome();
            yield return Fade(0f);
        }

        void RefreshHome()
        {
            var def = m_levels.Levels[m_selected];
            m_home.Show(m_selected, m_unlocked, m_levels.Levels.Count, def.DisplayName, m_coins, !(Sfx && Sfx.Muted));
        }

        IEnumerator PlayRoutine(int index)
        {
            if (m_state == State.Loading) yield break;
            m_state = State.Loading;
            m_home.Hide();
            m_result.Hide();
            if (m_loadedLevel != index || m_holes.Holes.Count > 0)
                yield return LoadLevelMap(index);

            m_def = m_levels.Levels[index];
            m_goal = DebugGoalOverride ?? Mathf.Max(30, Mathf.Min(m_def.Goal, Mathf.RoundToInt(m_map.TotalScore * 0.7f / 10f) * 10));
            m_timeLeft = m_def.TimeLimit;
            m_almostShown = m_halfwayShown = m_goalShown = false;
            m_endless = PlayerPrefs.GetInt(KeyEndless, 0) == 1;

            var player = m_holes.SpawnHole(true, 0, 1);
            player.OnAte += OnPlayerAte;
            player.OnSizeUp += (h, lvl) =>
            {
                m_overlay.Popup(h.Position + Vector3.forward * h.Radius, $"Size {lvl}", new Color(1f, 0.8f, 0.3f), 1.5f);
                h.FlashGrowth();
                Sfx?.SizeUp();
            };
            for (int i = 0; i < m_def.Bots; i++)
            {
                var bot = m_holes.SpawnHole(false, i, Mathf.Max(1, m_def.BotStartLevel + Random.Range(-1, 1)));
                bot.gameObject.AddComponent<BotBrain>().Init(bot, m_holes, Mathf.Clamp01(m_def.BotSkill + Random.Range(-0.15f, 0.15f)));
            }
            m_camera.Target = player;
            m_camera.Snap();
            Fader.Target = player;
            Fader.Map = m_map;
            m_overlay.Bind(m_holes, m_camera.GetComponent<Camera>());
            m_hudRoot.SetActive(true);
            m_joystick.ResetStick();
            m_hud.Begin($"LEVEL {index + 1}", m_goal);
            if (m_endless) m_hud.SetTimeText("--:--"); else m_hud.SetTime(m_timeLeft);
            m_hud.SetKills(0);

            yield return Fade(0f);
            Sfx?.PlayMusic(true);
            m_holes.Running = true;
            m_state = State.Playing;
        }

        IEnumerator LoadLevelMap(int index)
        {
            yield return Fade(1f, "Loading...");
            m_overlay.Clear();
            Fader.ResetAll();
            Fader.Target = null;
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

            var def = m_levels.Levels[index];
            var op = SceneManager.LoadSceneAsync(def.SceneName, LoadSceneMode.Additive);
            if (op == null) { Debug.LogError($"[Game] Cannot load scene {def.SceneName} (missing from Build Settings?)"); yield break; }
            while (!op.isDone) yield return null;
            m_mapScene = SceneManager.GetSceneByName(def.SceneName);
            SceneManager.SetActiveScene(m_mapScene);
            m_map = MapRuntime.Build(m_mapScene, m_vatMaterials);
            m_holes.Setup(m_map);
            m_loadedLevel = index;
            yield return Resources.UnloadUnusedAssets();
            System.GC.Collect();
        }

        IEnumerator Fade(float target, string text = null)
        {
            if (text != null) m_loadingText.text = text;
            m_loading.gameObject.SetActive(true);
            m_loading.blocksRaycasts = target > 0.5f;
            float start = m_loading.alpha;
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                m_loading.alpha = Mathf.Lerp(start, target, t / 0.25f);
                yield return null;
            }
            m_loading.alpha = target;
            if (target <= 0f) m_loading.gameObject.SetActive(false);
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
            m_holes.Running = false;
            m_joystick.ResetStick();
            var player = m_holes.Player;
            if (player) player.MoveInput = Vector2.zero;

            if (win) Sfx?.Win(); else Sfx?.Lose();
            if (win)
            {
                m_hud.ShowBanner("LEVEL COMPLETE!", 1.4f);
                Time.timeScale = 0.4f;
                yield return new WaitForSecondsRealtime(1.2f);
                Time.timeScale = 1f;
            }
            else
            {
                m_hud.ShowBanner("TIME'S UP!", 1.2f);
                yield return new WaitForSecondsRealtime(1.2f);
            }

            m_lastWin = win;
            int reward = 0;
            if (win)
            {
                reward = m_def.CoinReward + (player ? player.Kills * 10 : 0);
                m_coins += reward;
                if (m_selected == m_unlocked && m_unlocked < m_levels.Levels.Count - 1) m_unlocked++;
                PlayerPrefs.SetInt(KeyUnlocked, m_unlocked);
                PlayerPrefs.SetInt(KeyCoins, m_coins);
                PlayerPrefs.Save();
            }
            m_hudRoot.SetActive(false);
            string sub = win
                ? $"Score {player.Score}  •  Size {player.SizeLevel}  •  Kills {player.Kills}"
                : $"You reached {(player ? player.Score : 0)}/{m_goal} points";
            m_result.Show(win, sub, reward);
        }

        // ---------------------------------------------------------------- debug hooks (used by editor dev tools)

        public string DebugState => m_state.ToString();
        public HoleManager DebugHoles => m_holes;
        public int DebugGoal => m_goal;
        public float DebugTimeLeft => m_timeLeft;
        public Vector2? DebugInputOverride { get; set; }
        /// <summary>Calibration runs: replaces the level goal so a match always lasts the full timer.</summary>
        public static int? DebugGoalOverride { get; set; }

        public void DebugSetAutopilot(bool on)
        {
            var p = m_holes.Player;
            if (!p) return;
            var brain = p.GetComponent<BotBrain>();
            if (on && !brain) p.gameObject.AddComponent<BotBrain>().Init(p, m_holes, 1f);
            if (!on && brain) Destroy(brain);
            if (!on) p.SpeedMultiplier = 1f;
        }

        public void DebugPlay(int index)
        {
            m_selected = Mathf.Clamp(index, 0, m_levels.Levels.Count - 1);
            if (m_state == State.Playing) { m_state = State.Result; m_holes.Running = false; }
            StartCoroutine(PlayRoutine(m_selected));
        }

        // ---------------------------------------------------------------- gameplay loop

        void Update()
        {
            switch (m_state)
            {
                case State.Home:
                    if (m_map != null)
                    {
                        m_orbitAngle += Time.deltaTime * 6f;
                        var c = m_map.PlayBounds.center;
                        m_camera.Orbit(c, Mathf.Clamp(m_map.PlayBounds.size.magnitude * 0.35f, 30f, 90f), m_orbitAngle);
                    }
                    break;
                case State.Playing:
                    TickPlaying();
                    break;
            }
        }

        void TickPlaying()
        {
            var player = m_holes.Player;
            if (!player) return;

            // Input: joystick, or keyboard in the editor.
            var input = m_joystick.Direction;
            var kb = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (kb.sqrMagnitude > 0.01f) input = kb.normalized;
            if (DebugInputOverride.HasValue) input = DebugInputOverride.Value;
            if (!player.GetComponent<BotBrain>())
                player.MoveInput = player.Alive ? input : Vector2.zero;

            if (!m_endless)
            {
                int before = Mathf.CeilToInt(m_timeLeft);
                m_timeLeft -= Time.deltaTime;
                if (m_timeLeft <= 10f && Mathf.CeilToInt(m_timeLeft) != before && m_timeLeft > 0f) Sfx?.Tick();
                m_hud.SetTime(m_timeLeft);
            }
            m_hud.SetScore(player.Score, m_goal);

            if (!player.Alive)
                m_hud.SetRespawn($"Respawning in {Mathf.CeilToInt(m_holes.RespawnTimeLeft(player))}...");
            else
                m_hud.SetRespawn(null);

            if (!m_halfwayShown && player.Score >= m_goal * HalfwayFraction)
            {
                m_halfwayShown = true;
                m_hud.ShowStreak("Halfway there!", null);
            }
            if (!m_almostShown && player.Score >= m_goal * AlmostFraction)
            {
                m_almostShown = true;
                m_hud.ShowStreak("Almost there!", null);
            }

            if (m_endless)
            {
                if (!m_goalShown && player.Score >= m_goal)
                {
                    m_goalShown = true;
                    m_hud.ShowBanner("GOAL! KEEP EATING!", 1.6f);
                    Sfx?.Win();
                }
            }
            else if (player.Score >= m_goal) StartCoroutine(EndRoutine(true));
            else if (m_timeLeft <= 0f) StartCoroutine(EndRoutine(false));
        }

        void OnPlayerAte(Hole h, int points, Vector3 pos)
        {
            m_overlay.Popup(pos, "+" + points, Color.white, points >= 10 ? 1.3f : 1f);
            Sfx?.Swallow(points);
        }

        const float HalfwayFraction = 0.5f, AlmostFraction = 0.85f;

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
                Sfx?.Kill();
            }
            else if (victim.IsPlayer)
            {
                Sfx?.Eaten();
                m_hud.ShowBanner($"Eaten by {killer.DisplayName}!", 1.8f);
            }
        }
    }
}
