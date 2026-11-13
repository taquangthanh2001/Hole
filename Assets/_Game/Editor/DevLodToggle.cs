using UnityEditor;

namespace HoleGame.EditorTools
{
    /// <summary>Switches the model LODs on and off while playing, to compare looks and triangle counts.</summary>
    public static class DevLodToggle
    {
        [MenuItem("Tools/Hole Dev/LOD On")]
        static void On() => RenderCuller.LodEnabled = true;

        /// <summary>Same as the NEXT LV test button in the game.</summary>
        [MenuItem("Tools/Hole Dev/Next Level")]
        static void Next() { if (GameManager.Instance) GameManager.Instance.DebugNextLevel(); }

        [MenuItem("Tools/Hole Dev/LOD Off")]
        static void Off() => RenderCuller.LodEnabled = false;
    }
}
