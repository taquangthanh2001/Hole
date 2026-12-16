using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Builds the lighter copies of every map model (Assets/Art/*/Built/**/*_mesh.asset) next to it, as
    /// <name>_lod1.asset / <name>_lod2.asset, and lists them in Assets/Resources/ModelLods.asset. The full models stay
    /// untouched and are still drawn whenever they are big on screen.
    /// Only models used by the scenes in Build Settings are listed: the list sits in Resources, so everything it names
    /// goes into the APK (listing every map put the five unused maps' models in it, ~42 MB). Run it again after
    /// changing which maps the levels use.
    /// </summary>
    public static class ModelLodBuilder
    {
        /// <summary>Triangle targets of the copies (a model with fewer triangles than a target gets no copy there).</summary>
        public static int Lod1Tris = 6000, Lod2Tris = 1200;
        const string RegistryPath = "Assets/Resources/ModelLods.asset";

        /// <summary>Models always drawn whole, with no lighter copy: their copies looked like another model (2026-12-07:
        /// the food cart showed "sometimes the old picture, sometimes the new one" as the camera moved).
        /// 2026-12-11: the remade hotel and safari centre came apart in their copies (a spike out of the hotel, safari walls
        /// gone); they are light already (~9k triangles).
        /// 2026-12-15 (user: castle "nhìn xuyên thấu", town hall and fountain "bị mỏng"): their copies lost walls too; ~9-13k triangles.</summary>
        static readonly HashSet<string> KeepFull = new HashSet<string> { "food_cart_10_mesh", "resort_hotel_02_mesh", "zoo_safari_center_05_mesh",
            "fairytale_castle_09_mesh", "winter_town_hall_08_mesh", "stone_fountain_09_mesh",
        // 2026-12-16 (user, phone: fences "mỏng nhìn xuyên thấu", ferris wheels "hơi lỗi"): their thin bars tore in the copies.
        "wall_straight_02_mesh", "wall_straight_05_mesh", "wall_straight_08_mesh", "wall_straight_09_mesh", "wall_straight_10_mesh",
        "ferris_wheel_ring_mesh", "ferris_cabin0_mesh",
        // 2026-12-16 (user: watchtower "bị mỏng"): its copies tore the walls; ~9k triangles.
        "castle_watchtower_09_mesh" };

        /// <summary>Heavier first copy for remade characters whose 6000-triangle copy looked lumpy (2026-12-15, user: santa
        /// and tortoise "xấu"; ~36k triangles full).</summary>
        static readonly Dictionary<string, int> Lod1Of = new Dictionary<string, int> { { "santa_claus_08_mesh", 14000 }, { "tortoise_05_mesh", 14000 } };

        /// <summary>Far copy budget per model. 2026-12-16 (user, phone: tortoise far away "vẫn bị", fine up close): its far copy
        /// was all sharp facets, still so at 5000 triangles (santa too), so these two have none: far away they keep the first
        /// copy (a budget at the first copy's size makes no far copy).</summary>
        static readonly Dictionary<string, int> Lod2Of = new Dictionary<string, int> { { "santa_claus_08_mesh", 14000 }, { "tortoise_05_mesh", 14000 } };

        [MenuItem("Tools/Hole Game/Levels/Build Model LODs")]
        public static void Build()
        {
            var meshPaths = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Art" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.Contains("/Built/") && p.EndsWith("_mesh.asset"))
                .Distinct().OrderBy(p => p).ToList();
            var registry = AssetDatabase.LoadAssetAtPath<ModelLods>(RegistryPath);
            if (!registry)
            {
                registry = ScriptableObject.CreateInstance<ModelLods>();
                AssetDatabase.CreateAsset(registry, RegistryPath);
            }
            registry.Entries.Clear();
            var used = new HashSet<string>(AssetDatabase.GetDependencies(
                EditorBuildSettings.scenes.Where(sc => sc.enabled).Select(sc => sc.path).ToArray(), true));
            // Copies of models no level uses any more, or kept whole: removed (built again if a level uses them later).
            foreach (var unused in meshPaths.Where(p => !used.Contains(p) || KeepFull.Contains(Path.GetFileNameWithoutExtension(p))))
                foreach (var suffix in new[] { "_lod1", "_lod2" })
                {
                    var lodPath = unused.Replace("_mesh.asset", "_mesh" + suffix + ".asset");
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(lodPath)) AssetDatabase.DeleteAsset(lodPath);
                }
            meshPaths = meshPaths.Where(p => used.Contains(p) && !KeepFull.Contains(Path.GetFileNameWithoutExtension(p))).ToList();
            var log = new StringBuilder();
            long before = 0, after1 = 0, after2 = 0;
            try
            {
                for (int i = 0; i < meshPaths.Count; i++)
                {
                    var path = meshPaths[i];
                    var full = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!full) continue;
                    EditorUtility.DisplayProgressBar("Model LODs", path, i / (float)meshPaths.Count);
                    int tris = Tris(full);
                    var lods = new List<Mesh>();
                    var src = full;
                    int srcTris = tris;
                    int lod1 = Lod1Of.TryGetValue(Path.GetFileNameWithoutExtension(path), out var o) ? o : Lod1Tris;
                    int lod2 = Lod2Of.TryGetValue(Path.GetFileNameWithoutExtension(path), out var o2) ? o2 : Lod2Tris;
                    foreach (var (target, suffix) in new[] { (lod1, "_lod1"), (lod2, "_lod2") })
                    {
                        if (srcTris <= target * 1.3f)
                        {
                            // Map 10's hand-made models are light already: no first copy, but a lightest one far away.
                            if (suffix == "_lod2" || !path.Contains("map10_cong_vien_giai_tri") || srcTris <= Lod2Tris * 1.3f) break;
                            lods.Add(full);
                            continue;
                        }
                        var lodPath = path.Replace("_mesh.asset", "_mesh" + suffix + ".asset");
                        var mesh = Simplify(src, srcTris, target);
                        mesh.name = Path.GetFileNameWithoutExtension(lodPath);
                        mesh.RecalculateBounds();
                        mesh.bounds = full.bounds; // same culling and screen size as the full model
                        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(lodPath);
                        if (existing)
                        {
                            EditorUtility.CopySerialized(mesh, existing);
                            Object.DestroyImmediate(mesh);
                            mesh = existing;
                        }
                        else AssetDatabase.CreateAsset(mesh, lodPath);
                        lods.Add(mesh);
                        src = mesh;
                        srcTris = Tris(mesh);
                    }
                    // Packed like the full model (vertex compression) and not kept readable in memory: the game only draws them.
                    var compression = MeshUtility.GetMeshCompression(full);
                    foreach (var lod in lods.Where(m => m != full))
                    {
                        MeshUtility.SetMeshCompression(lod, compression);
                        var so = new SerializedObject(lod);
                        so.FindProperty("m_IsReadable").boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(lod);
                    }
                    before += tris;
                    after1 += lods.Count > 0 ? Tris(lods[0]) : tris;
                    after2 += lods.Count > 0 ? Tris(lods[lods.Count - 1]) : tris;
                    log.AppendLine($"{Path.GetFileNameWithoutExtension(path)}\t{tris}\t{string.Join("\t", lods.Select(Tris))}");
                    if (lods.Count > 0) registry.Entries.Add(new ModelLods.Entry { Full = full, Lods = lods.ToArray() });
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            ModelLods.Reload();
            File.WriteAllText("Temp/model_lods.txt", $"meshes {meshPaths.Count}, with LODs {registry.Entries.Count}; triangles of one each: full {before}, lod1 {after1}, lod2 {after2}\n" + log);
            Debug.Log($"[ModelLods] {registry.Entries.Count} of {meshPaths.Count} meshes got LODs (Temp/model_lods.txt)");
        }

        static int Tris(Mesh m)
        {
            int n = 0;
            for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s) / 3;
            return n;
        }

        // Same two-pass simplification as GlbModelBuilder: keep the UV seams if it still reaches the target, so the
        // texture does not tear along them.
        static Mesh Simplify(Mesh src, int tris, int target)
        {
            var kept = Simplify(src, tris, target, true);
            int left = Tris(kept);
            if (left <= target * 1.1f) return kept;
            var result = Simplify(kept, left, target, false);
            Object.DestroyImmediate(kept);
            return result;
        }

        static Mesh Simplify(Mesh src, int tris, int target, bool keepSeams)
        {
            var simplifier = new MeshSimplifier
            {
                SimplificationOptions = new SimplificationOptions
                {
                    PreserveBorderEdges = false, PreserveUVSeamEdges = keepSeams, PreserveUVFoldoverEdges = false, PreserveSurfaceCurvature = false,
                    EnableSmartLink = true, VertexLinkDistance = double.Epsilon, MaxIterationCount = 100, Agressiveness = 7.0, UVComponentCount = 2,
                },
            };
            simplifier.Initialize(src);
            simplifier.SimplifyMesh(Mathf.Clamp01(target / (float)tris));
            return simplifier.ToMesh();
        }
    }
}
