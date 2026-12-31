#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoleGame
{
    /// <summary>
    /// Hands-free FPS test on a phone (development builds only). Push a file named perf_run.txt to the app's files
    /// folder (adb push perf_run.txt /sdcard/Android/data/&lt;package&gt;/files/), start the game: every level is played
    /// by the bot (AUTO) for up to the given number of seconds, one after another, and PerfMonitor writes perf_log.csv.
    /// File content: "seconds" or "seconds first last" (level numbers from 1). The file is deleted when the run starts.
    /// A/B mode: first line "ab level seconds", then one line per run: "label key=value ..." with keys
    /// scale (render scale), msaa (1/2/4), shadow (0 off, 1 hard, 2 soft), fader (0/1),
    /// size (N = the player's hole stands still at size N: same picture every run), groundcast (0 = ground casts no shadow),
    /// models / ground / sea / scenery = 0 (not drawn), hud = 0 (screen UI off), post = 0 (no post-processing): diagnostics only. Results in perf_ab.txt.
    /// </summary>
    public class DevPerfRun : MonoBehaviour
    {
        public static void Create(GameObject host) => host.AddComponent<DevPerfRun>();

        string m_text;

        IEnumerator AbRun(string _)
        {
            var lines = m_text.Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            var head = lines[0].Split(new[] { ' ', '\t', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
            int level = head.Length > 1 ? int.Parse(head[1]) - 1 : 0;
            float seconds = head.Length > 2 ? float.Parse(head[2], System.Globalization.CultureInfo.InvariantCulture) : 45f;
            var gm = GameManager.Instance;
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            int msaa0 = pipeline ? pipeline.msaaSampleCount : 1;
            var outPath = Path.Combine(Application.persistentDataPath, "perf_ab.txt");
            File.AppendAllText(outPath, $"# ab {System.DateTime.Now:s} level {level + 1} {seconds}s\n");
            GameManager.DebugAutopilot = true;
            var timing = new FrameTiming[1];
            for (int li = 1; li < lines.Length; li++)
            {
                var parts = lines[li].Split(new[] { ' ', '\t', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                string label = parts[0];
                GameManager.DebugAutopilot = !HasKey(parts, "size");
                gm.DebugPlay(level);
                float wait = 0f;
                while (PerfMonitor.Playing && wait < 10f) { wait += Time.unscaledDeltaTime; yield return null; }
                wait = 0f;
                while (!PerfMonitor.Playing && wait < 60f) { wait += Time.unscaledDeltaTime; yield return null; }
                yield return new WaitForSecondsRealtime(1f);

                // defaults, then this run's changes
                float scale = -1f; int msaa = msaa0, shadow = -1, fader = 1, size = 0, groundcast = 1, models = 1, groundv = 1, sea = 1, scenery = 1, hud = 1, post = 1;
                for (int k = 1; k < parts.Length; k++)
                {
                    var kv = parts[k].Split('=');
                    if (kv.Length != 2) continue;
                    float v = float.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture);
                    switch (kv[0]) { case "scale": scale = v; break; case "msaa": msaa = (int)v; break; case "shadow": shadow = (int)v; break; case "fader": fader = (int)v; break; case "size": size = (int)v; break; case "groundcast": groundcast = (int)v; break; case "models": models = (int)v; break; case "ground": groundv = (int)v; break; case "sea": sea = (int)v; break; case "scenery": scenery = (int)v; break; case "hud": hud = (int)v; break; case "post": post = (int)v; break; }
                }
                float scale0 = pipeline ? pipeline.renderScale : 1f;
                if (scale > 0f) RenderSharpness.ForceScale = scale;
                var casts = new System.Collections.Generic.List<Renderer>();
                if (groundcast == 0) foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.sharedMaterial && r.sharedMaterial.shader && r.sharedMaterial.shader.name == "Hole/Ground Surfaces" && r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; casts.Add(r); }
                if (size > 0 && PerfMonitor.Player) { PerfMonitor.Player.ForceLevel(size); yield return new WaitForSecondsRealtime(5f); }
                var offR = new System.Collections.Generic.List<Renderer>();
                if (models == 0 || groundv == 0 || sea == 0 || scenery == 0)
                    foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        if (r.forceRenderingOff || string.IsNullOrEmpty(r.gameObject.scene.name)) continue;
                        if (!r.gameObject.scene.name.StartsWith("L_")) continue;
                        bool edible = r.GetComponentInParent<Edible>() != null;
                        string sh = r.sharedMaterial && r.sharedMaterial.shader ? r.sharedMaterial.shader.name : "";
                        bool water = sh.Contains("Water");
                        bool grnd = !edible && !water && (r.gameObject.layer == GameLayers.Ground || sh == "Hole/Ground Surfaces");
                        bool off = edible ? models == 0 : water ? sea == 0 : grnd ? groundv == 0 : scenery == 0;
                        if (off) { r.forceRenderingOff = true; offR.Add(r); }
                    }
                var offC = new System.Collections.Generic.List<Canvas>();
                if (hud == 0) foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas && c.enabled && c.name != "PerfCanvas") { c.enabled = false; offC.Add(c); }
                var camData = Camera.main ? Camera.main.GetComponent<UniversalAdditionalCameraData>() : null;
                bool post0 = camData && camData.renderPostProcessing;
                if (camData && post == 0) camData.renderPostProcessing = false;
                Debug.Log($"[AB] {label}: off renderers {offR.Count}, canvases {offC.Count}");
                Debug.Log($"[AB] {label}: ground casts off {casts.Count}, size {(PerfMonitor.Player ? PerfMonitor.Player.SizeLevel : -1)}");
                if (pipeline) pipeline.msaaSampleCount = msaa;
                Light sun = RenderSettings.sun;
                if (!sun) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
                var shadow0 = sun ? sun.shadows : LightShadows.None;
                if (sun && shadow >= 0) sun.shadows = shadow == 0 ? LightShadows.None : shadow == 1 ? LightShadows.Hard : LightShadows.Soft;
                var cam = Camera.main;
                var fade = cam ? cam.GetComponent<OccluderFader>() : null;
                if (fade && fader == 0) { fade.ResetAll(); fade.enabled = false; }

                yield return new WaitForSecondsRealtime(2f);
                int frames = 0, timed = 0, hitches = 0; float t = 0f, gpu = 0f, cpu = 0f, worst = 0f;
                while (t < seconds && PerfMonitor.Playing)
                {
                    yield return null;
                    float dt = Time.unscaledDeltaTime;
                    t += dt; frames++;
                    if (dt > worst) worst = dt;
                    if (dt > 0.0334f) hitches++;
                    if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) { gpu += (float)timing[0].gpuFrameTime; cpu += (float)timing[0].cpuMainThreadFrameTime; timed++; }
                }
                var line = Inv($"{label} fps={frames / Mathf.Max(0.01f, t):F1} worst={worst * 1000f:F0}ms slow={hitches * 100f / Mathf.Max(1, frames):F0}% gpu={(timed > 0 ? gpu / timed : -1):F1} cpu={(timed > 0 ? cpu / timed : -1):F1} secs={t:F0} | {lines[li].Trim()}");
                Debug.Log("[AB] " + line);
                File.AppendAllText(outPath, line + "\n");

                RenderSharpness.ForceScale = null;
                if (pipeline) pipeline.renderScale = scale0;
                if (pipeline) pipeline.msaaSampleCount = msaa0;
                if (sun) sun.shadows = shadow0;
                if (fade) fade.enabled = true;
                foreach (var r in casts) if (r) r.shadowCastingMode = ShadowCastingMode.On;
                foreach (var r in offR) if (r) r.forceRenderingOff = false;
                foreach (var c in offC) if (c) c.enabled = true;
                if (camData) camData.renderPostProcessing = post0;
            }
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "perf_run_done.txt"), System.DateTime.Now.ToString("s"));
        }

        static bool HasKey(string[] parts, string key) { for (int k = 1; k < parts.Length; k++) if (parts[k].StartsWith(key + "=")) return true; return false; }

        static string Inv(System.FormattableString f) => System.FormattableString.Invariant(f);

        IEnumerator Start()
        {
            var path = Path.Combine(Application.persistentDataPath, "perf_run.txt");
            if (!File.Exists(path)) yield break;
            m_text = File.ReadAllText(path);
            var args = m_text.Split(new[] { ' ', '\n', '\r', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            File.Delete(path);
            var gm = GameManager.Instance;
            while (!gm || !gm.IsReady) { yield return null; gm = GameManager.Instance; }
            yield return new WaitForSecondsRealtime(2f);
            if (args.Length > 0 && args[0] == "ab") { yield return AbRun(File.Exists(path) ? null : path); yield break; }
            float seconds = args.Length > 0 && float.TryParse(args[0], out var s) ? s : 150f;
            int first = args.Length > 1 && int.TryParse(args[1], out var a) ? a - 1 : 0;
            int last = args.Length > 2 && int.TryParse(args[2], out var b) ? b - 1 : gm.DebugLevelCount - 1;
            GameManager.DebugAutopilot = true;
            for (int i = first; i <= last && i < gm.DebugLevelCount; i++)
            {
                Debug.Log($"[PerfRun] level {i + 1}");
                gm.DebugPlay(i);
                float wait = 0f;
                while (PerfMonitor.Playing && wait < 10f) { wait += Time.unscaledDeltaTime; yield return null; }
                wait = 0f;
                while (!PerfMonitor.Playing && wait < 60f) { wait += Time.unscaledDeltaTime; yield return null; }
                float start = Time.unscaledTime;
                while (PerfMonitor.Playing && Time.unscaledTime - start < seconds) yield return null;
                yield return new WaitForSecondsRealtime(3f);
            }
            Debug.Log("[PerfRun] done");
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "perf_run_done.txt"), System.DateTime.Now.ToString("s"));
        }
    }
}
#endif
