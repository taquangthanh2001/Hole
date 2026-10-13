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
