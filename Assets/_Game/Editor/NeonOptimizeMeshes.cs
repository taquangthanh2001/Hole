using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Low-poly copies of the Neon Toytown meshes (UnityMeshSimplifier, quadric edge collapse), saved as
    /// Assets/Art/NeonToytown/Optimized/&lt;model&gt;.asset. ModelSwap uses them instead of the FBX meshes.
    /// The pack ships 2-16k triangles per model. Budget from a Redmi Note 12 (Adreno 610): 60 fps holds up to about
    /// 750k triangles on screen, full detail reached 1.3M at 33 fps and lower. Models the player looks at keep about half
    /// of their triangles and their UV seams (cutting seams is what made them look jagged); what repeats a lot stays low.
    /// </summary>
    public static class NeonOptimizeMeshes
    {
        const string OutDir = NeonImportSettings.Root + "/Optimized";

        /// <summary>Target triangles per model group (first folder under the pack root).</summary>
        static readonly Dictionary<string, int> Targets = new Dictionary<string, int>
        {
            { "Buildings", 3500 }, { "Vehicles", 2500 }, { "Props", 1000 }, { "Nature", 1500 }, { "Characters", 900 },
        };

        /// <summary>Per-model targets.</summary>
        static readonly Dictionary<string, int> ModelTargets = new Dictionary<string, int>
        {
            { "bush", 800 },
        };

        /// <summary>
        /// Floor modules are stacked up to 8 high and the sea wall repeats every 2 m of coast: together 60-80% of a map's
        /// triangles. These get a new shape and texture (NeonBakeMeshes): target triangles, texture size.
        /// </summary>
        static readonly Dictionary<string, (int target, int texture)> Baked = new Dictionary<string, (int, int)>
        {
            { "apartment_floor", (900, 1024) }, { "office_floor", (900, 1024) }, { "seawall", (600, 512) },
        };

        /// <summary>The texture made for a baked model, or null when the model uses the pack's own.</summary>
        public static string BakedTexturePath(string modelName)
        {
            string path = $"{OutDir}/{modelName}_baked.png";
            return Baked.ContainsKey(modelName) && File.Exists(path) ? path : null;
        }

        [MenuItem("Tools/Hole Game/Model Test/Optimize Neon Meshes")]
        public static void Build() => Build(false);

        /// <summary>Only the models that have no low-poly copy yet (new models added to the pack).</summary>
        [MenuItem("Tools/Hole Game/Model Test/Optimize New Neon Meshes")]
        public static void BuildMissing() => Build(true);

        /// <summary>
        /// Same copies but with every triangle of the pack (no simplification), to judge the full-detail look in the
        /// game; Optimize Neon Meshes puts the low-poly copies back.
        /// </summary>
        [MenuItem("Tools/Hole Game/Model Test/Full Detail Neon Meshes")]
        public static void BuildFull()
        {
            s_fullDetail = true;
            try { Build(false); }
            finally { s_fullDetail = false; }
        }

        static bool s_fullDetail;

        static void Build(bool onlyMissing)
        {
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder(NeonImportSettings.Root, "Optimized");
            var report = new List<string>();
            foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { NeonImportSettings.Root }).Select(AssetDatabase.GUIDToAssetPath))
            {
                string group = path.Substring(NeonImportSettings.Root.Length + 1).Split('/')[0];
                if (!Targets.TryGetValue(group, out int target)) continue;
                if (ModelTargets.TryGetValue(Path.GetFileNameWithoutExtension(path), out int own)) target = own;
                if (s_fullDetail) target = int.MaxValue;
                string modelName = Path.GetFileNameWithoutExtension(path);
                bool bake = !s_fullDetail && Baked.ContainsKey(modelName);
                var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToList();
                for (int i = 0; i < meshes.Count; i++)
                {
                    var src = meshes[i];
                    int tris = Triangles(src);
                    string name = Path.GetFileNameWithoutExtension(path) + (meshes.Count > 1 ? "_" + i : "");
                    string outPath = $"{OutDir}/{name}.asset";
                    if (onlyMissing && AssetDatabase.LoadAssetAtPath<Mesh>(outPath)) continue;
                    Mesh result;
                    if (bake)
                    {
                        string texPath = $"{OutDir}/{modelName}_baked.png";
                        result = NeonBakeMeshes.Bake(src, Path.ChangeExtension(path, null) + "_albedo.png", Baked[modelName].target, Baked[modelName].texture, texPath, report);
                        UseTexture(modelName, texPath, Baked[modelName].texture);
                    }
                    else if (tris <= target) result = Object.Instantiate(src);
                    else result = Simplify(src, tris, target);
                    if (s_fullDetail && Baked.ContainsKey(modelName)) UseTexture(modelName, Path.ChangeExtension(path, null) + "_albedo.png", 0);
                    result.name = name;
                    result.RecalculateBounds();
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
                    if (existing) { EditorUtility.CopySerialized(result, existing); Object.DestroyImmediate(result); result = existing; }
                    else AssetDatabase.CreateAsset(result, outPath);
                    MeshUtility.Optimize(result);
                    report.Add($"{name}: {tris} -> {Triangles(result)}");
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Neon] optimized meshes\n" + string.Join("\n", report));
            File.WriteAllText("Temp/neon_optimize.txt", string.Join("\n", report));
        }

        /// <summary>Points the model's material at this texture; size above 0 imports a new texture at that size.</summary>
        static void UseTexture(string modelName, string texPath, int size)
        {
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
            if (size > 0 && AssetImporter.GetAtPath(texPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.alphaIsTransparency = false;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = size;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{NeonImportSettings.Root}/Materials/{modelName}.mat");
            if (!mat) { Debug.LogError($"[Neon] no material for {modelName}"); return; }
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            EditorUtility.SetDirty(mat);
        }

        /// <summary>
        /// Two passes: as far as it goes with the UV seams kept, then seams may go too for what is left. The AI-made UVs
        /// are cut into hundreds of islands, so keeping every seam alone stops well above the target on most models.
        /// </summary>
        static Mesh Simplify(Mesh src, int tris, int target)
        {
            var kept = Simplify(src, tris, target, true);
            int left = Triangles(kept);
            if (left <= target * 1.05f) return kept;
            var result = Simplify(kept, left, target, false);
            Object.DestroyImmediate(kept);
            if (Triangles(result) <= target * 1.05f) return result;
            // Very low targets (floor modules, sea wall) stall after the first pass: straight from the source reaches them.
            Object.DestroyImmediate(result);
            return Simplify(src, tris, target, false);
        }

        static Mesh Simplify(Mesh src, int tris, int target, bool keepSeams)
        {
            var simplifier = new MeshSimplifier
            {
                SimplificationOptions = new SimplificationOptions
                {
                    PreserveBorderEdges = false,
                    PreserveUVSeamEdges = keepSeams,
                    PreserveUVFoldoverEdges = false,
                    PreserveSurfaceCurvature = false,
                    EnableSmartLink = true,
                    VertexLinkDistance = double.Epsilon,
                    MaxIterationCount = 100,
                    Agressiveness = 7.0,
                    UVComponentCount = 2,
                },
            };
            simplifier.Initialize(src);
            simplifier.SimplifyMesh(Mathf.Clamp01(target / (float)tris));
            return simplifier.ToMesh();
        }

        /// <summary>The low-poly copy of a pack mesh, if one was built.</summary>
        public static Mesh For(string modelName, int index, int count)
        {
            string name = modelName + (count > 1 ? "_" + index : "");
            return AssetDatabase.LoadAssetAtPath<Mesh>($"{OutDir}/{name}.asset");
        }

        static int Triangles(Mesh m)
        {
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3;
            return (int)n;
        }
    }
}
