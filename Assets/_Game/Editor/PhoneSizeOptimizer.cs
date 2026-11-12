using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Makes the APK smaller without a visible change. Small items (level 1-5) and wall pieces are a few dozen pixels
    /// on a phone: their textures go to 1024 on Android (2048 stays everywhere else and for the big models). Meshes are
    /// stored with Low compression (16-bit positions and UVs: no visible shift, the triangles stay all there).
    /// The ground keeps its uncompressed texture.
    /// </summary>
    public static class PhoneSizeOptimizer
    {
        const int SmallLevelMax = 5;
        const int SmallTexture = 1024;
        const int BigTexture = 2048;
        const ModelImporterMeshCompression MeshCompression = ModelImporterMeshCompression.Low;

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

        /// <summary>Texture sizes and mesh compression for one map's built models (e.g. map03_dao_nui_lua).</summary>
        public static string Optimize(string map)
        {
            var art = "Assets/Art/" + map;
            var built = art + "/Built";
            var report = new StringBuilder();
            if (!Directory.Exists(built)) return report.ToString();
            var levels = new Dictionary<string, int>();
            if (Directory.Exists(art + "/items"))
                foreach (var glb in Directory.GetFiles(art + "/items", "*.glb", SearchOption.AllDirectories))
                {
                    var m = Regex.Match(Path.GetFileNameWithoutExtension(glb), "^L(\\d+)_(.+)$");
                    if (m.Success) levels[m.Groups[2].Value] = int.Parse(m.Groups[1].Value);
                }
            int small = 0, big = 0, meshes = 0;
            foreach (var dir in Directory.GetDirectories(built))
            {
                var name = Path.GetFileName(dir);
                if (!name.StartsWith("background"))
                {
                    int size = IsSmall(name, levels) ? SmallTexture : BigTexture;
                    foreach (var png in Directory.GetFiles(dir, "*_albedo*.png"))
                        if (SetAndroidSize(png.Replace('\\', '/'), size)) { if (size == SmallTexture) small++; else big++; }
                }
                foreach (var path in Directory.GetFiles(dir, "*_mesh.asset"))
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path.Replace('\\', '/'));
                    if (!mesh || MeshUtility.GetMeshCompression(mesh) == MeshCompression) continue;
                    MeshUtility.SetMeshCompression(mesh, MeshCompression);
                    EditorUtility.SetDirty(mesh);
                    meshes++;
                }
            }
            report.AppendLine($"{map}: {small} textures to {SmallTexture}, {big} kept {BigTexture}, {meshes} meshes compressed");
            return report.ToString();
        }

        static bool IsSmall(string name, Dictionary<string, int> levels)
        {
            if (name.StartsWith("wall_")) return true;
            // Colour variants (<name>_v1) and the like take their model's level.
            var key = levels.Keys.Where(k => name == k || name.StartsWith(k + "_")).OrderByDescending(k => k.Length).FirstOrDefault();
            return key != null && levels[key] <= SmallLevelMax;
        }

        /// <summary>Android override: ASTC 6x6 at the given size. False when it was already so.</summary>
        static bool SetAndroidSize(string path, int size)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return false;
            var android = ti.GetPlatformTextureSettings("Android");
            if (android.overridden && android.maxTextureSize == size && android.format == TextureImporterFormat.ASTC_6x6) return false;
            android.overridden = true;
            android.maxTextureSize = size;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 100;
            ti.SetPlatformTextureSettings(android);
            ti.SaveAndReimport();
            return true;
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
