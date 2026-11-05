using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Compare Neon Mesh Quality: renders every Neon Toytown model from the game's camera angle, the pack's FBX mesh,
    /// the copy the maps use (Assets/Art/NeonToytown/Optimized) and, when present, another set of copies in
    /// Assets/_MeshCompareOld, to Temp/meshcmp/&lt;model&gt;_{fbx,opt,old}.png. Triangle counts go to Temp/meshcmp/tris.txt.
    /// Dump Level Mesh Budget: what the open level's map is made of, appended to Temp/mesh_budget.txt.
    /// </summary>
    public static class DevMeshQuality
    {
        const string OldDir = "Assets/_MeshCompareOld";

        [MenuItem("Tools/Hole Dev/Compare Neon Mesh Quality")]
        static void Run()
        {
            Directory.CreateDirectory("Temp/meshcmp");
            var root = new GameObject("MeshCompare") { hideFlags = HideFlags.DontSave };
            root.transform.position = new Vector3(0, -800, 0);
            var lightGo = new GameObject("Light", typeof(Light)) { hideFlags = HideFlags.DontSave };
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            var camGo = new GameObject("Cam", typeof(Camera)) { hideFlags = HideFlags.DontSave };
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.86f, 0.86f, 0.9f);
            cam.fieldOfView = 30f;
            var rt = new RenderTexture(512, 512, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var report = new System.Text.StringBuilder();

            var models = Directory.GetFiles("Assets/Art/NeonToytown/Optimized", "*.asset").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n);
            foreach (var model in models)
            {
                var fbxPath = AssetDatabase.FindAssets(model + " t:Model", new[] { "Assets/Art/NeonToytown" })
                    .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == model);
                var fbxMesh = fbxPath != null ? AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Mesh>().FirstOrDefault() : null;
                var optMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Art/NeonToytown/Optimized/{model}.asset");
                var oldMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{OldDir}/{model}.asset");
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/NeonToytown/Materials/{model}.mat");
                if (!fbxMesh || !optMesh || !mat) { report.AppendLine($"{model}\tmissing"); continue; }
                report.AppendLine($"{model}\t{Tris(fbxMesh)}\t{(oldMesh ? Tris(oldMesh) : 0)}\t{Tris(optMesh)}");
                // The pack mesh with the pack texture: the material may hold a texture baked for the game's copy.
                var fbxMat = new Material(mat);
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.ChangeExtension(fbxPath, null) + "_albedo.png");
                if (albedo) fbxMat.SetTexture("_MainTex", albedo);
                Shot(root.transform, cam, rt, fbxMesh, fbxMat, $"Temp/meshcmp/{model}_fbx.png");
                Object.DestroyImmediate(fbxMat);
                Shot(root.transform, cam, rt, optMesh, mat, $"Temp/meshcmp/{model}_opt.png");
                if (oldMesh) Shot(root.transform, cam, rt, oldMesh, mat, $"Temp/meshcmp/{model}_old.png");
            }
            File.WriteAllText("Temp/meshcmp/tris.txt", report.ToString());
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(root);
            Debug.Log("[MeshQuality]\n" + report);
        }

        /// <summary>Per mesh: how many copies stand on the open level's map and the triangles of one.</summary>
        [MenuItem("Tools/Hole Dev/Dump Level Mesh Budget")]
        static void DumpBudget()
        {
            var gm = GameManager.Instance;
            var counts = new Dictionary<(string name, int tris), int>();
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded || scene == gm.gameObject.scene) continue;
                foreach (var go in scene.GetRootGameObjects())
                {
                    foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) Add(counts, f.sharedMesh);
                    foreach (var f in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Add(counts, f.sharedMesh);
                }
            }
            var sb = new System.Text.StringBuilder();
            foreach (var kv in counts.OrderByDescending(k => k.Key.tris * k.Value))
                sb.AppendLine($"{gm.DebugLevelName}\t{kv.Key.name}\t{kv.Value}\t{kv.Key.tris}");
            File.AppendAllText("Temp/mesh_budget.txt", sb.ToString());
        }

        static void Add(Dictionary<(string name, int tris), int> counts, Mesh m)
        {
            if (!m) return;
            var key = (m.name, Tris(m));
            counts.TryGetValue(key, out int n);
            counts[key] = n + 1;
        }

        static int Tris(Mesh m)
        {
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3;
            return (int)n;
        }

        static void Shot(Transform root, Camera cam, RenderTexture rt, Mesh mesh, Material mat, string path)
        {
            var go = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var b = go.GetComponent<MeshRenderer>().bounds;
            float size = b.extents.magnitude;
            // The game's camera pitch (52°), close enough to see the surface.
            var rot = Quaternion.Euler(52f, 0f, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = b.center - rot * Vector3.forward * (size / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
