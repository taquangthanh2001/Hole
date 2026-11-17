using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Development APK with the project's own Player Settings (package id, keystore) left untouched,
    /// for reading device logs (adb logcat -s Unity). Result line goes to Temp/dev_build.txt.
    /// </summary>
    static class DevBuildTools
    {
        [MenuItem("Tools/Hole Dev/Build Development APK")]
        static void BuildDevApk()
        {
            bool aab = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = false;
            try
            {
                var outDir = Path.Combine(Directory.GetCurrentDirectory(), "Build");
                Directory.CreateDirectory(outDir);
                var outPath = Path.Combine(outDir, "HoleDev.apk");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = outPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development,
                });
                var s = report.summary;
                File.WriteAllText("Temp/dev_build.txt",
                    $"result={s.result} size={s.totalSize / 1048576f:F1}MB time={s.totalTime.TotalSeconds:F0}s errors={s.totalErrors} out={outPath}");
                Debug.Log($"[Build] {s.result} -> {outPath} ({s.totalSize / 1048576f:F1} MB, {s.totalErrors} errors)");
            }
            finally { EditorUserBuildSettings.buildAppBundle = aab; }
        }
    }
}
