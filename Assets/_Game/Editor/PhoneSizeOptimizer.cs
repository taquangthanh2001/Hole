using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// 2026-12-16 (user: the build must look like the editor): no longer makes anything smaller. Every built model keeps
    /// its texture at the editor size in ASTC 5x5 quality 100 on Android (5.1 bits a pixel, at least as sharp as the editor's
    /// DXT1; 4x4 cost ~70 MB more, the user chose 5x5) and its meshes (LOD copies too) uncompressed.
    /// (Before: small items and walls went to 1024 ASTC 6x6 and meshes to Low compression, visibly worse on the phone.)
    /// The ground keeps its uncompressed texture. Only the lossless LZ4HC build compression is still set.
    /// </summary>
    public static class PhoneSizeOptimizer
    {
        [MenuItem("Tools/Hole Game/Models/Optimize Map Models For Phone")]
        public static void OptimizeAll()
        {
            var report = new StringBuilder();
            foreach (var dir in Directory.GetDirectories("Assets/Art", "map*").OrderBy(d => d))
                report.Append(Optimize(Path.GetFileName(dir)));
            AssetDatabase.SaveAssets();
            report.AppendLine(SetBuildCompression());
            File.WriteAllText("Temp/phone_optimize.txt", report.ToString());
            Debug.Log("[PhoneSizeOptimizer]\n" + report);
        }

        /// <summary>Editor-quality textures and meshes for one map's built models (e.g. map03_dao_nui_lua).</summary>
        public static string Optimize(string map)
        {
            var built = "Assets/Art/" + map + "/Built";
            var report = new StringBuilder();
            if (!Directory.Exists(built)) return report.ToString();
            int changes = 0;
            foreach (var dir in Directory.GetDirectories(built))
                if (!Path.GetFileName(dir).StartsWith("background")) changes += KeepSharp(dir);
            report.AppendLine($"{map}: {changes} textures/meshes set back to editor quality");
            return report.ToString();
        }

        /// <summary>Android texture at the editor size in ASTC 5x5 quality 100, meshes (LOD copies too) uncompressed.</summary>
        static int KeepSharp(string dir)
        {
            int n = 0;
            foreach (var png in Directory.GetFiles(dir, "*_albedo*.png"))
            {
                if (!(AssetImporter.GetAtPath(png.Replace('\\', '/')) is TextureImporter ti)) continue;
                var android = ti.GetPlatformTextureSettings("Android");
                if (ti.textureCompression == TextureImporterCompression.Uncompressed && !android.overridden) continue;
                if (android.overridden && android.maxTextureSize >= ti.maxTextureSize && (android.format == TextureImporterFormat.ASTC_5x5 || android.format == TextureImporterFormat.ASTC_4x4)) continue;
                android.overridden = true;
                android.maxTextureSize = ti.maxTextureSize;
                android.format = TextureImporterFormat.ASTC_5x5;
                android.compressionQuality = 100;
                ti.SetPlatformTextureSettings(android);
                ti.SaveAndReimport();
                n++;
            }
            foreach (var path in Directory.GetFiles(dir, "*_mesh*.asset"))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path.Replace('\\', '/'));
                if (!mesh || MeshUtility.GetMeshCompression(mesh) == ModelImporterMeshCompression.Off) continue;
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Off);
                EditorUtility.SetDirty(mesh);
                n++;
            }
            return n;
        }

        /// <summary>Test build of the scenes in Build Settings to Temp/size_test.apk (LZ4HC), sizes in Temp/size_test.txt.</summary>
        [MenuItem("Tools/Hole Game/Models/Build Size Test APK")]
        public static void BuildSizeTest()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Temp/size_test.apk",
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.CompressWithLz4HC,
            };
            var result = BuildPipeline.BuildPlayer(options);
            var s = result.summary;
            File.WriteAllText("Temp/size_test.txt", $"{s.result}: {(File.Exists("Temp/size_test.apk") ? new FileInfo("Temp/size_test.apk").Length / 1e6 : 0):F1} MB, {s.totalErrors} errors, {s.totalTime}");
        }

        /// <summary>LZ4HC for the player data: smaller than LZ4, loads as fast (only the build is slower).</summary>
        static string SetBuildCompression()
        {
            var set = typeof(EditorUserBuildSettings).GetMethod("SetCompressionType", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            var compression = typeof(EditorUserBuildSettings).Assembly.GetType("UnityEditor.Compression");
            if (set == null || compression == null) return "build compression: not found, set LZ4HC in Build Profiles by hand";
            set.Invoke(null, new[] { (object)BuildTargetGroup.Android, System.Enum.Parse(compression, "Lz4HC") });
            return "build compression: LZ4HC";
        }
    }
}
