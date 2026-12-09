using System;
using System.IO;
using System.Text;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// On-device performance log for test builds.
    /// - Overlay (bottom-left): FPS, worst frame, batches, triangles, GC per frame, memory, culler counts.
    ///   Tap it to expand/collapse; the "CULL" button switches RenderCuller on/off to compare on the phone.
    /// - CSV: one row per second while a level is playing, in Application.persistentDataPath/perf_log.csv,
    ///   plus a summary row (and a "[Perf]" logcat line) at the end of every level.
    /// Some counters (batches, triangles) only exist in Development Builds; they show "-" otherwise.
    /// </summary>
    public class PerfMonitor : MonoBehaviour
    {
        /// <summary>FPS overlay and perf CSV: on in development (test) builds only, never in the normal game.</summary>
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        public static bool Show = true;
#else
        public static bool Show = false;
#endif

        public static PerfMonitor I { get; private set; }

        // Set by GameManager.
        public static string Level = "-";
        public static bool Playing;
        public static Hole Player;
        public static RenderCuller Culler;
        public static MapRuntime Map;

        const float HitchMs = 33.4f;
        static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        ProfilerRecorder m_batches, m_setPass, m_tris, m_gcAlloc, m_usedMem;
        readonly FrameTiming[] m_timing = new FrameTiming[1];
        int m_timedFrames;
        TextMeshProUGUI m_text, m_cullLabel;
        Image m_cullBack;
        bool m_expanded = true;

        // 1-second window
        float m_windowStart;
        int m_frames, m_hitches;
        float m_worstMs, m_mainMsSum, m_gpuMsSum;
        long m_batchSum, m_batchMax, m_setPassSum, m_trisSum, m_trisMax, m_gcSum;

        // whole level
        bool m_wasPlaying;
        float m_levelStart;
        int m_levelFrames, m_levelHitches, m_levelWindows;
        float m_levelWorstMs, m_levelMinFps = float.MaxValue;
        long m_levelBatchMax, m_levelTrisMax, m_levelGcSum;
        string m_levelName = "-";

        StreamWriter m_log;
        readonly StringBuilder m_sb = new StringBuilder(512);
        float m_nextFlush;

        public static string LogPath => Path.Combine(Application.persistentDataPath, "perf_log.csv");

        public static void Create()
        {
            if (!Show || I) return;
            var go = new GameObject("PerfMonitor");
            DontDestroyOnLoad(go);
            go.AddComponent<PerfMonitor>();
        }

        void Awake()
        {
            I = this;
            m_batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            m_setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            m_tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            m_gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            m_usedMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            BuildOverlay();
            OpenLog();
            m_windowStart = Time.unscaledTime;
        }

        void OnDestroy()
        {
            m_batches.Dispose(); m_setPass.Dispose(); m_tris.Dispose();
            m_gcAlloc.Dispose(); m_usedMem.Dispose();
            m_log?.Dispose();
            m_log = null;
        }

        void OpenLog()
        {
            try
            {
                bool fresh = !File.Exists(LogPath) || new FileInfo(LogPath).Length > 4 * 1024 * 1024;
                m_log = new StreamWriter(LogPath, !fresh, Encoding.UTF8);
                m_log.WriteLine($"# session {DateTime.Now:yyyy-MM-dd HH:mm:ss} device={SystemInfo.deviceModel} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} ram={SystemInfo.systemMemorySize}MB screen={Screen.width}x{Screen.height} dev={Debug.isDebugBuild}");
                m_log.WriteLine("time,level,fps,worst_ms,hitches,cpu_ms,gpu_ms,batches,batches_max,setpass,tris_k,tris_max_k,gc_kb_frame,mem_mb,hole_size,objects,hidden,shadow_off,cull,moving");
                m_log.Flush();
                Debug.Log($"[Perf] logging to {LogPath}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Perf] cannot open log: {ex.Message}");
                m_log = null;
            }
        }

        static long Last(ProfilerRecorder r) => r.Valid ? r.LastValue : -1;

        void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            m_frames++;
            if (ms > m_worstMs) m_worstMs = ms;
            if (ms > HitchMs) m_hitches++;
            long b = Last(m_batches), t = Last(m_tris);
            m_batchSum += b; m_batchMax = Math.Max(m_batchMax, b);
            m_setPassSum += Last(m_setPass);
            m_trisSum += t; m_trisMax = Math.Max(m_trisMax, t);
            m_gcSum += Math.Max(0, Last(m_gcAlloc));
            // CPU work on the main thread (without the wait for the next frame) and GPU time, when the platform reports them.
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, m_timing) > 0 && m_timing[0].cpuMainThreadFrameTime > 0)
            {
                m_mainMsSum += (float)(m_timing[0].cpuMainThreadFrameTime - m_timing[0].cpuMainThreadPresentWaitTime);
                m_gpuMsSum += (float)m_timing[0].gpuFrameTime;
                m_timedFrames++;
            }

            if (Playing && !m_wasPlaying) BeginLevel();
            else if (!Playing && m_wasPlaying) EndLevel();
            m_wasPlaying = Playing;

            float elapsed = Time.unscaledTime - m_windowStart;
            if (elapsed >= 1f) CloseWindow(elapsed);
        }

        void CloseWindow(float elapsed)
        {
            int f = Mathf.Max(1, m_frames);
            float fps = m_frames / elapsed;
            bool valid = m_batches.Valid;
            long batches = valid ? m_batchSum / f : -1, setPass = m_setPass.Valid ? m_setPassSum / f : -1;
            long trisK = m_tris.Valid ? m_trisSum / f / 1000 : -1, trisMaxK = m_tris.Valid ? m_trisMax / 1000 : -1;
            float gcKb = m_gcAlloc.Valid ? m_gcSum / (float)f / 1024f : -1f;
            float mainMs = m_timedFrames > 0 ? m_mainMsSum / m_timedFrames : -1f;
            float gpuMs = m_timedFrames > 0 && m_gpuMsSum > 0f ? m_gpuMsSum / m_timedFrames : -1f;
            long memMb = m_usedMem.Valid ? m_usedMem.LastValue / (1024 * 1024) : -1;
            int size = Player ? Player.SizeLevel : 0;
            int objects = Culler ? Culler.Total : 0, hidden = Culler ? Culler.HiddenCount : 0, shadowOff = Culler ? Culler.ShadowOffCount : 0;
            // Objects tipping or dropping into a hole run physics: a lag spike when the hole sweeps a dense spot shows here.
            int moving = 0;
            if (Map != null)
                foreach (var e in Map.Edibles)
                    if (e && (e.Current == Edible.State.Loose || e.Current == Edible.State.Falling)) moving++;

            if (Playing)
            {
                m_levelFrames += m_frames;
                m_levelHitches += m_hitches;
                m_levelWindows++;
                m_levelWorstMs = Mathf.Max(m_levelWorstMs, m_worstMs);
                m_levelMinFps = Mathf.Min(m_levelMinFps, fps);
                m_levelBatchMax = Math.Max(m_levelBatchMax, m_batchMax);
                m_levelTrisMax = Math.Max(m_levelTrisMax, m_trisMax);
                m_levelGcSum += m_gcSum;

                if (m_log != null)
                {
                    m_sb.Clear();
                    m_sb.Append((Time.unscaledTime - m_levelStart).ToString("F0", Inv)).Append(',').Append(m_levelName).Append(',')
                        .Append(fps.ToString("F1", Inv)).Append(',').Append(m_worstMs.ToString("F1", Inv)).Append(',').Append(m_hitches).Append(',')
                        .Append(mainMs.ToString("F2", Inv)).Append(',').Append(gpuMs.ToString("F2", Inv)).Append(',').Append(batches).Append(',').Append(m_batchMax).Append(',').Append(setPass).Append(',')
                        .Append(trisK).Append(',').Append(trisMaxK).Append(',').Append(gcKb.ToString("F1", Inv)).Append(',').Append(memMb).Append(',')
                        .Append(size).Append(',').Append(objects).Append(',').Append(hidden).Append(',').Append(shadowOff).Append(',')
                        .Append(RenderCuller.Enabled ? 1 : 0).Append(',').Append(moving);
                    m_log.WriteLine(m_sb.ToString());
                    if (Time.unscaledTime >= m_nextFlush) { m_log.Flush(); m_nextFlush = Time.unscaledTime + 5f; }
                }
            }

            if (m_text)
            {
                m_sb.Clear();
                string color = fps >= 55f ? "#7CFF4F" : fps >= 40f ? "#FFD84A" : "#FF6B6B";
                m_sb.Append("<color=").Append(color).Append('>').Append(fps.ToString("F0", Inv)).Append(" FPS</color>  worst ").Append(m_worstMs.ToString("F0", Inv)).Append("ms");
                if (m_expanded)
                {
                    m_sb.Append("\nCPU ").Append(mainMs >= 0 ? mainMs.ToString("F1", Inv) + "ms" : "-").Append("  GPU ").Append(gpuMs >= 0 ? gpuMs.ToString("F1", Inv) + "ms" : "-").Append("  hitch ").Append(m_hitches);
                    m_sb.Append("\nbatch ").Append(batches >= 0 ? batches.ToString() : "-").Append(" (max ").Append(valid ? m_batchMax.ToString() : "-").Append(")  setpass ").Append(setPass >= 0 ? setPass.ToString() : "-");
                    m_sb.Append("\ntris ").Append(trisK >= 0 ? trisK + "k" : "-").Append("  GC ").Append(gcKb >= 0 ? gcKb.ToString("F1", Inv) + "KB/f" : "-").Append("  mem ").Append(memMb >= 0 ? memMb + "MB" : "-");
                    m_sb.Append("\nobj ").Append(objects).Append("  hidden ").Append(hidden).Append("  noShadow ").Append(shadowOff).Append("  size ").Append(size).Append("  falling ").Append(moving);
                }
                m_text.text = m_sb.ToString();
            }

            m_frames = m_hitches = 0;
            m_worstMs = m_mainMsSum = m_gpuMsSum = 0f;
            m_timedFrames = 0;
            m_batchSum = m_batchMax = m_setPassSum = m_trisSum = m_trisMax = m_gcSum = 0;
            m_windowStart = Time.unscaledTime;
        }

        void BeginLevel()
        {
            m_levelName = Level;
            m_levelStart = Time.unscaledTime;
            m_levelFrames = m_levelHitches = m_levelWindows = 0;
            m_levelWorstMs = 0f;
            m_levelMinFps = float.MaxValue;
            m_levelBatchMax = m_levelTrisMax = m_levelGcSum = 0;
        }

        void EndLevel()
        {
            float secs = Time.unscaledTime - m_levelStart;
            if (secs < 2f || m_levelWindows == 0) return;
            float avgFps = m_levelFrames / secs;
            float gcKb = m_levelFrames > 0 ? m_levelGcSum / (float)m_levelFrames / 1024f : 0f;
            var line = FormattableString.Invariant($"# summary level={m_levelName} secs={secs:F0} avg_fps={avgFps:F1} min_fps={m_levelMinFps:F1} worst_ms={m_levelWorstMs:F0} hitches={m_levelHitches} batches_max={m_levelBatchMax} tris_max_k={m_levelTrisMax / 1000} gc_kb_frame={gcKb:F1} cull={(RenderCuller.Enabled ? 1 : 0)}");
            Debug.Log("[Perf] " + line.Substring(2));
            if (m_log != null) { m_log.WriteLine(line); m_log.Flush(); }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) m_log?.Flush();
        }

        // ---------------------------------------------------------------- overlay

        void BuildOverlay()
        {
            var canvasGo = new GameObject("PerfCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 0f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
            panel.SetParent(canvasGo.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 0f);
            panel.anchoredPosition = new Vector2(16f, 16f);
            panel.sizeDelta = new Vector2(640f, 250f);
            var back = panel.GetComponent<Image>();
            back.color = new Color(0f, 0f, 0f, 0.55f);
            panel.GetComponent<Button>().onClick.AddListener(() =>
            {
                m_expanded = !m_expanded;
                panel.sizeDelta = new Vector2(640f, m_expanded ? 250f : 56f);
            });

            m_text = new GameObject("Stats", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var trt = m_text.rectTransform;
            trt.SetParent(panel, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 6f);
            trt.offsetMax = new Vector2(-150f, -6f);
            if (GameArt.I && GameArt.I.Font) m_text.font = GameArt.I.Font;
            m_text.fontSize = 30f;
            m_text.color = Color.white;
            m_text.alignment = TextAlignmentOptions.TopLeft;
            m_text.textWrappingMode = TextWrappingModes.NoWrap;
            m_text.raycastTarget = false;
            m_text.text = "...";

            var cull = new GameObject("Cull", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
            cull.SetParent(panel, false);
            cull.anchorMin = cull.anchorMax = cull.pivot = new Vector2(1f, 1f);
            cull.anchoredPosition = new Vector2(-8f, -8f);
            cull.sizeDelta = new Vector2(130f, 64f);
            m_cullBack = cull.GetComponent<Image>();
            cull.GetComponent<Button>().onClick.AddListener(() =>
            {
                RenderCuller.Enabled = !RenderCuller.Enabled;
                RefreshCullButton();
            });
            m_cullLabel = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var lrt = m_cullLabel.rectTransform;
            lrt.SetParent(cull, false);
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            if (GameArt.I && GameArt.I.Font) m_cullLabel.font = GameArt.I.Font;
            m_cullLabel.fontSize = 26f;
            m_cullLabel.alignment = TextAlignmentOptions.Center;
            m_cullLabel.raycastTarget = false;
            RefreshCullButton();
        }

        void RefreshCullButton()
        {
            m_cullBack.color = RenderCuller.Enabled ? new Color(0.2f, 0.7f, 0.3f, 0.9f) : new Color(0.6f, 0.2f, 0.2f, 0.9f);
            m_cullLabel.text = RenderCuller.Enabled ? "CULL ON" : "CULL OFF";
        }
    }
}
