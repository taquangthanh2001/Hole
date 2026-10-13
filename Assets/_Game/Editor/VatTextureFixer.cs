using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Vertex-animation (VAT) position atlases store one vertex per pixel: they must be read exactly
    /// (no resize to power-of-two, no compression, no filtering), otherwise characters jitter or collapse.
    /// </summary>
    public class VatTextureFixer : AssetPostprocessor
    {
        static bool IsVat(string path) => path.Contains("VATAtlas") || path.Contains("_VAT");

        void OnPreprocessTexture()
        {
            if (!IsVat(assetPath)) return;
            Apply((TextureImporter)assetImporter);
        }

        static void Apply(TextureImporter ti)
        {
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.sRGBTexture = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 8192;
            ti.isReadable = false;
            foreach (var platform in new[] { "Android", "iPhone", "Standalone" })
            {
                var s = ti.GetPlatformTextureSettings(platform);
                s.overridden = true;
                s.maxTextureSize = 8192;
                s.format = TextureImporterFormat.RGBA32;
                s.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SetPlatformTextureSettings(s);
            }
        }

        [MenuItem("Tools/Hole Game/Fix VAT Textures")]
        public static void FixAll()
        {
            var paths = AssetDatabase.FindAssets("t:Texture2D").Select(AssetDatabase.GUIDToAssetPath).Where(IsVat).ToList();
            foreach (var p in paths)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (!ti) continue;
                Apply(ti);
                ti.SaveAndReimport();
            }
            Debug.Log($"[VatTextureFixer] reimported {paths.Count} VAT textures");
        }
    }
}
