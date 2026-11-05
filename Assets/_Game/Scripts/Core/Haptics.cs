using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// One short medium pulse, for the moments that earn it: size up, power-up, kill, a whole building, goal reached.
    /// Android uses VibrationEffect (duration + amplitude), iOS Handheld.Vibrate. Settings turns it off (Meta.HapticsOn).
    /// </summary>
    public static class Haptics
    {
        const long PulseMs = 28;
        const int PulseAmplitude = 140;
        /// <summary>Two events at the same moment (Grow power-up and its size up) give one pulse.</summary>
        const float MinGap = 0.1f;

        static float s_next;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject s_vibrator;
        static int s_sdk = -1;

        static AndroidJavaObject Vibrator
        {
            get
            {
                if (s_vibrator != null) return s_vibrator;
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                s_vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                s_sdk = version.GetStatic<int>("SDK_INT");
                return s_vibrator;
            }
        }
#endif

        /// <param name="reason">Goes to the log (logcat on a phone), so a pulse can be traced to what caused it.</param>
        public static void Play(string reason)
        {
            if (!Meta.HapticsOn || Time.unscaledTime < s_next) return;
            s_next = Time.unscaledTime + MinGap;
            Debug.Log("[Haptics] " + reason);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var v = Vibrator;
                if (v == null) return;
                if (s_sdk >= 26)
                {
                    using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                    using var e = effect.CallStatic<AndroidJavaObject>("createOneShot", PulseMs, PulseAmplitude);
                    v.Call("vibrate", e);
                }
                else v.Call("vibrate", PulseMs);
            }
            catch (System.Exception) { }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID || UNITY_IOS
        // Referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the Android manifest.
        static void EnsurePermission() => Handheld.Vibrate();
#endif
    }
}
