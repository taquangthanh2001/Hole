using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Mobile import settings for a model pack folder (used for Assets/Art/NeonToytown): no imported materials,
    /// animations, cameras or lights; compressed meshes; albedo capped at 512 px with ASTC on Android.
    /// Objects in this game cover a few hundred pixels at most, so 1024 px albedo would only cost memory.
    /// Applied per file (not as an AssetPostprocessor, which would reimport every model in the project).
    /// </summary>
    public static class NeonImportSettings
    {
        public const string Root = "Assets/Art/NeonToytown";

        [MenuItem("Tools/Hole Game/Model Test/Optimize Neon Imports")]
        public static void Apply()
        {
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in AssetDatabase.FindAssets("", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
                {
                    if (AssetImporter.GetAtPath(path) is ModelImporter model && Model(model)) { model.SaveAndReimport(); changed++; }
                    else if (AssetImporter.GetAtPath(path) is TextureImporter tex && !path.EndsWith("preview_sheet.png") && Texture(tex)) { tex.SaveAndReimport(); changed++; }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[Neon] import settings updated on {changed} files under {Root}");
        }

        static bool Model(ModelImporter m)
        {
            if (m.materialImportMode == ModelImporterMaterialImportMode.None && !m.importAnimation && m.meshCompression == ModelImporterMeshCompression.Medium) return false;
            m.globalScale = 1f;
            m.useFileUnits = true;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            m.importCameras = false;
            m.importLights = false;
            m.importBlendShapes = false;
            m.isReadable = false;
            m.meshCompression = ModelImporterMeshCompression.Medium;
            m.generateSecondaryUV = false;
            m.importTangents = ModelImporterTangents.None;
            return true;
        }

        static bool Texture(TextureImporter t)
        {
            var android = t.GetPlatformTextureSettings("Android");
            if (t.maxTextureSize == 512 && android.overridden && android.format == TextureImporterFormat.ASTC_6x6) return false;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.mipmapEnabled = true;
            t.maxTextureSize = 512;
            t.textureCompression = TextureImporterCompression.Compressed;
            android.overridden = true;
            android.maxTextureSize = 512;
            android.format = TextureImporterFormat.ASTC_6x6;
            t.SetPlatformTextureSettings(android);
            return true;
        }
    }
}
