using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Remade models from the modeller (Assets/ThemeFix/Raccoon/NN_&lt;prefabId&gt;.fbx + NN_&lt;prefabId&gt;_Tex.png/jpg).
    /// Dump: what each FBX holds (parts, triangles, size, materials) -> Temp/raccoon_dump.txt.
    /// </summary>
    public static partial class RaccoonSwap
    {
        public const string Source = "Assets/ThemeFix/Raccoon";
        /// <summary>Every folder the remade models come in (one per delivery).</summary>
        public static readonly string[] Sources =
        {
            Source, "Assets/ThemeFix/Map 5",
            // 2026-12-11 delivery (its Map 5 subfolder is the same files as ThemeFix/Map 5, so it is not listed).
            "Assets/ThemeFix/anh Thanh/anh Thanh/Map 8", "Assets/ThemeFix/anh Thanh/anh Thanh/Map 9",
            "Assets/ThemeFix/anh Thanh/anh Thanh/Wall_straight",
        };

        public static IEnumerable<(string fbx, string id)> Models()
        {
            foreach (var path in Sources.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.fbx")).Select(p => p.Replace('\\', '/')).OrderBy(p => Path.GetFileName(p)))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var m = System.Text.RegularExpressions.Regex.Match(name, "^\\d+_(.+)$");
                yield return (path, m.Success ? m.Groups[1].Value : name);
            }
        }

        public static string OldPrefabPath(string id) =>
            Directory.GetFiles("Assets/Art", id + ".prefab", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/'))
                .FirstOrDefault(p => p.Contains("/Built/" + id + "/"));

        [MenuItem("Tools/Hole Dev/Raccoon/Dump")]
        static void Dump()
        {
            var sb = new StringBuilder();
            foreach (var (fbx, id) in Models())
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                sb.AppendLine($"== {id}  ({fbx})  old: {OldPrefabPath(id) ?? "NONE"}");
                if (!go) { sb.AppendLine("  cannot load"); continue; }
                var rs = go.GetComponentsInChildren<Renderer>(true);
                int tris = 0;
                Bounds b = default; bool any = false;
                foreach (var r in rs)
                {
                    Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    int t = mesh ? Enumerable.Range(0, mesh.subMeshCount).Sum(s => (int)mesh.GetIndexCount(s)) / 3 : 0;
                    tris += t;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    var mats = string.Join(", ", r.sharedMaterials.Select(m => m ? $"{m.name}[{m.shader.name}] tex={(m.mainTexture ? m.mainTexture.name : "-")} col={(m.HasProperty("_Color") ? ColorUtility.ToHtmlStringRGB(m.color) : "-")}" : "null"));
                    sb.AppendLine($"  {r.GetType().Name} '{AnimationPath(go.transform, r.transform)}' tris {t} verts {(mesh ? mesh.vertexCount : 0)} uv {(mesh && mesh.uv.Length > 0)} col {(mesh && mesh.colors.Length > 0)} bounds {r.bounds.size:F3} | {mats}");
                }
                sb.AppendLine($"  TOTAL tris {tris}, size {b.size:F3}, centre {b.center:F3}, min {b.min:F3}");
                var anim = go.GetComponentsInChildren<Animator>(true).Length;
                if (anim > 0) sb.AppendLine($"  animators {anim}");
                var old = OldPrefabPath(id);
                if (old != null)
                {
                    var op = AssetDatabase.LoadAssetAtPath<GameObject>(old);
                    var ors = op.GetComponentsInChildren<MeshFilter>(true);
                    var ob = new Bounds(); bool oa = false; int ot = 0;
                    foreach (var f in ors)
                    {
                        if (!f.sharedMesh) continue;
                        ot += f.sharedMesh.triangles.Length / 3;
                        var wb = TransformBounds(f.transform, f.sharedMesh.bounds, op.transform);
                        if (!oa) { ob = wb; oa = true; } else ob.Encapsulate(wb);
                    }
                    sb.AppendLine($"  OLD tris {ot}, size {ob.size:F3}, min {ob.min:F3}, parts {ors.Length}");
                }
            }
            File.WriteAllText("Temp/raccoon_dump.txt", sb.ToString());
        }

        static string AnimationPath(Transform root, Transform t) => t == root ? t.name : AnimationUtility.CalculateTransformPath(t, root);

        static Bounds TransformBounds(Transform t, Bounds local, Transform root)
        {
            var m = root.worldToLocalMatrix * t.localToWorldMatrix;
            var b = new Bounds(m.MultiplyPoint3x4(local.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var c = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                b.Encapsulate(m.MultiplyPoint3x4(c));
            }
            return b;
        }
    }
}
