using UnityEngine;

namespace HoleGame
{
    public enum CharacterStyle { Random, Idle, Happy, Cry, Meditate, Dance, Samba, HipHop, Belly, Flair, Jump }

    /// <summary>
    /// What a placed person does (set from the Level Designer). Without this component people get a random
    /// idle / dance, and walkers on routes always walk or jog.
    /// </summary>
    public class CharacterBehaviour : MonoBehaviour
    {
        public CharacterStyle Style = CharacterStyle.Random;
        [Tooltip("Run away when a hole that can eat them comes close.")]
        public bool PanicWhenHoleNear = true;

        public static string Icon(CharacterStyle s)
        {
            switch (s)
            {
                case CharacterStyle.Idle: return "◼ Idle";
                case CharacterStyle.Happy: return "☺ Happy";
                case CharacterStyle.Cry: return "☹ Cry";
                case CharacterStyle.Meditate: return "◯ Meditate";
                case CharacterStyle.Random: return "? Random";
                default: return "♪ " + s;
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            var text = Icon(Style) + (PanicWhenHoleNear ? "  ⚡" : "");
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.4f, text, UnityEditor.EditorStyles.whiteMiniLabel);
        }
#endif
    }
}
