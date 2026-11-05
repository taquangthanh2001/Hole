using System;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Starts Firebase once (dependency check, Crashlytics) and tells the rest of the game when it is usable.
    /// Called from SdkBootstrap in the Loading scene. In the Editor Firebase is not started (events stay local).
    /// </summary>
    public static class FirebaseService
    {
        public static bool Ready { get; private set; }
        static bool s_started;
        static event Action s_onReady;

        public static void Init()
        {
            if (s_started) return;
            s_started = true;
#if UNITY_EDITOR
            Debug.Log("[Firebase] Editor: not started");
#else
            Firebase.Extensions.TaskExtension.ContinueWithOnMainThread(Firebase.FirebaseApp.CheckAndFixDependenciesAsync(), task =>
            {
                if (task.IsFaulted || task.IsCanceled || task.Result != Firebase.DependencyStatus.Available)
                {
                    Debug.LogError("[Firebase] unavailable: " + (task.IsFaulted ? task.Exception?.ToString() : task.Result.ToString()));
                    return;
                }
                // The app can still fail to start (no google-services config for this package in the build):
                // then Firebase stays off and the game plays on without it.
                try
                {
                    if (Firebase.FirebaseApp.DefaultInstance == null) throw new Exception("no default app");
                    Firebase.Crashlytics.Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                }
                catch (Exception e)
                {
                    Debug.LogError("[Firebase] app creation failed, running without Firebase: " + e.Message);
                    return;
                }
                Ready = true;
                Debug.Log("[Firebase] ready");
                var callbacks = s_onReady;
                s_onReady = null;
                if (callbacks != null)
                    foreach (Action cb in callbacks.GetInvocationList())
                    {
                        try { cb(); }
                        catch (Exception e) { Debug.LogError("[Firebase] ready callback failed: " + e); }
                    }
            });
#endif
        }

        /// <summary>Runs the action now if Firebase is ready, otherwise as soon as it is.</summary>
        public static void WhenReady(Action action)
        {
            if (!Ready) { s_onReady += action; return; }
            try { action(); }
            catch (Exception e) { Debug.LogError("[Firebase] callback failed: " + e); }
        }
    }
}
