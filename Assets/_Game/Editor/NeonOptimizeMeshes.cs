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
    /// The pack ships 2-16k triangles per model; at this game's camera distance ~600-2000 look the same.
    /// </summary>
    public static class NeonOptimizeMeshes
    {
        const string OutDir = NeonImportSettings.Root + "/Optimized";

        /// <summary>Target triangles per model group (first folder under the pack root).</summary>
        static readonly Dictionary<string, int> Targets = new Dictionary<string, int>
        {
            { "Buildings", 2000 }, { "Vehicles", 1200 }, { "Props", 500 }, { "Nature", 600 }, { "Characters", 900 },
        };

        /// <summary>Per-model targets: floor modules are stacked up to 8 high and the sea wall repeats every 2 m of coast.</summary>
        static readonly Dictionary<string, int> ModelTargets = new Dictionary<string, int>
        {
            { "apartment_floor", 700 }, { "office_floor", 700 }, { "seawall", 160 },
        };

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
                var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToList();
                for (int i = 0; i < meshes.Count; i++)
                {
                    var src = meshes[i];
                    int tris = Triangles(src);
                    string name = Path.GetFileNameWithoutExtension(path) + (meshes.Count > 1 ? "_" + i : "");
                    string outPath = $"{OutDir}/{name}.asset";
                    if (onlyMissing && AssetDatabase.LoadAssetAtPath<Mesh>(outPath)) continue;
                    Mesh result;
                    if (tris <= target) result = Object.Instantiate(src);
                    else result = Simplify(src, tris, target);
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

        static Mesh Simplify(Mesh src, int tris, int target)
        {
            var simplifier = new MeshSimplifier
            {
                SimplificationOptions = new SimplificationOptions
                {
                    PreserveBorderEdges = false,
                    PreserveUVSeamEdges = false,  // AI-made UVs are cut into hundreds of islands: keeping every seam blocks most of the reduction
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
