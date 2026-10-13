using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Dev-only: keeps Play mode ticking while the Unity window is in the background
    /// (needed when the game is driven remotely, e.g. through MCP). Toggle via the menu.
    /// </summary>
    [InitializeOnLoad]
    static class DevBackgroundTicker
    {
        const string Key = "HoleGame.DevBackgroundTicker";
        const string MenuPath = "Tools/Hole Dev/Keep Ticking In Background";

        static DevBackgroundTicker()
        {
            EditorApplication.update += Tick;
        }

        static bool Enabled => EditorPrefs.GetBool(Key, true);

        [MenuItem(MenuPath)]
        static void Toggle() => EditorPrefs.SetBool(Key, !Enabled);

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        static void Tick()
        {
            if (Enabled && EditorApplication.isPlaying && !UnityEditorInternal.InternalEditorUtility.isApplicationActive)
                EditorApplication.QueuePlayerLoopUpdate();
        }
    }
}
