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
                if (task.Result != Firebase.DependencyStatus.Available)
                {
                    Debug.LogError("[Firebase] unavailable: " + task.Result);
                    return;
                }
                Firebase.Crashlytics.Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                Ready = true;
                Debug.Log("[Firebase] ready");
                s_onReady?.Invoke();
                s_onReady = null;
            });
#endif
        }

        /// <summary>Runs the action now if Firebase is ready, otherwise as soon as it is.</summary>
        public static void WhenReady(Action action)
        {
            if (Ready) action();
            else s_onReady += action;
        }
    }
}
