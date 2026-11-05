using System;
using UnityEngine;

namespace HoleGame
{
    public enum SwallowClass { Small, Medium, Vehicle, Building }

    /// <summary>How one kind of object drops into a hole (Edible.SinkStep, HoleManager). Values live in GameplayVFXProfile.</summary>
    [Serializable]
    public class SwallowProfile
    {
        [Tooltip("Seconds on the rim, moved by physics, before the scripted drop.")]
        public float TipSeconds = 0.15f;
        [Tooltip("Downward acceleration of the drop, m/s².")]
        public float Acceleration = 45f;
        [Tooltip("How fast it is drawn to the hole's middle.")]
        public float Centering = 6f;
        [Tooltip("Degrees a second it tips towards the middle.")]
        public float TipSpeed = 160f;
        [Tooltip("It stops tipping at this angle.")]
        public float MaxTipAngle = 70f;
    }

    /// <summary>Game events for feedback systems, so they need no links to one another.</summary>
    public static class SwallowEventDispatcher
    {
        public static event Action<Edible, Hole> SwallowStarted;
        /// <summary>The object, the hole, and seconds from the start of its fall.</summary>
        public static event Action<Edible, Hole, float> SwallowCompleted;
        public static event Action<Hole, int> HoleSizeIncreased;
        public static event Action GameplayStarted;

        public static void RaiseStarted(Edible e, Hole h) => SwallowStarted?.Invoke(e, h);
        public static void RaiseCompleted(Edible e, Hole h, float seconds) => SwallowCompleted?.Invoke(e, h, seconds);
        public static void RaiseSizeUp(Hole h, int level) => HoleSizeIncreased?.Invoke(h, level);
        public static void RaiseGameplayStarted() => GameplayStarted?.Invoke();
    }
}
