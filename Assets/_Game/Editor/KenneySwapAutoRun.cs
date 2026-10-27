using System.IO;
using UnityEditor;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// One-shot trigger for automation: if Temp/kenney_build.txt exists when scripts reload, runs
    /// "Build Level 1 With Kenney Models" once the editor is idle (not playing, not compiling) and deletes the file.
    /// </summary>
    [InitializeOnLoad]
    static class KenneySwapAutoRun
    {
        const string Marker = "Temp/kenney_build.txt";

        static KenneySwapAutoRun()
        {
            if (File.Exists(Marker)) EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tick;
            if (!File.Exists(Marker)) return;
            File.Delete(Marker);
            KenneySwap.Build();
        }
    }
}
