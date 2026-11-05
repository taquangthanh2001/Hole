using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Puts the themed UI (Docs/ArtStyle.md) into the Game scene as scene objects, so it can be seen and edited there:
    /// Home (PLAY, coins, arrows, SETTINGS button, settings and daily reward popups), the HUD top bar (home button,
    /// capsules, clock, score bar, pause popup) and the result screen (backdrop, stars, rays, loss progress bar).
    /// Re-running rebuilds those objects (edits made to them in the scene are lost); Rebuild Game Scene runs it too.
    /// </summary>
    public static class UiSceneBuilder
    {
        const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        static readonly Color Dim = new Color(0.03f, 0.03f, 0.12f, 0.78f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Tools/Hole Game/Build UI In Scene")]
        public static void BuildInGameScene()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            Build(Find<HomeScreen>(), Find<GameHUD>(), Find<ResultScreen>());
            FitSlices(scene);
            UiFontSetup.ApplyTo(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[UiScene] UI built into " + GameScenePath);
        }

        /// <summary>Even 9-slice borders on every sliced image of the open scenes (after resizing one in the scene).</summary>
        [MenuItem("Tools/Hole Game/Fit UI Slices")]
        static void FitSlicesInOpenScenes()
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                FitSlices(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        public static void FitSlices(UnityEngine.SceneManagement.Scene scene)
        {
            Canvas.ForceUpdateCanvases();
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var img in root.GetComponentsInChildren<Image>(true))
                {
                    if (img.type != Image.Type.Sliced || !img.sprite) continue;
                    float before = img.pixelsPerUnitMultiplier;
                    UIKit.FitSlices(img);
                    if (!Mathf.Approximately(before, img.pixelsPerUnitMultiplier)) { EditorUtility.SetDirty(img); n++; }
                }
            Debug.Log($"[UiScene] {scene.path}: {n} sliced images refitted");
        }

        /// <summary>Only the result screen's HOME button (the rest of the scene UI is left as it is).</summary>
        [MenuItem("Tools/Hole Game/Fix Result Home Button")]
        static void FixResultHomeInScene()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            var result = Find<ResultScreen>();
            if (!result) { Debug.LogError("[UiScene] no ResultScreen"); return; }
            StyleResultHome(Get<Button>(result, "m_home"));
            UiFontSetup.ApplyTo(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[UiScene] result HOME button restyled");
        }

        /// <summary>
        /// Result HOME: cyan pill under RETRY with the house icon left of the label. Drops the old "Shadow" child
        /// that stuck out under the button as a grey bar.
        /// </summary>
        static void StyleResultHome(Button homeButton)
        {
            var art = GameArt.I;
            var rt = (RectTransform)homeButton.transform;
            Remove(rt, "Shadow", "Icon");
            Skin(homeButton.image, art.ButtonBlue);
            rt.sizeDelta = new Vector2(460, 150);
            var icon = UIKit.Image("Icon", rt, art.Home, Color.white, new Vector2(-150, 4), new Vector2(104, 104));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var label = rt.Find("Label") ? rt.Find("Label").GetComponent<TMP_Text>() : null;
            if (label)
            {
                label.text = "HOME";
                label.fontSize = 64;
                label.enableAutoSizing = false;
                label.alignment = TextAlignmentOptions.Center;
                var lr = label.rectTransform;
                lr.anchorMin = lr.anchorMax = Center;
                lr.sizeDelta = new Vector2(300, 130);
                lr.anchoredPosition = new Vector2(46, 6);
                label.transform.SetAsLastSibling();
            }
            EditorUtility.SetDirty(homeButton.gameObject);
        }

        static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

        public static void Build(HomeScreen home, GameHUD hud, ResultScreen result)
        {
            if (home) BuildHome(home);
            if (hud) BuildHud(hud);
            if (result) BuildResult(result);
        }

        // ---------------------------------------------------------------- Home

        static void BuildHome(HomeScreen home)
        {
            var art = GameArt.I;
            var root = home.transform;
            Remove(root, "SettingsButton", "SettingsPopup", "DailyRewardPopup", "ShopButton");
            Remove(root.parent, "Shop");

            var play = Get<Button>(home, "m_playButton");
            Skin(play.image, art.ButtonGreen);
            ((RectTransform)play.transform).sizeDelta = new Vector2(640, 210);
            var coins = Get<TMP_Text>(home, "m_coinsText");
            if (coins) Skin(coins.transform.parent.GetComponent<Image>(), art.Counter);
            Arrow(Get<Button>(home, "m_prevButton"), art.ArrowPrev);
            Arrow(Get<Button>(home, "m_nextButton"), art.ArrowNext);
            HideLevelBrowse(home);
            // Sound and vibration live in Settings now: the old corner toggle goes.
            var sound = Get<Button>(home, "m_soundButton");
            if (sound)
            {
                Object.DestroyImmediate(sound.gameObject);
                Set(home, "m_soundButton", null);
                Set(home, "m_soundLabel", null);
            }

            var settingsButton = UIKit.Button("SettingsButton", root, art.Settings, "", new Vector2(1f, 1f), new Vector2(-90, -90), new Vector2(130, 130), 0, null);

            // Shop: round button under the coins, the shop itself over the whole Canvas.
            var shopButton = UIKit.Button("ShopButton", root, art.ShopButton ? art.ShopButton : art.ButtonBlue, "", new Vector2(0f, 1f), new Vector2(105, -235), new Vector2(150, 150), 0, null);
            UIKit.Text("Label", shopButton.transform, "Shop", 40, Color.white, new Vector2(0, -88), new Vector2(200, 50));
            var shopRoot = UIKit.Stretch("Shop", root.parent);
            shopRoot.SetSiblingIndex(root.GetSiblingIndex() + 1);
            var shop = shopRoot.gameObject.AddComponent<ShopScreen>();
            shop.Build();
            shopRoot.gameObject.SetActive(false);

            // Settings: cream popup, blue title ribbon, two toggle tiles, version, round close button under it.
            var settings = Overlay("SettingsPopup", root);
            var panel = UIKit.Popup("Panel", settings, "Settings", new Vector2(0, 80), new Vector2(760, 600));
            var soundTile = UIKit.Button("Sound", panel, art.SoundOn, "", Center, new Vector2(-130, 40), new Vector2(210, 210), 0, null);
            UIKit.Text("SoundName", panel, "Sound", 40, UIKit.TextBrown, new Vector2(-130, -100), new Vector2(260, 56), 0f);
            var vibrationTile = UIKit.Button("Vibration", panel, art.VibrateOn, "", Center, new Vector2(130, 40), new Vector2(210, 210), 0, null);
            UIKit.Text("VibrationName", panel, "Vibration", 40, UIKit.TextBrown, new Vector2(130, -100), new Vector2(260, 56), 0f);
            var version = UIKit.Text("Version", panel, "Version 1.0", 32, UIKit.TextBrown, new Vector2(0, -215), new Vector2(700, 44), 0f);
            var close = UIKit.Button("Close", settings, art.Close, null, Center, new Vector2(0, -330), new Vector2(130, 130), 0, null);
            var settingsPopup = settings.gameObject.AddComponent<SettingsPopup>();
            Set(settingsPopup, "m_sound", soundTile);
            Set(settingsPopup, "m_vibration", vibrationTile);
            Set(settingsPopup, "m_close", close);
            Set(settingsPopup, "m_version", version);
            settings.gameObject.SetActive(false);

            // Daily reward: gift over spinning rays, amount, CLAIM.
            var daily = Overlay("DailyRewardPopup", root);
            var dpanel = UIKit.Popup("Panel", daily, "Daily Reward", new Vector2(0, 40), new Vector2(820, 900));
            var day = UIKit.Text("Day", dpanel, "Day 1  -  come back tomorrow for more!", 32, UIKit.TextBrown, new Vector2(0, 300), new Vector2(780, 50), 0f);
            var rays = UIKit.Image("Rays", dpanel, art.GlowRays, new Color(1f, 0.85f, 0.3f, 0.6f), new Vector2(0, 50), new Vector2(560, 560));
            var gift = UIKit.Image("Gift", dpanel, art.Gift, Color.white, new Vector2(0, 60), new Vector2(300, 300));
            var amount = UIKit.Image("Amount", dpanel, art.Counter, Color.white, new Vector2(0, -170), new Vector2(360, 110), true);
            UIKit.Image("Coin", amount.transform, art.Coin, Color.white, new Vector2(-115, 0), new Vector2(80, 80));
            var amountText = UIKit.Text("Text", amount.transform, "+100", 60, Color.white, new Vector2(40, 0), new Vector2(220, 90));
            var claim = UIKit.Button("Claim", dpanel, art.ButtonGreen, "CLAIM", Center, new Vector2(0, -330), new Vector2(480, 170), 64, null);
            var dailyPopup = daily.gameObject.AddComponent<DailyRewardPopup>();
            Set(dailyPopup, "m_day", day);
            Set(dailyPopup, "m_amount", amountText);
            Set(dailyPopup, "m_claim", claim);
            Set(dailyPopup, "m_rays", rays.rectTransform);
            Set(dailyPopup, "m_gift", gift.rectTransform);
            daily.gameObject.SetActive(false);

            var extras = home.GetComponent<HomeExtras>();
            if (!extras) extras = home.gameObject.AddComponent<HomeExtras>();
            Set(extras, "m_settingsButton", settingsButton);
            Set(extras, "m_shopButton", shopButton);
            Set(extras, "m_shop", shop);
            Set(extras, "m_settings", settingsPopup);
            Set(extras, "m_daily", dailyPopup);
        }

        /// <summary>Home shows only the current level and PLAY / CONTINUE: no level dots, no browse arrows.</summary>
        static void HideLevelBrowse(HomeScreen home)
        {
            foreach (var field in new[] { "m_prevButton", "m_nextButton", "m_dotsRoot" })
                if (Get<Component>(home, field) is Component c) c.gameObject.SetActive(false);
        }

        [MenuItem("Tools/Hole Game/Hide Level Browse On Home")]
        static void HideLevelBrowseInGameScene()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            HideLevelBrowse(Find<HomeScreen>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void Arrow(Button button, Sprite sprite)
        {
            if (!button || !sprite) return;
            ((RectTransform)button.transform).sizeDelta = new Vector2(130, 130);
            var img = button.image;
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            foreach (Transform child in button.transform) child.gameObject.SetActive(false);
            var colors = button.colors;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.7f, 0.4f);
            button.colors = colors;
        }

        // ---------------------------------------------------------------- HUD

        static void BuildHud(GameHUD hud)
        {
            var art = GameArt.I;
            var levelText = Get<TMP_Text>(hud, "m_levelText");
            var badge = (RectTransform)levelText.transform.parent;
            var top = badge.parent;
            Remove(top, "HomeButton");
            Remove(hud.transform, "PausePopup");

            // Top bar: blue capsules, clock badge with the yellow ring, framed score bar.
            Skin(badge.GetComponent<Image>(), art.Counter);
            Skin(Get<TMP_Text>(hud, "m_timerText").transform.parent.GetComponent<Image>(), art.Counter);
            Skin(Get<Image>(hud, "m_scoreFill").transform.parent.GetComponent<Image>(), art.BarFrame);
            var clockBadge = top.Find("TimerBg");
            if (clockBadge && art.TimerBadge)
            {
                Skin(clockBadge.GetComponent<Image>(), art.TimerBadge);
                ((RectTransform)clockBadge).sizeDelta = new Vector2(104f, 104f);
                var track = top.Find("TimerTrack");
                if (track) track.gameObject.SetActive(false);
                var icon = Get<Image>(hud, "m_timerIcon");
                if (icon) icon.rectTransform.sizeDelta = new Vector2(52f, 52f);
            }

            // Home button at the left; the level badge narrows to make room.
            badge.anchoredPosition = new Vector2(-305f, badge.anchoredPosition.y);
            badge.sizeDelta = new Vector2(185f, badge.sizeDelta.y);
            levelText.rectTransform.sizeDelta = new Vector2(175f, levelText.rectTransform.sizeDelta.y);
            var homeButton = UIKit.Button("HomeButton", top, art.Home, "", Center, new Vector2(-462f, badge.anchoredPosition.y), new Vector2(88f, 88f), 0, null);
            Set(hud, "m_homeButton", homeButton);

            var pause = Overlay("PausePopup", hud.transform);
            var panel = UIKit.Popup("Panel", pause, "Paused", new Vector2(0, 40), new Vector2(760, 640));
            UIKit.Text("Info", panel, "Your match is saved, continue it any time.", 28, UIKit.TextBrown, new Vector2(0, 160), new Vector2(640, 50), 0f);
            var resume = UIKit.Button("PauseResume", panel, art.ButtonGreen, "RESUME", Center, new Vector2(0, 20), new Vector2(520, 170), 64, null);
            var home = UIKit.Button("PauseHome", panel, art.ButtonRed, "HOME", Center, new Vector2(0, -170), new Vector2(520, 170), 64, null);
            var popup = pause.gameObject.AddComponent<PausePopup>();
            Set(popup, "m_resume", resume);
            Set(popup, "m_home", home);
            Set(hud, "m_pause", popup);
            pause.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Result

        static void BuildResult(ResultScreen result)
        {
            var art = GameArt.I;
            var root = result.transform;
            Remove(root, "Backdrop", "Stars", "GoalProgress", "Rays");

            // Longer titles ("Goal Reached!", "#4 Place") shrink to fit the panel instead of spilling past it.
            var title = Get<TMP_Text>(result, "m_title");
            title.rectTransform.sizeDelta = new Vector2(860f, title.rectTransform.sizeDelta.y);
            title.fontSizeMax = title.fontSize;
            title.fontSizeMin = title.fontSize * 0.5f;
            title.enableAutoSizing = true;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Get<TMP_Text>(result, "m_subtitle").color = UIKit.TextBrown;

            // Cream panel behind everything (confetti included) so the 3D scene does not cut through the result.
            var backdrop = UIKit.Image("Backdrop", root, art.Panel, Color.white, new Vector2(0, 30), new Vector2(960, 1260), true);
            backdrop.transform.SetSiblingIndex(0);

            var primary = Get<Button>(result, "m_primary");
            Skin(primary.image, art.ButtonGreen);
            ((RectTransform)primary.transform).sizeDelta = new Vector2(620, 200);
            StyleResultHome(Get<Button>(result, "m_home"));
            var rewardRoot = Get<GameObject>(result, "m_rewardRoot");
            if (rewardRoot) Skin(rewardRoot.GetComponent<Image>(), art.Counter);

            var stars = UIKit.Rect("Stars", root, Center, new Vector2(0, 590), new Vector2(600, 200));
            var starImages = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 190f;
                float y = i == 1 ? 30f : 0f;
                float s = i == 1 ? 190f : 150f;
                UIKit.Image("Empty" + i, stars, art.StarEmpty, new Color(1, 1, 1, 0.55f), new Vector2(x, y), new Vector2(s, s));
                starImages[i] = UIKit.Image("Star" + i, stars, art.Star, Color.white, new Vector2(x, y), new Vector2(s, s));
            }
            SetArray(result, "m_stars", starImages);

            // Loss: how close the run came to the goal.
            var progress = UIKit.Rect("GoalProgress", root, Center, new Vector2(0, 40), new Vector2(720, 76));
            UIKit.Image("Back", progress, art.Pill, new Color(0.05f, 0.04f, 0.14f, 0.9f), Vector2.zero, new Vector2(720, 76), true);
            var fill = UIKit.Image("Fill", progress, art.Pill, new Color(1f, 0.55f, 0.35f), Vector2.zero, Vector2.zero, true).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.5f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(8f, 8f);
            fill.offsetMax = new Vector2(-8f, -8f);
            var percent = UIKit.Text("Percent", progress, "50% of the goal", 40, Color.white, Vector2.zero, new Vector2(700, 70));
            Set(result, "m_progressRoot", progress);
            Set(result, "m_progressFill", fill);
            Set(result, "m_progressText", percent);
            progress.gameObject.SetActive(false);

            if (rewardRoot && art.GlowRays)
            {
                var rays = UIKit.Image("Rays", rewardRoot.transform.parent, art.GlowRays, new Color(1f, 0.85f, 0.3f, 0.55f), Vector2.zero, new Vector2(620, 620)).rectTransform;
                var rr = (RectTransform)rewardRoot.transform;
                rays.anchorMin = rays.anchorMax = rr.anchorMin;
                rays.anchoredPosition = rr.anchoredPosition;
                rays.SetSiblingIndex(rewardRoot.transform.GetSiblingIndex());
                Set(result, "m_rays", rays);
            }
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Full-screen popup root with a dark dim that also blocks taps behind it.</summary>
        static RectTransform Overlay(string name, Transform parent)
        {
            var rt = UIKit.Stretch(name, parent);
            var dim = rt.gameObject.AddComponent<Image>();
            dim.color = Dim;
            return rt;
        }

        static void Skin(Image img, Sprite sprite)
        {
            if (!img || !sprite) return;
            img.sprite = sprite;
            img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            UIKit.FitSlices(img);
        }

        static void Remove(Transform parent, params string[] names)
        {
            foreach (var n in names)
                for (var t = parent.Find(n); t; t = parent.Find(n))
                    Object.DestroyImmediate(t.gameObject);
        }

        static T Get<T>(Object target, string field) where T : Object =>
            new SerializedObject(target).FindProperty(field)?.objectReferenceValue as T;

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[UiScene] {target.GetType().Name}.{field} not found"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
