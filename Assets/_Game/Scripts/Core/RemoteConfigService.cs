using System;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Fetches and activates Firebase Remote Config once Firebase is ready (device builds only:
    /// the Firebase UPM packages ship no desktop library, so in the Editor the getters return their fallbacks).
    /// Read values with GetString/GetLong/GetDouble/GetBool after Ready.
    /// </summary>
    public static class RemoteConfigService
    {
        public static bool Ready { get; private set; }
        static bool s_started;

        public static void Init()
        {
            if (s_started) return;
            s_started = true;
#if !UNITY_EDITOR
            FirebaseService.WhenReady(Fetch);
#endif
        }

        static void Fetch()
        {
            Firebase.RemoteConfig.FirebaseRemoteConfig rc;
            try { rc = Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance; }
            catch (Exception e) { Debug.LogError("[RemoteConfig] no instance: " + e.Message); return; }

            // Development builds fetch every launch so console changes show at once; release keeps a 1 h cache.
            var interval = Debug.isDebugBuild ? TimeSpan.Zero : TimeSpan.FromHours(1);
            Firebase.Extensions.TaskExtension.ContinueWithOnMainThread(rc.FetchAsync(interval), fetch =>
            {
                if (fetch.IsFaulted || fetch.IsCanceled)
                    Debug.LogWarning("[RemoteConfig] fetch failed, using cached values: " + (fetch.Exception?.GetBaseException().Message ?? "canceled"));
                Firebase.Extensions.TaskExtension.ContinueWithOnMainThread(rc.ActivateAsync(), act =>
                {
                    if (act.IsFaulted) Debug.LogWarning("[RemoteConfig] activate failed: " + act.Exception?.GetBaseException().Message);
                    Ready = true;
                });
            });
        }

        public static string GetString(string key, string fallback = "")
        {
            if (!Ready) return fallback;
            var v = Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.GetValue(key);
            return v.Source == Firebase.RemoteConfig.ValueSource.StaticValue ? fallback : v.StringValue;
        }

        public static long GetLong(string key, long fallback = 0) =>
            long.TryParse(GetString(key, null), out var n) ? n : fallback;

        public static double GetDouble(string key, double fallback = 0) =>
            double.TryParse(GetString(key, null), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : fallback;

        public static bool GetBool(string key, bool fallback = false)
        {
            var s = GetString(key, null);
            if (s == null) return fallback;
            return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
        }
    }
}
