using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Tools/Hole Dev/Compare Neon Mesh Quality: renders a few Neon Toytown models from the game's camera angle,
    /// the original FBX mesh next to the simplified copy the maps use (Assets/Art/NeonToytown/Optimized), to
    /// Temp/meshcmp/&lt;model&gt;_{fbx,opt}.png with the triangle counts in Temp/meshcmp/tris.txt.
    /// </summary>
    public static class DevMeshQuality
    {
        static readonly string[] Models = { "oak_tree", "pine_tree", "sedan", "taxi", "house", "bush", "bench", "shop" };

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

            foreach (var model in Models)
            {
                var fbxPath = AssetDatabase.FindAssets(model + " t:Model", new[] { "Assets/Art/NeonToytown" })
                    .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == model);
                var fbxMesh = fbxPath != null ? AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Mesh>().FirstOrDefault() : null;
                var optMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Art/NeonToytown/Optimized/{model}.asset");
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/NeonToytown/Materials/{model}.mat");
                if (!fbxMesh || !optMesh || !mat) { report.AppendLine($"{model}: missing"); continue; }
                report.AppendLine($"{model}: original {fbxMesh.triangles.Length / 3} tris, in game {optMesh.triangles.Length / 3} tris");
                Shot(root.transform, cam, rt, fbxMesh, mat, $"Temp/meshcmp/{model}_fbx.png");
                Shot(root.transform, cam, rt, optMesh, mat, $"Temp/meshcmp/{model}_opt.png");
            }
            File.WriteAllText("Temp/meshcmp/tris.txt", report.ToString());
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(root);
            Debug.Log("[MeshQuality]\n" + report);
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
