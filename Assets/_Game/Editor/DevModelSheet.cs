using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Reference sheet of a game model for the 3D team: four views (front three-quarter from above, front, side,
    /// back three-quarter) on a light grey background, light coming from the camera's upper left in every view so the
    /// shape reads. Reads Temp/model_sheet.txt, one line per model: "prefabId|output png path[|lod[|pitch for every view]]" (lod 1/2 draws the lighter copies the game uses far away). Log in
    /// Temp/model_sheet_log.txt.
    /// </summary>
    public static class DevModelSheet
    {
        const int Layer = 30, Cell = 1024;

        static readonly (float pitch, float yaw)[] Views =
        {
            (28f, -35f),  // front three-quarter, a bit above
            (8f, 0f),     // front
            (8f, 90f),    // side
            (28f, 145f),  // back three-quarter
        };

        [MenuItem("Tools/Hole Dev/Model Reference Sheet")]
        static void Run()
        {
            var log = new StringBuilder();
            foreach (var raw in File.ReadAllLines("Temp/model_sheet.txt"))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                var parts = line.Split('|');
                try { log.AppendLine(Sheet(parts[0], parts[1], parts.Length > 2 ? int.Parse(parts[2]) : 0, parts.Length > 3 ? float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture) : -1f)); }
                catch (System.Exception ex) { log.AppendLine($"{parts[0]}\tERROR\t{ex.Message}"); }
            }
            log.AppendLine("DONE");
            File.WriteAllText("Temp/model_sheet_log.txt", log.ToString());
        }

        static GameObject FindPrefab(string id)
        {
            foreach (var g in AssetDatabase.FindAssets(id + " t:Prefab"))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith("/Built/" + id + "/" + id + ".prefab")) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
            }
            return null;
        }

        static string Sheet(string id, string path, int lod, float pitch)
        {
            // "wall_straight_09*3": three fence pieces in a row as a level places them (scale length x 5 x 5, each
            // 0.2 m shorter apart than long), to see how the pieces join.
            int row = 0;
            if (id.Contains("*")) { row = int.Parse(id.Substring(id.IndexOf('*') + 1)); id = id.Substring(0, id.IndexOf('*')); }
            var prefab = FindPrefab(id);
            if (!prefab) return $"{id}\tERROR\tno prefab";
            GameObject go;
            if (row > 0)
            {
                go = new GameObject(id + " row");
                const float Length = 6f, Height = 5f;
                for (int i = 0; i < row; i++)
                {
                    var piece = (GameObject)Object.Instantiate(prefab, go.transform);
                    piece.transform.localScale = new Vector3(Length, Height, Height);
                    piece.transform.localPosition = new Vector3((i - (row - 1) * .5f) * (Length - .2f), 0f, 0f);
                }
            }
            else go = (GameObject)Object.Instantiate(prefab);
            go.transform.SetPositionAndRotation(new Vector3(0f, -800f, 0f), Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var camGo = new GameObject("SheetCamera");
            var lightGo = new GameObject("SheetLight");
            var sheet = new Texture2D(Cell * 2, Cell * 2, TextureFormat.RGB24, false);
            var ambMode = RenderSettings.ambientMode;
            var ambColor = RenderSettings.ambientLight;
            try
            {
                // Closest LOD only.
                foreach (var lg in go.GetComponentsInChildren<LODGroup>(true))
                {
                    var lods = lg.GetLODs();
                    for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) r.enabled = false;
                }
                Bounds b = default;
                bool any = false;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
                foreach (var r in go.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled) continue;
                    if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) {
                        mf.sharedMesh = HoleGame.ModelLods.FullOf(mf.sharedMesh);
                        var chain = HoleGame.ModelLods.For(mf.sharedMesh);
                        if (lod > 0 && chain != null) mf.sharedMesh = chain[Mathf.Min(lod, chain.Length - 1)];
                    }
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (!any) return $"{id}\tERROR\tno meshes";

                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.66f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.0f;
                light.shadows = LightShadows.Soft;
                light.cullingMask = 1 << Layer;
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.87f, 0.89f, 1f);
                cam.fieldOfView = 26f;
                cam.allowMSAA = true;
                float radius = b.extents.magnitude;
                float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.04f;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = dist + radius * 4f;

                var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(Cell, Cell, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8 });
                for (int v = 0; v < Views.Length; v++)
                {
                    var rot = Quaternion.Euler(pitch >= 0f ? pitch : Views[v].pitch, HoleGame.IconRenderer.FrontYaw + Views[v].yaw, 0f);
                    cam.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * dist, rot);
                    lightGo.transform.rotation = Quaternion.Euler(45f, HoleGame.IconRenderer.FrontYaw + Views[v].yaw + 40f, 0f);
                    cam.targetTexture = rt;
                    var request = new RenderPipeline.StandardRequest { destination = rt };
                    if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                    else cam.Render();
                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    int x = (v % 2) * Cell, y = (1 - v / 2) * Cell;
                    sheet.ReadPixels(new Rect(0, 0, Cell, Cell), x, y);
                    RenderTexture.active = prev;
                    cam.targetTexture = null;
                }
                RenderTexture.ReleaseTemporary(rt);

                // Thin white lines between the four views.
                for (int i = 0; i < Cell * 2; i++)
                    for (int k = -2; k <= 2; k++) { sheet.SetPixel(Cell + k, i, Color.white); sheet.SetPixel(i, Cell + k, Color.white); }
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                return $"{id}\tOK\t{b.size.x:0.###}\t{b.size.y:0.###}\t{b.size.z:0.###}";
            }
            finally
            {
                RenderSettings.ambientMode = ambMode;
                RenderSettings.ambientLight = ambColor;
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(lightGo);
                Object.DestroyImmediate(go);
            }
        }
    }
}
