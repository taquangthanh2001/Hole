using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// One-click project setup: layers, URP pipeline with the ground stencil pass, level database,
    /// the Game scene (camera, managers, full UI) and build settings. Safe to re-run.
    /// </summary>
    public static class GameSetup
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/Game.unity";
        const string LoadingScenePath = Root + "/Scenes/Loading.unity";
        const string LevelsPath = Root + "/Data/Levels.asset";
        const string PipelinePath = Root + "/Rendering/GamePipeline.asset";
        const string RendererPath = Root + "/Rendering/GameRenderer.asset";

        [MenuItem("Tools/Hole Game/1. Setup Everything", priority = 0)]
        public static void SetupEverything()
        {
            SetupLayers();
            SetupPipeline();
            var levels = SetupLevels(true);
            SetupCharacterAnimations();
            SetupGameArt();
            BuildScene(levels);
            SetupBuildSettings(levels);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameSetup] Done. Open Assets/_Game/Scenes/Game.unity and press Play.");
        }

        [MenuItem("Tools/Hole Game/Setup Character Animations")]
        public static void SetupCharacterAnimations()
        {
            EnsureFolder(Root + "/Resources");
            var path = Root + "/Resources/" + CharacterAnimationSet.ResourcePath + ".asset";
            var set = AssetDatabase.LoadAssetAtPath<CharacterAnimationSet>(path);
            if (!set)
            {
                set = ScriptableObject.CreateInstance<CharacterAnimationSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            RuntimeAnimatorController[] Load(params string[] names) => names
                .Select(n => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/AnimatorController/{n}.controller"))
                .Where(c => c).ToArray();
            set.Idle = Load("Idle_Happy_00", "Idle_Happy_01", "Idle_Stand", "Idle_Cry", "Idle_Meditate_00", "Idle_Meditate_01");
            set.Dance = Load("Dance_01", "Dance_02", "Dance_Belly", "Dance_Flair", "Dance_HipHop_00", "Dance_HipHop_01", "Dance_HipHop_02",
                "Dance_Jump_01", "Dance_Jump_02", "Dance_Samba");
            set.Walk = Load("Walk_Normal", "Walk_Sad");
            set.Run = Load("Run_Happy", "Run_Jogging", "Run_Sprint");
            set.Fall = Load("Falling_00", "Falling_01", "Falling_02");
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GameSetup] character animations: idle={set.Idle.Length} dance={set.Dance.Length} walk={set.Walk.Length} run={set.Run.Length} fall={set.Fall.Length}");
        }

        /// <summary>Resources/GameArt: sprites, font and particle material for the UI and effects built at runtime.</summary>
        [MenuItem("Tools/Hole Game/Setup Game Art")]
        public static void SetupGameArt()
        {
            const string path = Root + "/Resources/GameArt.asset";
            const string matPath = Root + "/Resources/FxParticle.mat";
            EnsureFolder(Root + "/Resources");
            var art = AssetDatabase.LoadAssetAtPath<GameArt>(path);
            if (!art)
            {
                art = ScriptableObject.CreateInstance<GameArt>();
                AssetDatabase.CreateAsset(art, path);
            }
            art.Font = (UiFontSetup.Font ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MonoBehaviour/FNT_Default.asset")) ?? TMP_Settings.defaultFontAsset;
            art.Pill = LoadSprite("Assets/Sprite/panel_hud_element_9s.asset");
            // UI theme (Assets/Art/Generated/UI, made with the image generator from Assets/Templates): 9-slice borders in px.
            art.Panel = UiSprite("ui_panel", 80);
            art.Header = UiSprite("ui_header", 64);
            art.ButtonGreen = UiSprite("ui_btn_green", 86);
            art.ButtonBlue = UiSprite("ui_btn_cyan", 80);
            art.ButtonRed = UiSprite("ui_btn_red", 78);
            art.ButtonCream = UiSprite("ui_btn_cream", 70);
            art.Counter = UiSprite("ui_pill", 86);
            art.BarFrame = UiSprite("ui_bar", 44);
            art.TimerBadge = UiSprite("ui_timer", 0);
            art.Circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            art.Coin = LoadSprite("Assets/Sprite/Currency_Icon_Coins.asset");
            art.CoinBig = LoadSprite("Assets/Sprite/Currency_Icon_Coins_Big.asset") ?? art.Coin;
            art.Star = LoadSprite("Assets/Sprite/star.asset");
            art.StarEmpty = LoadSprite("Assets/Sprite/star_empty.asset");
            art.Shop = LoadSprite("Assets/Sprite/Icon_Store.asset");
            art.Lock = LoadSprite("Assets/Sprite/Icon_Lock.asset");
            art.Close = UiSprite("ui_round_close", 0);
            art.Check = LoadSprite("Assets/Sprite/Check.asset");
            art.Gift = LoadSprite("Assets/Sprite/Gift_Box_256x256.asset");
            art.Medals = new[] { LoadSprite("Assets/Sprite/Icon_Medal_Gold.asset"), LoadSprite("Assets/Sprite/Icon_Medal_silver.asset"), LoadSprite("Assets/Sprite/Icon_Medal_Bronze.asset") };
            art.SoundOn = UiSprite("ui_tile_sound_on", 0);
            art.SoundOff = UiSprite("ui_tile_sound_off", 0);
            art.VibrateOn = UiSprite("ui_tile_vibrate_on", 0);
            art.VibrateOff = UiSprite("ui_tile_vibrate_off", 0);
            art.Settings = UiSprite("ui_round_settings", 0);
            art.ShopButton = UiSprite("ui_round_shop", 0);
            art.BoyMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/NeonToytown/Rigged/boy_rigged.asset");
            art.PoliceOfficerMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/NeonToytown/Rigged/police_officer_rigged.asset");
            art.HoleSkins = new[] { "skin_neon", "skin_slime", "skin_donut", "skin_royal" }.Select(HoleSkinSprite).Where(s => s).ToArray();
            const string skinMatPath = Root + "/Resources/HoleSkinRim.mat";
            var skinMat = AssetDatabase.LoadAssetAtPath<Material>(skinMatPath);
            if (!skinMat)
            {
                skinMat = new Material(Shader.Find("HoleGame/HoleSkinRim"));
                AssetDatabase.CreateAsset(skinMat, skinMatPath);
            }
            art.HoleSkinMaterial = skinMat;
            art.Home = UiSprite("ui_round_home", 0);
            art.ArrowPrev = UiSprite("ui_round_prev", 0);
            art.ArrowNext = UiSprite("ui_round_next", 0);
            art.PowerSpeed = LoadSprite("Assets/Sprite/Icon_PowerUps_Cheats.asset");
            art.PowerGrow = LoadSprite("Assets/Sprite/tutorial_arrow_cf.asset");
            art.PowerMagnet = LoadSprite("Assets/Sprite/daily_mission_icon_size.asset");
            art.PowerTime = LoadSprite("Assets/Sprite/Icon_Clock.asset");
            art.Glow = LoadSprite("Assets/Sprite/Glow.asset");
            art.GlowRays = LoadSprite("Assets/Sprite/GlowRays.asset");
            art.RingGlow = LoadSprite("Assets/Sprite/Hole_CircleGlow.asset");

            // Additive soft star for every particle burst.
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            var star = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Texture2D/fx_star_white.png");
            mat.SetTexture("_BaseMap", star);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);   // transparent
            mat.SetFloat("_Blend", 2f);     // additive
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_ColorMode", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_BLENDMODE_ADD");
            mat.renderQueue = (int)RenderQueue.Transparent;
            art.ParticleMaterial = mat;

            EditorUtility.SetDirty(mat);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameSetup] GameArt ready: " + path);
        }

        /// <summary>A hole skin rim (Assets/Art/Generated/Skins): sprite for the shop, mipmapped texture for the world.</summary>
        static Sprite HoleSkinSprite(string name)
        {
            string path = $"Assets/Art/Generated/Skins/{name}.png";
            if (AssetImporter.GetAtPath(path) is TextureImporter ti &&
                (ti.textureType != TextureImporterType.Sprite || !ti.mipmapEnabled || ti.wrapMode != TextureWrapMode.Clamp))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>A UI theme PNG (Assets/Art/Generated/UI) imported as a sprite with the same 9-slice border on every side.</summary>
        static Sprite UiSprite(string name, int border)
        {
            string path = $"Assets/Art/Generated/UI/{name}.png";
            var b = new Vector4(border, border, border, border);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti &&
                (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled || ti.spriteBorder != b))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.spriteBorder = b;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>A PNG made with the image generator (Assets/Art/Generated), imported as a UI sprite.</summary>
        static Sprite GeneratedSprite(string name)
        {
            string path = $"Assets/Art/Generated/{name}.png";
            if (AssetImporter.GetAtPath(path) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        [MenuItem("Tools/Hole Game/Reset Player Progress")]
        static void ResetProgress()
        {
            foreach (var key in new[] { "hole.unlocked", "hole.coins", "hole.skin", "hole.skins.owned", "hole.daily.last", "hole.daily.streak" })
                PlayerPrefs.DeleteKey(key);
            foreach (Meta.Upgrade u in System.Enum.GetValues(typeof(Meta.Upgrade))) PlayerPrefs.DeleteKey("hole.upgrade." + u);
            PlayerPrefs.Save();
            Debug.Log("[GameSetup] Progress reset: back to level 1, 0 coins, no skins/upgrades, daily reward available.");
        }

        const string EndlessMenu = "Tools/Hole Game/Test Mode (No Timer, Never Ends)";

        [MenuItem(EndlessMenu)]
        static void ToggleEndless()
        {
            bool on = PlayerPrefs.GetInt(GameManager.KeyEndless, 0) != 1;
            PlayerPrefs.SetInt(GameManager.KeyEndless, on ? 1 : 0);
            PlayerPrefs.Save();
            Debug.Log($"[Hole Game] Test mode {(on ? "ON: no timer, the match never ends" : "OFF")} (applies from the next match)");
        }

        [MenuItem(EndlessMenu, true)]
        static bool ToggleEndlessValidate()
        {
            Menu.SetChecked(EndlessMenu, PlayerPrefs.GetInt(GameManager.KeyEndless, 0) == 1);
            return true;
        }

        [MenuItem("Tools/Hole Game/Unlock All Levels")]
        static void UnlockAll()
        {
            PlayerPrefs.SetInt("hole.unlocked", 999);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ layers

        [MenuItem("Tools/Hole Game/Setup Layers")]
        public static void SetupLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            void Set(int i, string n)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (p.stringValue != n) p.stringValue = n;
            }
            Set(GameLayers.OnGround, "OnGround");
            Set(GameLayers.HoleColliders, "HoleColliders");
            Set(GameLayers.InHole, "InHole");
            Set(GameLayers.Ground, "Ground");
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ rendering

        [MenuItem("Tools/Hole Game/Setup Render Pipeline")]
        public static void SetupPipeline()
        {
            EnsureFolder(Root + "/Rendering");
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, RendererPath);
            }
            int groundMask = 1 << GameLayers.Ground;
            data.opaqueLayerMask = ~groundMask;
            data.transparentLayerMask = ~groundMask;

            // Remove old features we created, then add fresh ones.
            foreach (var f in data.rendererFeatures.ToList())
                if (f && f.name.StartsWith("Ground"))
                {
                    data.rendererFeatures.Remove(f);
                    Object.DestroyImmediate(f, true);
                }
            data.rendererFeatures.RemoveAll(f => !f);
            AddGroundFeature(data, "GroundOpaque", RenderPassEvent.AfterRenderingOpaques, RenderQueueType.Opaque, groundMask);
            AddGroundFeature(data, "GroundTransparent", RenderPassEvent.AfterRenderingTransparents, RenderQueueType.Transparent, groundMask);
            SyncFeatureMap(data);
            EditorUtility.SetDirty(data);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                pipeline = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 1f;
            pipeline.shadowDistance = 60f; // HoleCameraController retunes it to the zoom at runtime
            pipeline.shadowCascadeCount = 1;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            var so = new SerializedObject(pipeline);
            // Main light shadows: the map shader casts/receives them (toon tinted), one cascade, soft low.
            so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowQuality").intValue = 1;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }

        static void AddGroundFeature(UniversalRendererData data, string name, RenderPassEvent evt, RenderQueueType queue, int mask)
        {
            var ro = ScriptableObject.CreateInstance<RenderObjects>();
            ro.name = name;
            ro.settings.passTag = name;
            ro.settings.Event = evt;
            ro.settings.filterSettings.RenderQueueType = queue;
            ro.settings.filterSettings.LayerMask = mask;
            ro.settings.stencilSettings.overrideStencilState = true;
            ro.settings.stencilSettings.stencilReference = 1;
            ro.settings.stencilSettings.stencilCompareFunction = CompareFunction.NotEqual;
            ro.settings.stencilSettings.passOperation = StencilOp.Keep;
            ro.settings.stencilSettings.failOperation = StencilOp.Keep;
            ro.settings.stencilSettings.zFailOperation = StencilOp.Keep;
            AssetDatabase.AddObjectToAsset(ro, data);
            data.rendererFeatures.Add(ro);
        }

        static void SyncFeatureMap(UniversalRendererData data)
        {
            var so = new SerializedObject(data);
            var map = so.FindProperty("m_RendererFeatureMap");
            map.ClearArray();
            for (int i = 0; i < data.rendererFeatures.Count; i++)
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out _, out long id);
                map.InsertArrayElementAtIndex(i);
                map.GetArrayElementAtIndex(i).longValue = id;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ levels

        struct L
        {
            public string Scene, Name; public float Time, Skill; public int Goal, Bots, BotLevel, Coins;
            public L(string scene, string name, int goal, float time, int bots, float skill, int botLevel, int coins)
            { Scene = scene; Name = name; Goal = goal; Time = time; Bots = bots; Skill = skill; BotLevel = botLevel; Coins = coins; }
        }

        static readonly L[] DefaultLevels =
        {
            //     scene                       name              goal  time bots skill botLvl coins   (goal = score: +1..3 per object, +10/+20 per kill)
            new L("S_Diego_City001",          "Downtown",          210, 160, 2, 0.25f, 1,  40),
            new L("S_Adria_Alley3",           "Back Alley",         180, 160, 3, 0.30f, 1,  50),
            new L("S_Nacho_Restaurant",       "Taco Town",          180, 180, 3, 0.35f, 1,  50),
            new L("S_Aleksandr_UFO_NEW",      "UFO Square",        230, 180, 3, 0.40f, 1,  60),
            new L("S_Adria_Casual",           "Riverside",         230, 190, 4, 0.40f, 1,  60),
            new L("M_FTUE_01",                "Main Street",       290, 190, 4, 0.45f, 1,  70),
            new L("City_Rebalanced_01",       "Restaurant Row",     150, 210, 4, 0.45f, 1,  70),
            new L("M_DemoDay",                "Demo Day",          210, 210, 5, 0.50f, 2,  80),
            new L("M_VroomService",           "Vroom Service",     310, 220, 5, 0.50f, 2,  80),
            new L("M_LittleVenice",           "Little Venice",     250, 220, 5, 0.55f, 2,  90),
            new L("M_BeachPlease",            "Beach Please",      490, 240, 5, 0.55f, 2,  90),
            new L("M_Eduardo_Medium01",       "The Archives",      260, 240, 5, 0.60f, 2, 100),
            new L("M_Aleksandr_City",         "Traffic Jam",       360, 240, 6, 0.60f, 2, 100),
            new L("M_Lawn&Order",             "Lawn & Order",      540, 260, 6, 0.65f, 2, 110),
            new L("Residental_Area",          "Suburbs",            160, 260, 6, 0.65f, 3, 110),
            new L("S_Sandwiched",             "Sandwiched",        580, 260, 6, 0.70f, 3, 120),
            new L("M_Diego_City",             "Big Downtown",       230, 270, 6, 0.70f, 3, 120),
            new L("S_PyramidScheme",          "Pyramid Scheme",    310, 270, 7, 0.75f, 3, 130),
            new L("L_Aleksandr_City_Islands", "City Islands",      210, 290, 7, 0.75f, 3, 130),
            new L("L_Adria_Kaiju",            "Kaiju Attack",      460, 290, 7, 0.80f, 3, 150),
            new L("City_Rebalanced_02",       "Metropolis",          160, 240, 7, 0.90f, 4, 200),
        };

        [MenuItem("Tools/Hole Game/Reset Level Database")]
        static void ResetLevelsMenu() { var db = SetupLevels(true); AssetDatabase.SaveAssets(); SetupBuildSettings(db); }

        static LevelDatabase SetupLevels(bool overwrite)
        {
            EnsureFolder(Root + "/Data");
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            if (!db)
            {
                db = ScriptableObject.CreateInstance<LevelDatabase>();
                AssetDatabase.CreateAsset(db, LevelsPath);
                overwrite = true;
            }
            if (overwrite)
            {
                // Levels made with the Level Designer are not in the table: keep them (appended at the end).
                var custom = (db.Levels ?? new List<LevelDef>()).Where(l => DefaultLevels.All(d => d.Scene != l.SceneName) && FindScene(l.SceneName) != null).ToList();
                db.Levels = DefaultLevels.Where(l => FindScene(l.Scene) != null).Select((l, i) => new LevelDef
                {
                    SceneName = l.Scene, DisplayName = l.Name, Mode = LevelDef.DefaultModeFor(i), Goal = l.Goal, TimeLimit = l.Time,
                    Bots = l.Bots, BotSkill = l.Skill, BotStartLevel = l.BotLevel, CoinReward = l.Coins,
                }).ToList();
                db.Levels.AddRange(custom);
                EditorUtility.SetDirty(db);
            }
            return db;
        }

        public static string FindScenePath(string name) => FindScene(name);

        public static void SyncBuildSettings(LevelDatabase db) => SetupBuildSettings(db);

        static string FindScene(string name)
        {
            return AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", Root + "/Levels" }.Where(AssetDatabase.IsValidFolder).ToArray())
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
        }

        static void SetupBuildSettings(LevelDatabase db)
        {
            var scenes = new List<EditorBuildSettingsScene>();
            // The Loading scene opens the build when it exists (Tools/Hole Game/Build Loading Scene).
            if (System.IO.File.Exists(LoadingScenePath)) scenes.Add(new EditorBuildSettingsScene(LoadingScenePath, true));
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            foreach (var l in db.Levels)
            {
                var p = FindScene(l.SceneName);
                if (p != null && scenes.All(s => s.path != p)) scenes.Add(new EditorBuildSettingsScene(p, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            // The game name (productName) and package id are left alone: they are set by hand in Player Settings.
            PlayerSettings.runInBackground = true;
        }

        // ------------------------------------------------------------------ scene

        static TMP_FontAsset s_font;
        static Sprite s_rounded, s_circle, s_bg;

        [MenuItem("Tools/Hole Game/Build Loading Scene")]
        /// <summary>
        /// Creates Loading.unity with its UI as scene objects (edit them in the scene afterwards; running this again
        /// starts over). The "Loading" object carries LoadingScreen and SdkBootstrap, where SDKs start.
        /// </summary>
        public static void BuildLoadingScene()
        {
            var bgSprite = GeneratedSprite("loading_bg");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            s_font = (UiFontSetup.Font ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MonoBehaviour/FNT_Default.asset"));
            if (!s_font) s_font = TMP_Settings.defaultFontAsset;
            var barBack = LoadSprite("Assets/Sprite/bar_dark_rounded_back_9s_CoreAndFeel.asset");
            var barFill = LoadSprite("Assets/Sprite/bar_fill_green_9s.asset");

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.22f, 0.42f, 0.78f);
            cam.cullingMask = 0;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var root = new GameObject("Loading");
            var loading = root.AddComponent<LoadingScreen>();
            root.AddComponent<SdkBootstrap>();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            // Tall phones: fill the height, the background is cropped at the sides.
            scaler.matchWidthOrHeight = 1f;
            // Blocks taps on Home underneath while the Game scene loads.
            canvasGo.AddComponent<GraphicRaycaster>();
            var group = canvasGo.AddComponent<CanvasGroup>();
            var cr = (RectTransform)canvasGo.transform;

            var bg = Stretch("Background", cr).gameObject.AddComponent<Image>();
            bg.sprite = bgSprite;
            bg.color = bgSprite ? Color.white : cam.backgroundColor;
            if (bgSprite)
            {
                var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = bgSprite.rect.width / bgSprite.rect.height;
            }

            var title = Anchored("Title", cr, new Vector2(0.5f, 1f), new Vector2(0, -330), new Vector2(1000, 400));
            var hole = Text("Hole", title, "HOLE", 190, Color.white, new Vector2(0, 70), new Vector2(1000, 210));
            var eater = Text("Eater", title, "EATER", 150, new Color(1f, 0.85f, 0.25f), new Vector2(0, -95), new Vector2(1000, 170));

            var bottom = Anchored("Bottom", cr, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(900, 300));
            var tip = Text("Tip", bottom, "Eat small things first to grow bigger!", 40, Color.white, new Vector2(0, 110), new Vector2(900, 60));

            var barRt = Anchored("ProgressBar", bottom, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(820, 70));
            var back = Stretch("Background", barRt).gameObject.AddComponent<Image>();
            back.sprite = barBack;
            back.type = Image.Type.Sliced;
            var fillArea = Stretch("Fill Area", barRt);
            Fill(fillArea, 8);
            var fill = Stretch("Fill", fillArea);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = barFill;
            fillImg.type = Image.Type.Sliced;
            var slider = barRt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.3f;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            var percent = Text("Percent", barRt, "30%", 38, Color.white, Vector2.zero, new Vector2(820, 60));
            var label = Text("Label", bottom, "LOADING...", 34, new Color(0.85f, 0.9f, 1f), new Vector2(0, -75), new Vector2(900, 50));

            foreach (var t in new[] { hole, eater, tip, percent, label })
            {
                t.fontStyle = FontStyles.Bold;
                t.outlineWidth = t == hole || t == eater ? 0.3f : 0.25f;
                t.outlineColor = new Color32(24, 16, 47, 255);
            }

            SetRef(loading, "m_group", group);
            SetRef(loading, "m_slider", slider);
            SetRef(loading, "m_percent", percent);
            SetRef(loading, "m_tip", tip);
            EditorSceneManager.SaveScene(scene, LoadingScenePath);
            SetupBuildSettings(AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath));
            Debug.Log("[GameSetup] Loading scene ready: " + LoadingScenePath);
        }

        [MenuItem("Tools/Hole Game/Rebuild Game Scene")]
        public static void RebuildSceneOnly() => BuildScene(SetupLevels(false));

        static void BuildScene(LevelDatabase levels)
        {
            if (!levels) levels = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            Debug.Log($"[GameSetup] Building scene with level db: {(levels ? levels.Levels.Count + " levels" : "NULL")}");
            EnsureFolder(Root + "/Scenes");
            s_font = (UiFontSetup.Font ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MonoBehaviour/FNT_Default.asset"));
            if (!s_font) s_font = TMP_Settings.defaultFontAsset;
            s_rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            s_circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            s_bg = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene unloads unused assets, so re-fetch everything loaded before it.
            levels = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsPath);
            s_font = (UiFontSetup.Font ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MonoBehaviour/FNT_Default.asset"));
            if (!s_font) s_font = TMP_Settings.defaultFontAsset;

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.22f, 0.42f, 0.78f);
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 600f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var follow = camGo.AddComponent<HoleCameraController>();
            camGo.AddComponent<OccluderFader>();
            camGo.transform.position = new Vector3(0, 30, -20);
            camGo.transform.rotation = Quaternion.Euler(56, 0, 0);

            // Managers
            var holesGo = new GameObject("HoleManager");
            var holes = holesGo.AddComponent<HoleManager>();
            SetRef(holes, "m_maskShader", Shader.Find("HoleGame/HoleMask"));
            SetRef(holes, "m_interiorShader", Shader.Find("HoleGame/HoleInterior"));
            SetRef(holes, "m_rimShader", Shader.Find("HoleGame/HoleRim"));

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            // Canvas
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var cr = (RectTransform)canvasGo.transform;

            var (hudRoot, hud, overlay, joystick) = BuildHUD(cr);
            var home = BuildHome(cr);
            var result = BuildResult(cr);

            var audioGo = new GameObject("Audio");
            var audio = audioGo.AddComponent<AudioManager>();
            audioGo.AddComponent<AudioListener>();
            SetRef(audio, "m_music", Clip("Groove.ogg"));
            SetRefs(audio, "m_swallowSmall", new Object[] { Clip("Swallow_Small_1.wav"), Clip("Swallow_Small_2.wav"), Clip("Swallow_Small_3.wav"), Clip("Swallow_Small_4.wav") });
            SetRef(audio, "m_swallowBig", Clip("Landmark_swallow.wav"));
            SetRef(audio, "m_sizeUp", Clip("Size_Up.wav"));
            SetRef(audio, "m_kill", Clip("KillSwallow.wav"));
            SetRef(audio, "m_eaten", Clip("Defeat.wav"));
            SetRef(audio, "m_win", Clip("Victory.ogg"));
            SetRef(audio, "m_lose", Clip("Game_Over.ogg"));
            SetRef(audio, "m_click", Clip("UI_Click.wav"));
            SetRef(audio, "m_tick", Clip("Timer_Tick.wav"));
            SetRef(audio, "m_coin", Clip("collect_coin.wav"));

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            SetRef(gm, "m_levels", levels);
            SetRef(gm, "m_holes", holes);
            SetRef(gm, "m_camera", follow);
            SetRef(gm, "m_hud", hud);
            SetRef(gm, "m_overlay", overlay);
            SetRef(gm, "m_joystick", joystick);
            SetRef(gm, "m_home", home);
            SetRef(gm, "m_result", result);
            SetRef(gm, "m_hudRoot", hudRoot);
            SetRefs(gm, "m_vatMaterials", AssetDatabase.FindAssets("t:Material", new[] { "Assets/Material" })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Where(m => m && m.IsKeywordEnabled("_MS_USE_VAT")).Cast<Object>().ToArray());

            UiSceneBuilder.Build(home, hud, result);
            UiSceneBuilder.FitSlices(scene);
            UiFontSetup.ApplyTo(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static (GameObject, GameHUD, WorldOverlay, MobileJoystick) BuildHUD(RectTransform parent)
        {
            var root = Stretch("HUD", parent);
            var hud = root.gameObject.AddComponent<GameHUD>();

            // Joystick area (bottom-most so everything else draws on top).
            var area = Stretch("JoystickArea", root);
            var areaImg = area.gameObject.AddComponent<Image>();
            areaImg.color = new Color(0, 0, 0, 0);
            var stickBase = LoadSprite(ReferenceControlsSetup.RingSprite) ?? s_circle;
            var stickKnob = LoadSprite(ReferenceControlsSetup.KnobSprite) ?? s_circle;
            var baseRt = ImageRect("Base", area, stickBase, Color.white, new Vector2(0, -620), new Vector2(320, 320));
            var knob = ImageRect("Knob", baseRt, stickKnob, Color.white, Vector2.zero, new Vector2(190, 190));
            var joystick = area.gameObject.AddComponent<MobileJoystick>();
            SetRef(joystick, "m_base", baseRt);
            SetRef(joystick, "m_knob", knob);

            // World overlay (labels, popups, arrows).
            var overlayRt = Stretch("WorldOverlay", root);
            var overlay = overlayRt.gameObject.AddComponent<WorldOverlay>();
            var label = new GameObject("LabelTemplate", typeof(RectTransform)).GetComponent<RectTransform>();
            label.SetParent(overlayRt, false);
            label.sizeDelta = new Vector2(260, 112);
            var name = Text("Name", label, "Bot", 30, Color.white, new Vector2(0, 31), new Vector2(320, 40));
            name.fontStyle = FontStyles.Bold;
            name.outlineWidth = 0.27f;
            name.outlineColor = new Color32(32, 23, 55, 255);
            var barBack = LoadSprite("Assets/Sprite/bar_transparent_back_9s.asset") ?? s_rounded;
            var bar = ImageRect("Bar", label, barBack, Color.white, new Vector2(0, -7), new Vector2(218, 29));
            bar.GetComponent<Image>().type = Image.Type.Sliced;
            var fillSprite = LoadSprite("Assets/Sprite/player_name_bg.asset") ?? s_rounded;
            var fill = ImageRect("Fill", bar, fillSprite, Color.white, Vector2.zero, Vector2.zero);
            Fill(fill, 4);
            fill.GetComponent<Image>().type = Image.Type.Sliced;
            var size = Text("Size", label, "Size 1", 29, Color.white, new Vector2(0, -48), new Vector2(230, 38));
            size.fontStyle = FontStyles.Bold;
            size.outlineWidth = 0.27f;
            size.outlineColor = new Color32(32, 23, 55, 255);
            var popup = Text("PopupTemplate", overlayRt, "+1", 48, Color.white, Vector2.zero, new Vector2(200, 66));
            popup.fontStyle = FontStyles.Bold;
            popup.outlineWidth = 0.3f;
            popup.outlineColor = new Color32(34, 25, 58, 255);
            var arrowSprite = LoadSprite("Assets/Sprite/hole_arrow.asset") ?? s_circle;
            var arrow = ImageRect("ArrowTemplate", overlayRt, arrowSprite, Color.white, Vector2.zero, new Vector2(70, 40));
            SetRef(overlay, "m_labelTemplate", label);
            SetRef(overlay, "m_popupTemplate", popup);
            SetRef(overlay, "m_arrowTemplate", arrow);
            foreach (var g in overlayRt.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

            // Top bar: use the glossy sprites shipped with the original game.
            var top = Anchored("TopBar", root, new Vector2(0.5f, 1f), new Vector2(0, -145), new Vector2(1040, 260));
            var pillSprite = LoadSprite("Assets/Sprite/panel_hud_element_9s.asset") ?? s_rounded;
            var lvlBadge = ImageRect("LevelBadge", top, pillSprite, Color.white, new Vector2(-400, 87), new Vector2(205, 68));
            lvlBadge.GetComponent<Image>().type = Image.Type.Sliced;
            var levelText = Text("Text", lvlBadge, "LEVEL 1", 31, Color.white, Vector2.zero, new Vector2(195, 64));
            levelText.fontStyle = FontStyles.Bold;
            levelText.outlineWidth = 0.22f;
            levelText.outlineColor = new Color32(24, 16, 47, 255);

            var timerPill = ImageRect("TimerPill", top, pillSprite, Color.white, new Vector2(18, 87), new Vector2(244, 68));
            timerPill.GetComponent<Image>().type = Image.Type.Sliced;
            var timerBgSprite = LoadSprite("Assets/Sprite/game_hud_timer_bg.asset") ?? s_circle;
            var timerTrackSprite = LoadSprite("Assets/Sprite/gane_hud_timer_track.asset") ?? s_circle;
            var timerFillSprite = LoadSprite("Assets/Sprite/game_hud_timer_fill.asset") ?? s_circle;
            ImageRect("TimerBg", top, timerBgSprite, Color.white, new Vector2(-106, 87), new Vector2(76, 76));
            ImageRect("TimerTrack", top, timerTrackSprite, Color.white, new Vector2(-106, 87), new Vector2(58, 58));
            var clock = ImageRect("ClockIcon", top, timerFillSprite, new Color(0.3f, 0.95f, 0.15f), new Vector2(-106, 87), new Vector2(58, 58));
            var clockImage = clock.GetComponent<Image>();
            clockImage.type = Image.Type.Filled;
            clockImage.fillMethod = Image.FillMethod.Radial360;
            clockImage.fillOrigin = (int)Image.Origin360.Top;
            clockImage.fillClockwise = false;
            clockImage.fillAmount = 1f;
            var timer = Text("Timer", timerPill, "02:00", 45, Color.white, new Vector2(22, 0), new Vector2(185, 64));
            timer.fontStyle = FontStyles.Bold;
            timer.outlineWidth = 0.24f;
            timer.outlineColor = new Color32(24, 16, 47, 255);

            var skullSprite = LoadSprite("Assets/Sprite/Skull.asset") ?? s_circle;
            ImageRect("SkullIcon", top, skullSprite, Color.white, new Vector2(340, 87), new Vector2(67, 67));
            var kills = Text("Kills", top, "0", 43, Color.white, new Vector2(403, 78), new Vector2(90, 64));
            kills.alignment = TextAlignmentOptions.MidlineLeft;
            kills.fontStyle = FontStyles.Bold;
            kills.outlineWidth = 0.28f;
            kills.outlineColor = new Color32(24, 16, 47, 255);

            var scoreBackSprite = LoadSprite("Assets/Sprite/bar_dark_rounded_back_9s_CoreAndFeel.asset") ?? s_rounded;
            var scoreBg = ImageRect("ScoreBar", top, scoreBackSprite, Color.white, new Vector2(0, -37), new Vector2(1000, 55));
            scoreBg.GetComponent<Image>().type = Image.Type.Sliced;
            var scoreFillSprite = LoadSprite("Assets/Sprite/bar_fill_green_9s.asset") ?? s_rounded;
            var scoreFill = ImageRect("Fill", scoreBg, scoreFillSprite, Color.white, Vector2.zero, Vector2.zero);
            scoreFill.anchorMin = Vector2.zero;
            scoreFill.anchorMax = new Vector2(0.5f, 1f);
            scoreFill.pivot = new Vector2(0f, 0.5f);
            scoreFill.offsetMin = new Vector2(5f, 5f);
            scoreFill.offsetMax = new Vector2(-5f, -5f);
            scoreFill.GetComponent<Image>().type = Image.Type.Sliced;
            RectTransform reflection = null;
            var reflectionSprite = LoadSprite("Assets/Sprite/bar_reflection_9s.asset");
            if (reflectionSprite)
            {
                reflection = ImageRect("Reflection", scoreBg, reflectionSprite, new Color(1, 1, 1, 0.55f), Vector2.zero, Vector2.zero);
                Fill(reflection, 7);
                reflection.offsetMin += new Vector2(0, 19);
                reflection.GetComponent<Image>().type = Image.Type.Sliced;
            }
            var scoreText = Text("ScoreText", scoreBg, "0/500", 34, Color.white, new Vector2(-18, 0), new Vector2(960, 52));
            scoreText.alignment = TextAlignmentOptions.MidlineRight;
            scoreText.fontStyle = FontStyles.Bold;
            scoreText.outlineWidth = 0.28f;
            scoreText.outlineColor = new Color32(24, 16, 47, 255);

            // Hint
            var hint = Anchored("Hint", root, new Vector2(0.5f, 1f), new Vector2(0, -338), new Vector2(900, 84));
            var hintBg = hint.gameObject.AddComponent<Image>();
            hintBg.sprite = pillSprite;
            hintBg.type = Image.Type.Sliced;
            hintBg.color = new Color(1, 1, 1, 0.92f);
            var hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            var hintText = Text("Text", hint, "Eat everything!", 36, Color.white, Vector2.zero, new Vector2(864, 80));
            hintText.fontStyle = FontStyles.Bold;
            hintText.outlineWidth = 0.25f;
            hintText.outlineColor = new Color32(20, 13, 39, 255);

            // Center messages
            var streak = Text("Streak", root, "DOUBLE KILL!", 96, Color.white, new Vector2(0, 360), new Vector2(1000, 130));
            streak.fontStyle = FontStyles.Bold | FontStyles.Italic;
            streak.outlineWidth = 0.3f;
            streak.outlineColor = new Color32(30, 20, 60, 255);
            var subStreak = Text("SubStreak", root, "You ate Bot", 44, new Color(1f, 0.9f, 0.4f), new Vector2(0, 270), new Vector2(1000, 70));
            subStreak.outlineWidth = 0.25f;
            var banner = Text("Banner", root, "LEVEL COMPLETE!", 100, new Color(1f, 0.85f, 0.2f), new Vector2(0, 80), new Vector2(1040, 160));
            banner.fontStyle = FontStyles.Bold;
            banner.outlineWidth = 0.3f;
            banner.outlineColor = new Color32(90, 40, 0, 255);
            var respawn = Text("Respawn", root, "Respawning in 3...", 50, Color.white, new Vector2(0, -120), new Vector2(1000, 80));
            respawn.outlineWidth = 0.25f;
            foreach (var t in new[] { streak, subStreak, banner, respawn }) t.raycastTarget = false;
            foreach (var g in top.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            foreach (var g in hint.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

            SetRef(hud, "m_levelText", levelText);
            SetRef(hud, "m_timerText", timer);
            SetRef(hud, "m_killsText", kills);
            SetRef(hud, "m_scoreFill", scoreFill.GetComponent<Image>());
            SetRef(hud, "m_scoreText", scoreText);
            SetRef(hud, "m_hint", hintGroup);
            SetRef(hud, "m_hintText", hintText);
            SetRef(hud, "m_streakText", streak);
            SetRef(hud, "m_subStreakText", subStreak);
            SetRef(hud, "m_bannerText", banner);
            SetRef(hud, "m_respawnText", respawn);
            SetRef(hud, "m_timerIcon", clock.GetComponent<Image>());
            SetRef(hud, "m_scoreReflection", reflection);

            root.gameObject.SetActive(false);
            return (root.gameObject, hud, overlay, joystick);
        }

        static HomeScreen BuildHome(RectTransform parent)
        {
            var root = Stretch("Home", parent);
            var home = root.gameObject.AddComponent<HomeScreen>();

            // Keep the level itself visible, as in the original level-select screen.

            // Coins
            var coinsPanel = Anchored("Coins", root, new Vector2(0f, 1f), new Vector2(170, -80), new Vector2(260, 76));
            var cp = coinsPanel.gameObject.AddComponent<Image>();
            cp.sprite = LoadSprite("Assets/Sprite/panel_hud_element_9s.asset") ?? s_rounded;
            cp.type = Image.Type.Sliced; cp.color = Color.white;
            ImageRect("Icon", coinsPanel, LoadSprite("Assets/Sprite/Currency_Icon_Coins.asset") ?? s_circle, Color.white, new Vector2(-88, 0), new Vector2(64, 64));
            var coins = Text("Text", coinsPanel, "0", 40, Color.white, new Vector2(30, 0), new Vector2(170, 70));
            coins.alignment = TextAlignmentOptions.MidlineLeft;
            coins.fontStyle = FontStyles.Bold;

            // Level info
            var lvl = Text("Level", root, "LEVEL 1", 96, Color.white, Vector2.zero, new Vector2(900, 120));
            Anchor(lvl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 820));
            lvl.fontStyle = FontStyles.Bold;
            lvl.outlineWidth = 0.28f;
            lvl.outlineColor = new Color32(20, 20, 60, 255);
            var map = Text("Map", root, "Downtown", 50, new Color(0.85f, 0.92f, 1f), Vector2.zero, new Vector2(900, 70));
            Anchor(map.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 740));
            map.outlineWidth = 0.25f;

            // Level dots + arrows
            var dots = Anchored("Dots", root, new Vector2(0.5f, 0f), new Vector2(0, 600), new Vector2(620, 110));
            for (int i = 0; i < 5; i++)
            {
                var d = ImageRect("Dot" + i, dots, s_circle, Color.gray, new Vector2(-240 + i * 120, 0), new Vector2(88, 88));
                var t = Text("Label", d, (i + 1).ToString(), 40, Color.white, Vector2.zero, new Vector2(88, 88));
                t.fontStyle = FontStyles.Bold;
                t.outlineWidth = 0.2f;
            }
            var prev = Button("Prev", root, "<", new Color(0.25f, 0.3f, 0.55f), new Vector2(0.5f, 0f), new Vector2(-430, 600), new Vector2(110, 110), 60);
            var next = Button("Next", root, ">", new Color(0.25f, 0.3f, 0.55f), new Vector2(0.5f, 0f), new Vector2(430, 600), new Vector2(110, 110), 60);

            var sound = Button("Sound", root, "SOUND\nON", new Color(0.25f, 0.3f, 0.55f), new Vector2(1f, 1f), new Vector2(-100, -90), new Vector2(150, 110), 30);
            var play = SpriteButton("Play", root, "PLAY", LoadSprite("Assets/Sprite/button_green.asset"), new Vector2(0.5f, 0f), new Vector2(0, 330), new Vector2(620, 190), 96);

            SetRef(home, "m_levelText", lvl);
            SetRef(home, "m_mapText", map);
            SetRef(home, "m_coinsText", coins);
            SetRef(home, "m_playButton", play);
            SetRef(home, "m_prevButton", prev);
            SetRef(home, "m_nextButton", next);
            SetRef(home, "m_dotsRoot", dots);
            SetRef(home, "m_soundButton", sound);
            SetRef(home, "m_soundLabel", sound.GetComponentInChildren<TMP_Text>());
            root.gameObject.SetActive(false);
            return home;
        }

        static ResultScreen BuildResult(RectTransform parent)
        {
            var root = Stretch("Result", parent);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.12f, 0.72f);
            var result = root.gameObject.AddComponent<ResultScreen>();

            var confettiRt = Stretch("Confetti", root);
            var confetti = confettiRt.gameObject.AddComponent<UIConfetti>();
            SetRef(confetti, "m_sprite", s_bg);

            var title = Text("Title", root, "Well Done!", 150, new Color(1f, 0.85f, 0.25f), new Vector2(0, 420), new Vector2(1040, 200));
            title.fontStyle = FontStyles.Bold | FontStyles.Italic;
            title.outlineWidth = 0.3f;
            title.outlineColor = new Color32(120, 40, 0, 255);
            var sub = Text("Subtitle", root, "Score 500", 44, Color.white, new Vector2(0, 280), new Vector2(1000, 70));

            var reward = Anchored("Reward", root, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(420, 150));
            var rb = reward.gameObject.AddComponent<Image>();
            rb.sprite = LoadSprite("Assets/Sprite/panel_hud_element_9s.asset") ?? s_rounded;
            rb.type = Image.Type.Sliced; rb.color = Color.white;
            ImageRect("Icon", reward, LoadSprite("Assets/Sprite/Currency_Icon_Coins_Big.asset") ?? LoadSprite("Assets/Sprite/Currency_Icon_Coins.asset") ?? s_circle, Color.white, new Vector2(-110, 0), new Vector2(120, 120));
            var rewardText = Text("Text", reward, "+50", 80, Color.white, new Vector2(60, 0), new Vector2(240, 120));
            rewardText.fontStyle = FontStyles.Bold;

            var primary = SpriteButton("Primary", root, "NEXT", LoadSprite("Assets/Sprite/button_green.asset"), new Vector2(0.5f, 0.5f), new Vector2(0, -220), new Vector2(600, 180), 90);
            var homeBtn = Button("HomeBtn", root, "HOME", new Color(0.35f, 0.4f, 0.65f), new Vector2(0.5f, 0.5f), new Vector2(0, -430), new Vector2(380, 130), 60);

            SetRef(result, "m_title", title);
            SetRef(result, "m_subtitle", sub);
            SetRef(result, "m_reward", rewardText);
            SetRef(result, "m_rewardRoot", reward.gameObject);
            SetRef(result, "m_primary", primary);
            SetRef(result, "m_primaryLabel", primary.GetComponentInChildren<TMP_Text>());
            SetRef(result, "m_home", homeBtn);
            SetRef(result, "m_confetti", confetti);
            root.gameObject.SetActive(false);
            return result;
        }

        // ------------------------------------------------------------------ UI helpers

        static RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
        }

        static RectTransform ImageRect(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var rt = Anchored(name, parent, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = sprite != s_rounded;
            return rt;
        }

        static void Fill(RectTransform rt, float inset = 3)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        static void MakeFilled(Image img, Sprite sprite = null)
        {
            img.sprite = sprite ? sprite : s_bg;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 0.5f;
            img.preserveAspect = false;
        }

        static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box)
        {
            var rt = Anchored(name, parent, new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (s_font) t.font = s_font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button SpriteButton(string name, Transform parent, string label, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize)
        {
            if (!sprite) return Button(name, parent, label, new Color(0.33f, 0.82f, 0.2f), anchor, pos, size, fontSize);
            var rt = Anchored(name, parent, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            btn.colors = colors;
            var t = Text("Label", rt, label, fontSize, Color.white, new Vector2(0, 8), size);
            t.fontStyle = FontStyles.Bold;
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(0, 0, 0, 180);
            return btn;
        }

        static Button Button(string name, Transform parent, string label, Color color, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize)
        {
            var rt = Anchored(name, parent, anchor, pos, size);
            var shadow = ImageRect("Shadow", rt, s_rounded, new Color(0, 0, 0, 0.35f), new Vector2(0, -12), size);
            shadow.GetComponent<Image>().type = Image.Type.Sliced;
            shadow.GetComponent<Image>().raycastTarget = false;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s_rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            btn.colors = colors;
            var t = Text("Label", rt, label, fontSize, Color.white, new Vector2(0, 4), size);
            t.fontStyle = FontStyles.Bold;
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(0, 0, 0, 160);
            shadow.SetAsFirstSibling();
            return btn;
        }

        static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s) return s;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        static AudioClip Clip(string file)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/AudioClip/" + file);
            if (!c) Debug.LogWarning("[GameSetup] missing audio " + file);
            return c;
        }

        static void SetRefs(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[GameSetup] {target.GetType().Name}.{field} not found"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (value && !p.objectReferenceValue)
                Debug.LogError($"[GameSetup] Could not assign {value.GetType().FullName} '{value.name}' to {target.GetType().Name}.{field} (field type {p.type})");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
