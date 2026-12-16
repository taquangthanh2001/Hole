using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoleGame
{
    /// <summary>
    /// Draws at the screen's full resolution and steps down only when the phone cannot keep up
    /// (the fixed 0.75 of the pipeline asset made everything soft, also on fast phones).
    /// 2026-12-16 (user: the build must look like the editor): no step down any more, always full resolution.
    /// Put 0.9f, 0.8f back after 1f to let slow phones trade sharpness for FPS again.
    /// </summary>
    public class RenderSharpness : MonoBehaviour
    {
        static readonly float[] Steps = { 1f };
        const float SlowFps = 38f;
        const float SlowSeconds = 4f;

        UniversalRenderPipelineAsset m_pipeline;
        float m_original;
        int m_step;
        float m_time, m_slow;
        int m_frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var go = new GameObject("RenderSharpness");
            DontDestroyOnLoad(go);
            go.AddComponent<RenderSharpness>();
        }

        void Awake()
        {
            m_pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!m_pipeline) { enabled = false; return; }
            m_original = m_pipeline.renderScale;
            m_pipeline.renderScale = Steps[0];
        }

        void OnDestroy()
        {
            // The pipeline is an asset: put its value back so play mode does not leave it changed.
            if (m_pipeline) m_pipeline.renderScale = m_original;
        }

        /// <summary>Test builds: holds the render scale at this value (A/B FPS runs).</summary>
        public static float? ForceScale;

        void Update()
        {
            if (ForceScale.HasValue) { m_pipeline.renderScale = ForceScale.Value; return; }
            // The editor's frame rate says nothing about a phone's.
            if (Application.isEditor || m_step == Steps.Length - 1) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.25f) { m_time = 0f; m_frames = 0; return; }   // loading or coming back to the app
            m_time += dt;
            m_frames++;
            if (m_time < 1f) return;
            m_slow = m_frames / m_time < SlowFps ? m_slow + m_time : 0f;
            m_time = 0f;
            m_frames = 0;
            if (m_slow < SlowSeconds) return;
            m_slow = 0f;
            m_pipeline.renderScale = Steps[++m_step];
        }
    }
}
