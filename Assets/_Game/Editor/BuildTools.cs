using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>One-click APK build. ponytail: no signing config, debug keystore only - add a release keystore when shipping to the Play Store.</summary>
    static class BuildTools
    {
        [MenuItem("Tools/Hole Game/Android/Use Stable Graphics")]
        public static void UseStableAndroidGraphics()
        {
            // Redmi crash log: SIGSEGV on UnityGfxDeviceW in Vulkan AcquireNextImage.
            // Use GLES3 on this Unity version rather than entering the faulty swapchain path.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            AssetDatabase.SaveAssets();
            Debug.Log("[Android Graphics] OpenGLES3 selected; Vulkan swapchain crash workaround enabled.");
        }

        [MenuItem("Tools/Hole Game/Build APK")]
        public static void BuildApk()
        {
            // This Unity install ships no Android SDK/Gradle. AndroidSdk next to the project is a
            // junction farm over 6000.3.10f1's SDK with cmdline-tools exposed as "latest" (Unity
            // only looks there) plus copied licenses.
            const string Other = @"C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Data\PlaybackEngines\AndroidPlayer";
            EditorPrefs.SetString("AndroidSdkRoot", @"C:\Users\LC PC\Desktop\Project\AndroidSdk");
            EditorPrefs.SetString("GradlePath", Other + @"\Tools\gradle");
            EditorPrefs.SetString("AndroidNdkRootR27C", Other + @"\NDK");   // r27c, what this Unity wants
            EditorPrefs.SetBool("SdkUseEmbedded", false);
            EditorPrefs.SetBool("GradleUseEmbedded", false);
            EditorPrefs.SetBool("NdkUseEmbedded", false);
            EditorPrefs.SetBool("JdkUseEmbedded", true);

            // Package id stays as set in Player Settings (com.RC85.Black.Hole.Eat.All).
            // Unity 6 Android is IL2CPP-only, so the NDK is required either way.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            UseStableAndroidGraphics();

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var outDir = Path.Combine(Directory.GetCurrentDirectory(), "Build");
            Directory.CreateDirectory(outDir);
            var outPath = Path.Combine(outDir, "HoleEater.apk");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });

            var s = report.summary;
            File.WriteAllText("Temp/dev_build.txt",
                $"result={s.result} size={s.totalSize / 1048576f:F1}MB time={s.totalTime.TotalSeconds:F0}s errors={s.totalErrors} out={outPath}");
            Debug.Log($"[Build] {s.result} -> {outPath} ({s.totalSize / 1048576f:F1} MB, {s.totalErrors} errors)");
        }
    }
}
