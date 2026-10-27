using System.IO;
using UnityEditor;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// One-shot trigger for automation: if Temp/kenney_build.txt or Temp/neon_build.txt exists when scripts reload,
    /// runs the matching "Build Level 1 With ... Models" once the editor is idle (not playing, not compiling) and deletes the file.
    /// </summary>
    [InitializeOnLoad]
    static class ModelSwapAutoRun
    {
        const string KenneyMarker = "Temp/kenney_build.txt";
        const string NeonMarker = "Temp/neon_build.txt";

        static ModelSwapAutoRun()
        {
            if (File.Exists(KenneyMarker) || File.Exists(NeonMarker)) EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tick;
            if (File.Exists(NeonMarker)) { File.Delete(NeonMarker); ModelSwap.BuildNeon(); }
            if (File.Exists(KenneyMarker)) { File.Delete(KenneyMarker); ModelSwap.BuildKenney(); }
        }
    }
}
