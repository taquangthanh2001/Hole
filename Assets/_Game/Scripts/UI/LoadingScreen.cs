using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// First scene of the build: background art, title, progress bar and tips for a fixed time while Firebase starts
    /// and the Game scene loads underneath. The screen survives the scene switch and stays on top until the Game scene
    /// has its first map ready and shows Home, so the player never sees the Game scene's own loading overlay.
    /// The UI is built here at runtime, like the other screens.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] float m_duration = 15f;
        [SerializeField] string m_nextScene = "Game";

        static readonly string[] Tips =
        {
            "Eat small things first to grow bigger!",
            "Bigger holes can swallow other holes.",
            "Stay away from holes bigger than you!",
            "Grab power-ups for speed and a magnet.",
            "Finish the goal early for 3 stars.",
        };

        RectTransform m_fill;
        TextMeshProUGUI m_percent, m_tip;
        CanvasGroup m_group;

        void Awake()
        {
            Application.targetFrameRate = 60;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            GameAnalytics.Init();
            GameAnalytics.Screen("loading");
        }

        IEnumerator Start()
        {
            // Switch at once: the Game scene loads its first map behind this screen during the wait.
            SceneManager.LoadSceneAsync(m_nextScene);
            float t = 0f, shown = 0f;
            int tip = Random.Range(0, Tips.Length);
            float nextTip = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                // Never ahead of the real load: the bar waits near the end until Home is ready.
                bool ready = GameManager.Instance && GameManager.Instance.IsReady;
                float target = Mathf.Min(t / Mathf.Max(0.1f, m_duration), ready ? 1f : 0.95f);
                shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 0.5f);
                SetProgress(shown);
                if (t >= nextTip)
                {
                    nextTip = t + 3.5f;
                    m_tip.text = Tips[tip++ % Tips.Length];
                }
                if (t >= m_duration && ready && shown >= 0.999f) break;
                yield return null;
            }
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.3f)
            {
                m_group.alpha = a;
                yield return null;
            }
            Destroy(gameObject);
        }

        void SetProgress(float p)
        {
            m_fill.anchorMax = new Vector2(Mathf.Lerp(0.04f, 1f, p), 1f);
            m_percent.text = Mathf.FloorToInt(p * 100f) + "%";
        }

        void BuildUI()
        {
            var art = GameArt.I;
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            // Blocks taps on Home underneath while it loads.
            canvasGo.AddComponent<GraphicRaycaster>();
            m_group = canvasGo.AddComponent<CanvasGroup>();
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            // Tall phones: fill the height and crop the background's sides rather than leave bars.
            scaler.matchWidthOrHeight = 1f;
            var root = canvasGo.transform;

            var bg = UIKit.Stretch("Background", root).gameObject.AddComponent<Image>();
            bg.color = art.LoadingBg ? Color.white : new Color(0.22f, 0.42f, 0.78f);
            bg.sprite = art.LoadingBg;
            bg.raycastTarget = true;
            if (art.LoadingBg)
            {
                // Cover the screen whatever its aspect, keeping the art's proportions.
                var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = art.LoadingBg.rect.width / art.LoadingBg.rect.height;
            }

            var top = UIKit.Rect("Title", root, new Vector2(0.5f, 1f), new Vector2(0, -330), new Vector2(1000, 400));
            UIKit.Text("Hole", top, "HOLE", 190, Color.white, new Vector2(0, 70), new Vector2(1000, 210), 0.3f);
            UIKit.Text("Eater", top, "EATER", 150, new Color(1f, 0.85f, 0.25f), new Vector2(0, -95), new Vector2(1000, 170), 0.3f);

            var bottom = UIKit.Rect("Bottom", root, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(900, 300));
            m_tip = UIKit.Text("Tip", bottom, "", 40, Color.white, new Vector2(0, 110), new Vector2(900, 60), 0.25f);
            var track = UIKit.Image("Track", bottom, art.BarBack ? art.BarBack : art.Pill, Color.white, new Vector2(0, 10), new Vector2(820, 70), true);
            var fill = UIKit.Image("Fill", track.transform, art.BarFill ? art.BarFill : art.Pill, art.BarFill ? Color.white : new Color(0.3f, 0.95f, 0.15f), Vector2.zero, Vector2.zero, true).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.04f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(8f, 8f);
            fill.offsetMax = new Vector2(-8f, -8f);
            m_fill = fill;
            m_percent = UIKit.Text("Percent", track.transform, "0%", 38, Color.white, Vector2.zero, new Vector2(820, 60), 0.3f);
            UIKit.Text("Loading", bottom, "LOADING...", 34, new Color(0.85f, 0.9f, 1f), new Vector2(0, -75), new Vector2(900, 50), 0.25f);
            SetProgress(0f);
        }
    }
}
