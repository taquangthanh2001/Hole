using System;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// All tunable gameplay feedback, editable without touching code. The asset lives at
    /// Resources/GameplayVFXProfile (Tools/Hole Game/Create VFX Profile); without it the defaults here apply.
    /// Where the values come from: Docs/GameplayReconstruction/VFX/GameplayVFX_ReferenceAnalysis.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Hole Game/Gameplay VFX Profile", fileName = "GameplayVFXProfile")]
    public class GameplayVFXProfile : ScriptableObject
    {
        [Serializable]
        public class IntroSettings
        {
            public bool Enabled = true;
            [Tooltip("Seconds of rising from the Home view up to the aerial view. Unused after a level wipe.")]
            public float RiseSeconds = 0.45f;
            [Tooltip("Seconds resting at the aerial view.")]
            public float HoldSeconds = 0.3f;
            [Tooltip("Seconds of the fly-in.")]
            public float FlySeconds = 2.1f;
            [Tooltip("Aerial camera distance over the gameplay distance.")]
            public float DistanceScale = 4f;
            [Tooltip("Degrees added to the pitch at the aerial view: looks straighter down.")]
            public float PitchOffset = 18f;
            [Tooltip("Goes from 0 at the aerial view to 1 at gameplay.")]
            public AnimationCurve Curve = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.5f, 0.5f, 2.2f, 2.2f), new Keyframe(1f, 1f, 0f, 0f));
        }

        [Serializable]
        public class SwallowSettings
        {
            public SwallowProfile Small = new SwallowProfile { TipSeconds = 0.02f, Acceleration = 300f, Centering = 18f, TipSpeed = 240f, MaxTipAngle = 45f };
            public SwallowProfile Medium = new SwallowProfile { TipSeconds = 0.06f, Acceleration = 140f, Centering = 12f, TipSpeed = 320f, MaxTipAngle = 70f };
            public SwallowProfile Vehicle = new SwallowProfile { TipSeconds = 0.12f, Acceleration = 200f, Centering = 10f, TipSpeed = 260f, MaxTipAngle = 60f };
            public SwallowProfile Building = new SwallowProfile { TipSeconds = 0.18f, Acceleration = 70f, Centering = 5f, TipSpeed = 140f, MaxTipAngle = 45f };
            public SwallowProfile For(SwallowClass kind) => kind switch
            {
                SwallowClass.Small => Small,
                SwallowClass.Vehicle => Vehicle,
                SwallowClass.Building => Building,
                _ => Medium,
            };
        }

        [Serializable]
        public class ScoreSettings
        {
            public float LifeSeconds = 0.65f;
            public float PopScale = 1.25f;
            [Tooltip("Share of the life spent popping in.")]
            public float PopShare = 0.18f;
            [Tooltip("Rise in canvas units, easing out.")]
            public float Rise = 75f;
            [Tooltip("Share of the life spent fading at the end.")]
            public float FadeShare = 0.4f;
        }

        [Serializable]
        public class SizeUpSettings
        {
            [Tooltip("The hole's look grows by this much for a moment. Its real size for swallowing does not change.")]
            public float Punch = 0.28f;
            public float PunchRiseSeconds = 0.2f;
            public float PunchSettleSeconds = 0.33f;
            [Tooltip("Seconds of the glow around the rim.")]
            public float GlowSeconds = 0.7f;
            [Tooltip("Brightness of the glow around the rim.")]
            public float GlowPeak = 1.7f;
            public float TextSeconds = 1f;
            [Tooltip("Seconds of the ring that spreads out from the hole.")]
            public float ShockwaveSeconds = 0.55f;
            [Tooltip("Where the ring ends, in hole radii.")]
            public float ShockwaveReach = 3.2f;
            public float ShockwaveBrightness = 2.2f;
        }

        [Serializable]
        public class ChewSettings
        {
            public bool Enabled = true;
            [Tooltip("How far the hole's look squashes with each swallow. Its real size does not change.")]
            public float Amount = 0.09f;
            public float Seconds = 0.26f;
        }

        [Serializable]
        public class BuildingShakeSettings
        {
            public bool Enabled = true;
            [Header("2 sizes short")]
            public float LightMove = 0.03f;
            public float LightTilt = 0.4f;
            public float LightRate = 11f;
            [Header("1 size short")]
            public float HardMove = 0.1f;
            public float HardTilt = 1.3f;
            public float HardRate = 17f;
        }

        [Serializable]
        public class OcclusionSettings
        {
            [Range(0.05f, 1f)] public float Alpha = 0.35f;
            public float FadeSeconds = 0.2f;
            public float RestoreSeconds = 0.3f;
        }

        [Serializable]
        public class FeedbackSettings
        {
            [Tooltip("Screen shake on swallowed buildings, kills and being swallowed.")]
            public bool CameraShake;
            [Tooltip("The COMBO popup. The bonus points stay either way.")]
            public bool ComboPopup;
            [Tooltip("The arrow beside the player's hole showing where it is heading.")]
            public bool DirectionArrow = true;
        }

        public IntroSettings Intro = new IntroSettings();
        public SwallowSettings Swallow = new SwallowSettings();
        public ScoreSettings Score = new ScoreSettings();
        public SizeUpSettings SizeUp = new SizeUpSettings();
        public ChewSettings Chew = new ChewSettings();
        public BuildingShakeSettings BuildingShake = new BuildingShakeSettings();
        public OcclusionSettings Occlusion = new OcclusionSettings();
        public FeedbackSettings Feedback = new FeedbackSettings();

        static GameplayVFXProfile s_instance;

        public static GameplayVFXProfile I
        {
            get
            {
                if (!s_instance) s_instance = Resources.Load<GameplayVFXProfile>("GameplayVFXProfile");
                if (!s_instance) s_instance = CreateInstance<GameplayVFXProfile>();
                return s_instance;
            }
        }
    }
}
