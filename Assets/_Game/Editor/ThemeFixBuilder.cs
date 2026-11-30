using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Hand-made FBX models (Assets/ThemeFix/Map 10, flat material colours, no textures) that replace the generated
    /// models of a theme: same item names, so the layouts, counts and goals stay.
    /// </summary>
    public static partial class ThemeFixBuilder
    {
        const string Source = "Assets/ThemeFix/Map 10";
        const string Built = "Assets/Art/map10_cong_vien_giai_tri/Built";

        /// <summary>FBX file -> item it replaces (children_10 has no new model).</summary>
        static readonly Dictionary<string, string> Items = new Dictionary<string, string>
        {
            { "Chau Cay", "ticket_10" }, { "Bong Ngo", "popcorn_bucket_10" }, { "Xe Bong", "food_cart_10" }, { "Xe Dien", "bumper_car_10" },
            { "Bap Benh", "carousel_horse_10" }, { "Dap Vit", "game_booth_10" }, { "Du Quay Ngua", "carousel_10" }, { "Du Quay", "ferris_wheel_10" },
        };

        /// <summary>Old and new models side by side in Temp/themefix/*.png, hierarchy and sizes in Temp/themefix/info.txt.</summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Preview Map 10")]
        static void Preview()
        {
            Directory.CreateDirectory("Temp/themefix");
            var sb = new StringBuilder();
            foreach (var kv in Items)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Source}/{kv.Key}.fbx");
                var old = AssetDatabase.LoadAssetAtPath<GameObject>($"{Built}/{kv.Value}/{kv.Value}.prefab");
                sb.AppendLine($"== {kv.Key} -> {kv.Value}");
                foreach (var r in fbx.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
                    var b = r.bounds;
                    sb.AppendLine($"  {r.name} tris {Enumerable.Range(0, m.subMeshCount).Sum(k => (int)m.GetIndexCount(k)) / 3} centre {b.center:F3} size {b.size:F3} mats " +
                                  string.Join(", ", r.sharedMaterials.Select(x => x ? $"{x.name}=#{ColorUtility.ToHtmlStringRGBA(x.HasProperty("_BaseColor") ? x.GetColor("_BaseColor") : x.color)}" : "none")));
                }
                Shot(old, $"Temp/themefix/{kv.Value}_old.png", 0f);
                Shot(fbx, $"Temp/themefix/{kv.Value}_new.png", 0f);
                if (kv.Value == "game_booth_10") for (int q = 0; q < 4; q++) Shot(old, $"Temp/themefix/booth_{q * 90}.png", q * 90f - 25f);
            }
            File.WriteAllText("Temp/themefix/info.txt", sb.ToString());
            Debug.Log("[ThemeFix] preview done");
        }

        /// <summary>The base map FBX: hierarchy, sizes and edges in Temp/themefix/base.txt, pictures in Temp/themefix/base_*.png.</summary>
        [MenuItem("Tools/Hole Dev/Theme Fix/Preview Base Map")]
        static void PreviewBase()
        {
            Directory.CreateDirectory("Temp/themefix");
            var sb = new StringBuilder();
            var path = "Assets/ThemeFix/Base Map.fbx";
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var t in fbx.GetComponentsInChildren<Transform>(true))
            {
                sb.Append($"{t.name} parent {(t.parent ? t.parent.name : "-")} pos {t.position:F4} rot {t.eulerAngles:F1} scale {t.lossyScale:F3}");
                var r = t.GetComponent<MeshRenderer>();
                if (r)
                {
                    var m = t.GetComponent<MeshFilter>().sharedMesh;
                    sb.Append($" | verts {m.vertexCount} bounds c {r.bounds.center:F4} s {r.bounds.size:F4} uv {m.uv.Length}");
                    for (int i = 0; i < m.subMeshCount; i++)
                    {
                        var mat = r.sharedMaterials[Mathf.Min(i, r.sharedMaterials.Length - 1)];
                        var pts = m.GetTriangles(i).Select(k => t.TransformPoint(m.vertices[k])).ToList();
                        sb.AppendLine(); sb.Append($"    sub {i}: {m.GetIndexCount(i) / 3} tris {(mat ? mat.name + " #" + ColorUtility.ToHtmlStringRGBA(ColorOf(mat)) + " tex " + (mat.mainTexture ? mat.mainTexture.name : "none") : "none")} x {pts.Min(v => v.x):F4}..{pts.Max(v => v.x):F4} y {pts.Min(v => v.y):F4}..{pts.Max(v => v.y):F4} z {pts.Min(v => v.z):F4}..{pts.Max(v => v.z):F4}");
                    }
                }
                sb.AppendLine();
            }
            // Every triangle (corners, submesh) for a closer look outside Unity.
            var f = fbx.GetComponentInChildren<MeshFilter>(); var ms = f.sharedMesh; var tl = new StringBuilder();
            for (int i = 0; i < ms.subMeshCount; i++)
            {
                var idx = ms.GetTriangles(i);
                for (int k = 0; k < idx.Length; k++)
                {
                    var v = f.transform.TransformPoint(ms.vertices[idx[k]]); var n = ms.normals[idx[k]];
                    tl.Append(System.FormattableString.Invariant($"{i} {v.x:F4} {v.y:F4} {v.z:F4} {n.x:F3} {n.y:F3} {n.z:F3};"));
                }
            }
            File.WriteAllText("Temp/themefix/base_tris.txt", tl.ToString());
            File.WriteAllText("Temp/themefix/base.txt", sb.ToString());
            foreach (var (n, p, y) in new[] { ("angle", 50f, 40f), ("top", 89.9f, 0f), ("side", 8f, 0f), ("under", -40f, 40f) }) Shot(fbx, $"Temp/themefix/base_{n}.png", y - 25f, p);
        }

        static void Shot(GameObject prefab, string path, float yaw, float pitch = 25f)
        {
            if (!prefab) return;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = Object.Instantiate(prefab);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                var rs = go.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var lg = new GameObject("l"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lg, scene);
                var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; lg.transform.rotation = Quaternion.Euler(45f, 30f, 0f);
                var cg = new GameObject("c"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cg, scene);
                var cam = cg.AddComponent<Camera>();
                cam.scene = scene; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .8f, .85f);
                cam.transform.rotation = Quaternion.Euler(pitch, 25f + yaw, 0f);
                float e = b.extents.magnitude;
                cam.orthographicSize = e; cam.nearClipPlane = e * .01f; cam.farClipPlane = e * 10f;
                cam.transform.position = b.center - cam.transform.forward * e * 4f;
                var rt = new RenderTexture(480, 480, 24) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(480, 480, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 480, 480), 0, 0); t.Apply();
                RenderTexture.active = null; cam.targetTexture = null;
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t); Object.DestroyImmediate(rt);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
