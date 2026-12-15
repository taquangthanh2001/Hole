using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>Read only. Temp/scale_models.txt (one model id per line): world scale of every instance's renderers
    /// in the 5 level scenes (open ones used as they are) -> Temp/scale_dump.txt.</summary>
    static class DevModelScaleDump
    {
        static readonly string[] Scenes = { "L_Map10_A", "L_Map2_A", "L_Map5_A", "L_Map8_A", "L_Map9_A" };

        [MenuItem("Tools/Hole Dev/Model Scale Dump")]
        static void Run()
        {
            var ids = File.ReadAllLines("Temp/scale_models.txt").Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
            var sb = new StringBuilder();
            foreach (var name in Scenes)
            {
                var path = $"Assets/_Game/Levels/Generated/{name}.unity";
                var scene = EditorSceneManager.GetSceneByPath(path);
                bool wasOpen = scene.isLoaded;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                foreach (var root in scene.GetRootGameObjects())
                foreach (var tag in root.GetComponentsInChildren<ItemLevelTag>(true))
                {
                    var t = tag.transform;
                    var id = System.Text.RegularExpressions.Regex.Replace(t.name, @" \(\d+\)$", "");
                    if (!ids.Contains(id)) continue;
                    var rs = t.GetComponentsInChildren<MeshRenderer>(true);
                    var r = rs.FirstOrDefault();
                    var b = rs.Length > 0 ? rs.Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; }) : new Bounds();
                    var lod = t.GetComponentInChildren<LODGroup>(true);
                    sb.AppendLine($"{name}\t{id}\tpos={t.position.x:F1},{t.position.z:F1}\troot={t.lossyScale:F2}\tmesh={(r ? r.transform.lossyScale.ToString("F2") : "-")}\tsize={b.size:F1}\trot={t.eulerAngles:F0}\trenderers={rs.Length}\tlod={(lod ? lod.lodCount : 0)}\t{(r ? string.Join(",", r.sharedMaterials.Select(m => m ? m.shader.name : "null")) : "")}");
                }
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
            File.WriteAllText("Temp/scale_dump.txt", sb.ToString());
        }
            [MenuItem("Tools/Hole Dev/Model LOD Triangles")]
        static void Tris()
        {
            var reg = UnityEditor.AssetDatabase.LoadAssetAtPath<ModelLods>("Assets/Resources/ModelLods.asset");
            var sb = new StringBuilder();
            foreach (var e in reg.Entries)
            {
                if (!e.Full) continue;
                sb.Append(e.Full.name).Append('	').Append(T(e.Full));
                foreach (var m in e.Lods) sb.Append('	').Append(m ? T(m) : -1);
                sb.AppendLine();
            }
            File.WriteAllText("Temp/lod_tris.txt", sb.ToString());
        }

        static int T(Mesh m) { int n = 0; for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s) / 3; return n; }
    }
}
