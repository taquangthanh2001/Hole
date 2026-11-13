using UnityEditor;

namespace HoleGame.EditorTools
{
    /// <summary>Switches the model LODs on and off while playing, to compare looks and triangle counts.</summary>
    public static class DevLodToggle
    {
        [MenuItem("Tools/Hole Dev/LOD On")]
        static void On() => RenderCuller.LodEnabled = true;

        [MenuItem("Tools/Hole Dev/LOD Off")]
        static void Off() => RenderCuller.LodEnabled = false;
    }
}
