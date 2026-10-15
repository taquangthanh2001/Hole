using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Animator controllers for the city's people. The ripped characters keep their Animator + avatar but lost
    /// the scripts that assigned a controller, so they stood in T-pose. MapRuntime hands these out on load.
    /// Lives in Resources so maps can load it without a scene reference.
    /// </summary>
    [CreateAssetMenu(menuName = "Hole Game/Character Animation Set")]
    public class CharacterAnimationSet : ScriptableObject
    {
        public const string ResourcePath = "CharacterAnimations";

        public RuntimeAnimatorController[] Idle;
        public RuntimeAnimatorController[] Dance;
        public RuntimeAnimatorController[] Walk;
        public RuntimeAnimatorController[] Run;
        public RuntimeAnimatorController[] Fall;
        [Range(0f, 1f)] public float IdleDanceChance = 0.3f;
        [Range(0f, 1f)] public float WalkerRunChance = 0.25f;

        static CharacterAnimationSet s_current;
        public static CharacterAnimationSet Current => s_current ? s_current : s_current = Resources.Load<CharacterAnimationSet>(ResourcePath);

        /// <summary>Controller for a designer-chosen style; null for Random (caller decides).</summary>
        public RuntimeAnimatorController ForStyle(CharacterStyle style)
        {
            RuntimeAnimatorController Named(RuntimeAnimatorController[] list, string part)
            {
                var hits = System.Array.FindAll(list ?? new RuntimeAnimatorController[0], c => c && c.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0);
                return hits.Length > 0 ? hits[Random.Range(0, hits.Length)] : Pick(list);
            }
            switch (style)
            {
                case CharacterStyle.Idle: return Named(Idle, "Stand");
                case CharacterStyle.Happy: return Named(Idle, "Happy");
                case CharacterStyle.Cry: return Named(Idle, "Cry");
                case CharacterStyle.Meditate: return Named(Idle, "Meditate");
                case CharacterStyle.Dance: return Pick(Dance);
                case CharacterStyle.Samba: return Named(Dance, "Samba");
                case CharacterStyle.HipHop: return Named(Dance, "HipHop");
                case CharacterStyle.Belly: return Named(Dance, "Belly");
                case CharacterStyle.Flair: return Named(Dance, "Flair");
                case CharacterStyle.Jump: return Named(Dance, "Jump");
                default: return null;
            }
        }

        public static RuntimeAnimatorController Pick(RuntimeAnimatorController[] list) =>
            list == null || list.Length == 0 ? null : list[Random.Range(0, list.Length)];

        /// <summary>Start a controller at a random point so a crowd does not move in sync.</summary>
        public static void Apply(Animator animator, RuntimeAnimatorController controller)
        {
            if (!animator || !controller) return;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            animator.speed = Random.Range(0.85f, 1.15f);
            animator.Update(Random.Range(0f, 2f));
        }
    }
}
