using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    public static partial class RaccoonSwap
    {
        /// <summary>The model's texture next to the FBX (NN_id_Tex.png / .jpg), or null.</summary>
        public static Texture2D TextureOf(string fbx)
        {
            // NN_id_Tex.png/jpg, or NN_id.png/jpg beside the FBX.
            var bare = fbx.Substring(0, fbx.Length - 4);
            // Or one texture shared by a set (Wall_straight/wall_straight.jpg for NN_wall_straight_MM.fbx).
            var shared = Path.GetDirectoryName(fbx).Replace('\\', '/') + "/" + System.Text.RegularExpressions.Regex.Replace(Path.GetFileName(bare), @"^\d+_|_\d+$", "");
            foreach (var stem in new[] { bare + "_Tex", bare, shared })
                foreach (var ext in new[] { ".png", ".jpg", ".jpeg" })
                {
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(stem + ext);
                    if (t) return t;
                }
            return null;
        }

        /// <summary>Old prefab (top row) and new FBX (bottom row) seen from yaw 0/90/180/270 -> Temp/raccoon/&lt;id&gt;.png.
        /// The game's front view is the yaw 180 column (IconRenderer.FrontYaw).</summary>
        [MenuItem("Tools/Hole Dev/Raccoon/Shots")]
        static void Shots()
        {
            Directory.CreateDirectory("Temp/raccoon");
            foreach (var (fbx, id) in Models())
            {
                var neu = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var oldPath = OldPrefabPath(id);
                var old = oldPath != null ? AssetDatabase.LoadAssetAtPath<GameObject>(oldPath) : null;
                const int S = 360;
                var sheet = new Texture2D(S * 4, S * 2, TextureFormat.RGB24, false);
                for (int q = 0; q < 4; q++)
                {
                    try { Paste(sheet, Shot(old, q * 90f, 15f, S, null), q * S, S); }
                    catch (System.Exception ex) { File.AppendAllText("Temp/raccoon_err.txt", id + ": " + ex + "\n"); }
                    Paste(sheet, Shot(neu, q * 90f, 15f, S, TextureOf(fbx)), q * S, 0);
                }
                File.WriteAllBytes($"Temp/raccoon/{id}.png", sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
        }

        static void Paste(Texture2D sheet, Texture2D t, int x, int y)
        {
            if (!t) return;
            sheet.SetPixels(x, y, t.width, t.height, t.GetPixels());
            Object.DestroyImmediate(t);
        }

        public static Texture2D Shot(GameObject prefab, float yaw, float pitch, int size, Texture2D tex)
        {
            if (!prefab) return null;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = Object.Instantiate(prefab);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                var rs = go.GetComponentsInChildren<Renderer>();
                if (tex)
                    foreach (var r in rs)
                        r.sharedMaterials = r.sharedMaterials.Select(m => { var c = new Material(m); c.SetTexture("_BaseMap", tex); c.SetTexture("_MainTex", tex); c.color = Color.white; return c; }).ToArray();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var lg = new GameObject("l"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lg, scene);
                var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; lg.transform.rotation = Quaternion.Euler(45f, yaw + 30f, 0f);
                var cg = new GameObject("c"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cg, scene);
                var cam = cg.AddComponent<Camera>();
                cam.scene = scene; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .8f, .85f);
                cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
                float e = b.extents.magnitude;
                cam.orthographicSize = e; cam.nearClipPlane = e * .01f; cam.farClipPlane = e * 10f;
                cam.transform.position = b.center - cam.transform.forward * e * 4f;
                var rt = new RenderTexture(size, size, 24) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
                RenderTexture.active = null; cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                return t;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
