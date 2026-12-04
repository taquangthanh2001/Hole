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

        /// <summary>Temp/dev_shots.txt, one "mesh asset|material|yaw|out.png" a line: a picture of each mesh from the side
        /// (25 degrees down), to compare a model's LODs.</summary>
        [MenuItem("Tools/Hole Dev/Shot Meshes From File")]
        static void ShotMeshes()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var lg = new GameObject("l"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lg, scene);
                var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; lg.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
                var cg = new GameObject("c"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cg, scene);
                var cam = cg.AddComponent<Camera>();
                cam.scene = scene; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .8f, .85f);
                var rt = new RenderTexture(768, 768, 24); cam.targetTexture = rt;
                foreach (var line in File.ReadAllLines("Temp/dev_shots.txt").Where(x => x.Trim().Length > 0))
                {
                    var f = line.Split('|');
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(f[0]); var mat = AssetDatabase.LoadAssetAtPath<Material>(f[1]);
                    if (!mesh) { Debug.LogWarning("[Shot] no mesh " + f[0]); continue; }
                    var go = new GameObject("m", typeof(MeshFilter), typeof(MeshRenderer));
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                    go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                    go.transform.rotation = Quaternion.Euler(0f, float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture), 0f);
                    var b = go.GetComponent<MeshRenderer>().bounds;
                    cam.transform.rotation = Quaternion.Euler(25f, 0f, 0f);
                    cam.transform.position = b.center - cam.transform.forward * (b.extents.magnitude * 3f);
                    cam.orthographicSize = b.extents.magnitude * 1.05f;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(f[3], tex.EncodeToPNG());
                    Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
                    Debug.Log($"[Shot] {f[3]}: {mesh.name} {mesh.triangles.Length / 3} tris");
                }
                cam.targetTexture = null; Object.DestroyImmediate(rt);
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>Temp/dev_shot_prefabs.txt, one "asset path|yaw|out.png" a line (a prefab or a model file).</summary>
        [MenuItem("Tools/Hole Dev/Shot Prefabs From File")]
        static void ShotPrefabs()
        {
            foreach (var line in File.ReadAllLines("Temp/dev_shot_prefabs.txt").Where(x => x.Trim().Length > 0))
            {
                var f = line.Split('|');
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(f[0]);
                if (!go) { Debug.LogWarning("[Shot] none " + f[0]); continue; }
                ShotPrefab(go, float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), f[2]);
            }
            Debug.Log("[Shot] prefabs done");
        }

        /// <summary>A picture of a prefab, side on from yaw (degrees), 25 degrees down.</summary>
        internal static void ShotPrefab(GameObject prefab, float yaw, string path)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)Object.Instantiate(prefab); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var lg = new GameObject("l"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lg, scene);
                var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; lg.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
                var cg = new GameObject("c"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cg, scene);
                var cam = cg.AddComponent<Camera>();
                cam.scene = scene; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .8f, .85f);
                var rt = new RenderTexture(768, 768, 24); cam.targetTexture = rt;
                cam.transform.rotation = Quaternion.Euler(25f, 0f, 0f);
                cam.transform.position = b.center - cam.transform.forward * (b.extents.magnitude * 3f);
                cam.orthographicSize = b.extents.magnitude * 1.05f;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex); cam.targetTexture = null; Object.DestroyImmediate(rt);
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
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
