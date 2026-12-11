using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    public static partial class RaccoonSwap
    {
        /// <summary>Per remade mesh: triangles whose winding disagrees with their vertex normals (seen from inside, so
        /// back-face culled = see-through) and triangles whose normals point down/away (drawn dark). Temp/raccoon_normals.txt.</summary>
        [MenuItem("Tools/Hole Dev/Raccoon/Check Normals")]
        static void CheckNormals()
        {
            var sb = new StringBuilder();
            foreach (var (fbx, id) in Models())
            {
                var old = OldPrefabPath(id);
                if (old == null) continue;
                foreach (var path in Directory.GetFiles(Path.GetDirectoryName(old), id + "*_mesh.asset"))
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path.Replace('\\', '/'));
                    if (!mesh) continue;
                    var v = mesh.vertices; var n = mesh.normals; var t = mesh.triangles;
                    int tris = t.Length / 3, flipped = 0, outward = 0, inward = 0;
                    var c = mesh.bounds.center;
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        var a = v[t[i]]; var b = v[t[i + 1]]; var d = v[t[i + 2]];
                        var face = Vector3.Cross(b - a, d - a);
                        if (face.sqrMagnitude < 1e-14f) continue;
                        var vn = n[t[i]] + n[t[i + 1]] + n[t[i + 2]];
                        if (Vector3.Dot(face, vn) < 0f) flipped++;
                        var mid = (a + b + d) / 3f - c;
                        mid.y = 0f;
                        var fh = face; fh.y = 0f;
                        if (mid.sqrMagnitude > 1e-6f && fh.sqrMagnitude > 1e-12f) { if (Vector3.Dot(fh, mid) > 0f) outward++; else inward++; }
                    }
                    sb.AppendLine($"{Path.GetFileNameWithoutExtension(path)}\ttris {tris}\twinding vs normal flipped {flipped} ({100f * flipped / tris:0.0}%)\tside faces out {outward} in {inward}");
                }
                // The FBX itself.
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                foreach (var r in src.GetComponentsInChildren<MeshFilter>(true))
                    sb.AppendLine($"   fbx part '{r.name}' scale {r.transform.lossyScale} det {r.transform.localToWorldMatrix.determinant:0.####}");
            }
            File.WriteAllText("Temp/raccoon_normals.txt", sb.ToString());
        }
    }
}
