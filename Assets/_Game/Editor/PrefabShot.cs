using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Dev: renders the prefab named in Temp/prefab_shot.txt (asset path) from a three-quarter view above to
    /// Temp/prefab_shot.png, to check a built model without the game's camera and fading in the way.
    /// </summary>
    public static class PrefabShot
    {
        [MenuItem("Tools/Hole Dev/Render Prefab From File")]
        static void Render()
        {
            var lines = File.ReadAllText("Temp/prefab_shot.txt").Trim().Split(' ');
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(lines[0]);
            float yaw = lines.Length > 1 ? float.Parse(lines[1], System.Globalization.CultureInfo.InvariantCulture) : 35f;
            if (!prefab) { Debug.LogError("[PrefabShot] no prefab " + lines[0]); return; }
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                    b.Encapsulate(mf.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            }
            var lightGo = new GameObject("Light");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            lightGo.transform.rotation = Quaternion.Euler(50f, yaw + 20f, 0f);
            var camGo = new GameObject("Camera");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = scene;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.75f, 0.8f, 0.85f);
            cam.fieldOfView = 30f;
            float dist = b.extents.magnitude / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f;
            var rot = Quaternion.Euler(30f, yaw, 0f);
            camGo.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * dist, rot);
            cam.nearClipPlane = dist * 0.05f;
            cam.farClipPlane = dist * 3f;
            const int w = 1024, h = 768;
            cam.aspect = (float)w / h;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes("Temp/prefab_shot.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            Debug.Log($"[PrefabShot] {lines[0]} bounds {b.size}");
        }
    }
}
