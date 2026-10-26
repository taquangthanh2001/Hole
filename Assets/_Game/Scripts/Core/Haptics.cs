using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Short vibration pulses. Android uses VibrationEffect (duration + amplitude); other platforms only
    /// get the strong pulse through Handheld.Vibrate. Rate limited so a swallow burst does not buzz constantly.
    /// </summary>
    public static class Haptics
    {
        public enum Strength { Light, Medium, Heavy }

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

        public static void Play(Strength strength)
        {
            if (!Meta.HapticsOn || Time.unscaledTime < s_next) return;
            s_next = Time.unscaledTime + (strength == Strength.Light ? 0.08f : 0.15f);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                long ms = strength == Strength.Light ? 12 : strength == Strength.Medium ? 28 : 60;
                int amp = strength == Strength.Light ? 60 : strength == Strength.Medium ? 140 : 255;
                var v = Vibrator;
                if (v == null) return;
                if (s_sdk >= 26)
                {
                    using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                    using var e = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amp);
                    v.Call("vibrate", e);
                }
                else v.Call("vibrate", ms);
            }
            catch (System.Exception) { }
#elif UNITY_IOS || UNITY_ANDROID
            if (strength == Strength.Heavy) Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID || UNITY_IOS
        // Referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the Android manifest.
        static void EnsurePermission() => Handheld.Vibrate();
#endif
    }
}
