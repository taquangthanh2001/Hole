using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>Renders the old one-piece Neon towers next to the floor-module stacks on the same plots into Temp/tower_compare.png.</summary>
    public static class DevTowerCompare
    {
        [MenuItem("Tools/Hole Dev/Compare Towers")]
        static void Compare()
        {
            var root = new GameObject("TowerCompare");
            try
            {
                var oldApt = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/NeonToytown/Buildings/apartment/apartment.fbx");
                var oldOff = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/NeonToytown/Buildings/office/office.fbx");
                var aptFloor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/NeonToytown/Buildings/apartment_floor/apartment_floor.fbx");
                var offFloor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/NeonToytown/Buildings/office_floor/office_floor.fbx");
                // Typical Level 1 plots: (footprint width, original height).
                var plots = new[] { (6.5f, 40f), (13.7f, 40f) };
                float x = 0f;
                foreach (var (oldModel, floorModel) in new[] { (oldApt, aptFloor), (oldOff, offFloor) })
                    foreach (var (w, h) in plots)
                    {
                        // Old: one model scaled to the plot (never taller than the original).
                        var o = (GameObject)Object.Instantiate(oldModel, root.transform);
                        var ob = Bounds(o);
                        float u = Mathf.Min(w / ob.size.x, w / ob.size.z, h / ob.size.y);
                        o.transform.localScale = Vector3.one * u;
                        o.transform.position = new Vector3(x, 0f, 0f);
                        x += w + 3f;
                        // New: floor modules up to the original height, 2..8 floors.
                        var mb = Bounds(floorModel);
                        float fit = w / Mathf.Max(mb.size.x, mb.size.z);
                        int floors = Mathf.Clamp(Mathf.RoundToInt(h / (mb.size.y * fit)), 2, 8);
                        var s = new GameObject("stack").transform;
                        s.SetParent(root.transform);
                        for (int k = 0; k < floors; k++)
                        {
                            var f = (GameObject)Object.Instantiate(floorModel, s);
                            f.transform.localPosition = new Vector3(0f, mb.size.y * k, 0f);
                        }
                        s.localScale = Vector3.one * fit;
                        s.position = new Vector3(x, 0f, 0f);
                        x += w + 8f;
                        Debug.Log($"[TowerCompare] {oldModel.name} plot {w} m: old {Bounds(o).size.y:F1} m tall, new {floors} floors {Bounds(s.gameObject).size.y:F1} m tall");
                    }
                foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 31;

                var all = Bounds(root);
                var camGo = new GameObject("cam");
                var cam = camGo.AddComponent<Camera>();
                cam.cullingMask = 1 << 31;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.75f, 0.85f, 0.95f);
                cam.orthographic = true;
                cam.orthographicSize = all.size.y * 0.6f;
                cam.transform.position = new Vector3(all.center.x, all.center.y, -60f);
                cam.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
                var light = new GameObject("light").AddComponent<Light>();
                light.type = LightType.Directional;
                light.cullingMask = 1 << 31;
                light.transform.rotation = Quaternion.Euler(35f, 30f, 0f);
                var rt = new RenderTexture(2400, 1000, 24);
                cam.aspect = 2.4f;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes("Temp/tower_compare.png", tex.EncodeToPNG());
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(light.gameObject);
                Object.DestroyImmediate(rt);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
