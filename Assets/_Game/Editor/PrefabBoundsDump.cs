using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>The box of every renderer of the prefabs listed (one path per line) in Temp/dev_prefabs.txt, at scale 1:
    /// size x (side), y (height), z (depth), to Temp/dev_prefabs_report.txt. For a layout's footprints.</summary>
    static class PrefabBoundsDump
    {
        [MenuItem("Tools/Hole Dev/Dump Prefab Bounds From File")]
        static void Dump()
        {
            var sb = new StringBuilder();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var path in File.ReadAllLines("Temp/dev_prefabs.txt").Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) { sb.AppendLine($"{path} missing"); continue; }
                var go = (GameObject)Object.Instantiate(prefab);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var rs = go.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) { sb.AppendLine($"{path} no renderer"); Object.DestroyImmediate(go); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                sb.AppendLine(string.Format(inv, "{0} size {1:F3} {2:F3} {3:F3} min {4:F3} {5:F3} {6:F3}", path, b.size.x, b.size.y, b.size.z, b.min.x, b.min.y, b.min.z));
                Object.DestroyImmediate(go);
            }
            File.WriteAllText("Temp/dev_prefabs_report.txt", sb.ToString());
            Debug.Log("[PrefabBounds] Temp/dev_prefabs_report.txt");
        }

        /// <summary>Mesh filters with no mesh in the open scene (the importer's MISSING MESH), with their path.</summary>
        [MenuItem("Tools/Hole Dev/Log Missing Meshes")]
        static void Missing()
        {
            foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (f.sharedMesh) continue;
                var path = f.name; for (var t = f.transform.parent; t; t = t.parent) path = t.name + "/" + path;
                Debug.Log("[MissingMesh] " + path);
            }
        }
    }
}
