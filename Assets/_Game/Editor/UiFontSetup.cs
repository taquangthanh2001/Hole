using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// UI typography from Docs/ArtStyle.md: Lilita One, white face with a dark navy outline and a deep shadow
    /// underneath (UiFontSetup.Outlined), plain face for brown text on cream. Creates the TMP font asset and its
    /// outlined material, then puts them on every text of the Loading and Game scenes. Safe to re-run.
    /// </summary>
    public static class UiFontSetup
    {
        const string FontFile = "Assets/Art/Fonts/LilitaOne-Regular.ttf";
        public const string FontAssetPath = "Assets/Art/Fonts/LilitaOne SDF.asset";
        const string OutlinedPath = "Assets/Art/Fonts/LilitaOne SDF Outlined.mat";
        static readonly string[] Scenes = { "Assets/_Game/Scenes/Loading.unity", "Assets/_Game/Scenes/Game.unity" };

        public static readonly Color32 OutlineNavy = new Color32(0x20, 0x24, 0x5C, 255);
        public static readonly Color32 ShadowNavy = new Color32(0x11, 0x19, 0x4D, 255);

        /// <summary>The UI font asset, or null before Setup UI Font ran.</summary>
        public static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        [MenuItem("Tools/Hole Game/Setup UI Font")]
        public static void Setup()
        {
            var font = CreateFontAsset();
            if (!font) return;
            var outlined = CreateOutlined(font);
            GameSetup.SetupGameArt();

            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                ApplyTo(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        /// <summary>Every text of the scene on the UI font: outlined texts on the shared navy outline + shadow material.</summary>
        public static void ApplyTo(UnityEngine.SceneManagement.Scene scene)
        {
            var font = Font;
            var outlined = AssetDatabase.LoadAssetAtPath<Material>(OutlinedPath);
            if (!font || !outlined) { Debug.LogWarning("[UiFont] run Tools/Hole Game/Setup UI Font first"); return; }
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    // Texts that had an outline keep one (in the navy + shadow look), the others stay plain.
                    var old = t.fontSharedMaterial;
                    bool hadOutline = old && old.HasProperty(ShaderUtilities.ID_OutlineWidth) && old.GetFloat(ShaderUtilities.ID_OutlineWidth) > 0.01f;
                    t.font = font;
                    t.fontSharedMaterial = hadOutline ? outlined : font.material;
                    EditorUtility.SetDirty(t);
                    n++;
                }
            Debug.Log($"[UiFont] {scene.path}: {n} texts on {font.name}");
        }

        static TMP_FontAsset CreateFontAsset()
        {
            var existing = Font;
            if (existing) return existing;
            var source = AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(FontFile);
            if (!source) { Debug.LogError("[UiFont] missing " + FontFile); return null; }
            var font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            font.name = Path.GetFileNameWithoutExtension(FontAssetPath);
            AssetDatabase.CreateAsset(font, FontAssetPath);
            font.atlasTexture.name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            // Everything the game writes, ready in the atlas (other characters still get added on demand).
            var ascii = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) ascii.Append(c);
            font.TryAddCharacters(ascii.ToString() + "•×—–’“”…%");
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        static Material CreateOutlined(TMP_FontAsset font)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(OutlinedPath);
            bool created = !m;
            if (created) m = new Material(font.material);
            m.shader = font.material.shader;
            m.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
            Apply(m, 0.25f);
            if (created) AssetDatabase.CreateAsset(m, OutlinedPath);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return m;
        }

        /// <summary>Navy outline of the given width and a shadow offset downward under it (style guide section 5).</summary>
        public static void Apply(Material m, float width)
        {
            m.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            m.SetColor(ShaderUtilities.ID_OutlineColor, OutlineNavy);
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, ShadowNavy);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.7f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, width * 2f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        }
    }
}
