using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// How the edge walls of the fenced levels sit on the shore (2026-12-14). For every wall piece: its length, height and
    /// thickness in metres, and the gap between its inner face and the land edge found by rays down on the ground meshes
    /// (positive = water between, negative = the wall stands on the land). Writes Temp/wall_edge.txt (one line per piece)
    /// and Temp/wall_edge/&lt;scene&gt;_&lt;k&gt;.png close-ups of a few pieces. Scenes opened additively and closed again.
    /// </summary>
    public static class DevWallEdge
    {
        static readonly string[] Scenes = { "L_Map10_A", "L_Map5_A", "L_Map8_A", "L_Map9_A" };
        const float Reach = 5f, Step = 0.04f;

        [MenuItem("Tools/Hole Dev/Wall Edge Check")]
        static void Run()
        {
            var only = File.Exists("Temp/wall_edge_req.txt") ? File.ReadAllText("Temp/wall_edge_req.txt").Trim() : "";
            var log = new StringBuilder();
            Directory.CreateDirectory("Temp/wall_edge");
            foreach (var name in Scenes.Where(s => only.Length == 0 || only.Split(' ').Contains(s)))
            {
                try { Check(name, log); }
                catch (System.Exception ex) { log.AppendLine($"ERROR {name} {ex}"); }
            }
            File.WriteAllText("Temp/wall_edge.txt", log.ToString());
            Debug.Log("[WallEdge] Temp/wall_edge.txt");
        }

        static void Check(string sceneName, StringBuilder log)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/_Game/Levels/Generated/{sceneName}.unity", OpenSceneMode.Additive);
            var added = new List<MeshCollider>();
            var camGo = new GameObject("WallEdgeCamera");
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
                var walls = all.Where(t => t.name.StartsWith("wall_") && t.GetComponent<Rigidbody>()).ToList();
                // The ground: meshes not under any item (items carry a Rigidbody).
                foreach (var mf in all.Select(t => t.GetComponent<MeshFilter>()).Where(m => m && m.sharedMesh))
                {
                    if (mf.GetComponentInParent<Rigidbody>(true)) continue;
                    var r = mf.GetComponent<Renderer>();
                    if (!r || !r.enabled || !mf.gameObject.activeInHierarchy) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    added.Add(mc);
                }
                Physics.SyncTransforms();
                var ground = new HashSet<Collider>(added);
                var hitNames = new Dictionary<string, int>();
                log.AppendLine($"# {sceneName} walls={walls.Count} groundMeshes={added.Count}");
                var inv = CultureInfo.InvariantCulture;
                var shots = new List<(Transform t, float inner)>();
                int k = 0;
                foreach (var w in walls)
                {
                    var b = LocalBounds(w);
                    // Land profile along the wall's normal through its middle.
                    var c = w.TransformPoint(new Vector3(b.center.x, 0f, b.center.z)); c.y = 0f;
                    var n = w.forward; n.y = 0f; n.Normalize();
                    int steps = Mathf.RoundToInt(Reach / Step);
                    bool Land(float s)
                    {
                        var p = c + n * s;
                        foreach (var h in Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 60f))
                        {
                            if (!ground.Contains(h.collider)) continue;
                            var key = h.collider.name + $"@{h.point.y:F1}";
                            hitNames[key] = hitNames.TryGetValue(key, out var v) ? v + 1 : 1;
                            if (h.point.y > -0.25f) return true;
                        }
                        return false;
                    }
                    bool plus = Land(Reach), minus = Land(-Reach);
                    float dir = plus && !minus ? 1f : !plus && minus ? -1f : 0f;
                    float edge = float.NaN;
                    if (dir != 0f)
                    {
                        // Walk from the sea side to the land side: the first land point is the edge (from the middle line).
                        for (int i = -steps; i <= steps; i++) if (Land(dir * i * Step)) { edge = i * Step; break; }
                    }
                    // Faces along the normal, measured toward the land.
                    float zc = b.center.z * dir, half = b.extents.z;
                    float innerFace = zc + half, outerFace = zc - half;
                    float gap = edge - innerFace;   // >0 water between the inner face and the land
                    log.AppendLine(string.Format(inv, "{0} {1:F2} {2:F2} L={3:F2} H={4:F2} T={5:F2} dir={6} edge={7:F2} gap={8:F2} outer={9:F2}",
                        k, w.position.x, w.position.z, b.size.x, b.size.y, b.size.z, dir, edge, gap, edge - outerFace));
                    if (w.TryGetComponent<BoxCollider>(out var box))
                    {
                        var hits = Physics.OverlapBox(w.TransformPoint(box.center), Vector3.Scale(box.size, w.lossyScale) / 2f, w.rotation)
                            .Where(h => !ground.Contains(h) && h.attachedRigidbody && !h.attachedRigidbody.name.StartsWith("wall_") && h.gameObject.scene == scene).ToList();
                        if (hits.Count > 0) log.AppendLine($"#touch {k} " + string.Join(",", hits.Select(h => h.attachedRigidbody.name)));
                    }
                    var ls = w.GetComponentInChildren<MeshFilter>().transform.lossyScale;
                    log.AppendLine(string.Format(inv, "#scale {0} {1:F3} {2:F3} {3:F3}", k, ls.x, ls.y, ls.z));
                    if (k % 25 == 0) shots.Add((w, dir));
                    if (k == 0) log.AppendLine(Parts(w, b));
                    k++;
                }
                foreach (var kv in hitNames.OrderByDescending(kv => kv.Value).Take(12)) log.AppendLine($"#hit {kv.Key} {kv.Value}");
                foreach (var mc in added) Object.DestroyImmediate(mc);
                added.Clear();
                // Only this scene drawn in the pictures (the editor's open scene may lie under it).
                var hidden = new List<Renderer>();
                for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                {
                    var other = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                    if (other == scene || !other.isLoaded) continue;
                    foreach (var r in other.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>()).Where(r => r.enabled)) { r.enabled = false; hidden.Add(r); }
                }
                hiddenAll = hidden;
                // Close-ups: from the land, a little up, looking out over the wall; and from the sea.
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false; cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.45f, 0.65f, 0.9f);
                int s = 0;
                foreach (var (t, dir) in shots)
                {
                    var b = LocalBounds(t);
                    var c = t.TransformPoint(b.center);
                    var n = t.forward * (dir == 0f ? 1f : dir); n.y = 0f; n.Normalize();
                    var side = t.right; side.y = 0f; side.Normalize();
                    float h = Mathf.Max(1f, b.size.y);
                    Shot(cam, c + n * 5f * h + side * 2f * h + Vector3.up * 2.5f * h, c, $"Temp/wall_edge/{sceneName}_{s}_land.png");
                    Shot(cam, c - n * 5f * h + side * 2f * h + Vector3.up * 2.5f * h, c, $"Temp/wall_edge/{sceneName}_{s}_sea.png");
                    s++;
                }
            }
            finally
            {
                foreach (var mc in added) if (mc) Object.DestroyImmediate(mc);
                if (hiddenAll != null) foreach (var r in hiddenAll) if (r) r.enabled = true;
                hiddenAll = null;
                Object.DestroyImmediate(camGo);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static List<Renderer> hiddenAll;

        [System.Serializable] class Item { public string id, prefabId; public float x, z, yaw, length, width; }
        [System.Serializable] class Level { public Item[] items; }

        /// <summary>How far inside the land edge a piece's outer face stands (m).</summary>
        const float Inset = 0.08f;

        /// <summary>
        /// Every fence piece of the fenced levels moved along its normal so it stands on the land with its outer face on
        /// the land edge (2026-12-14: Map 10 stood 2 m out in the sea, the others 0.2 m). Measured on the scene's ground
        /// meshes at the piece's middle and near both ends (the most inland of them, at most 0.5 m past the middle, so a
        /// piece on a bend does not hang over the water). Writes Temp/wall_shift.txt "scene id x z" for wall_shift_apply.py.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Walls To Shore Edge")]
        static void ToEdge()
        {
            var inv = CultureInfo.InvariantCulture;
            var outp = new StringBuilder();
            foreach (var sceneName in Scenes)
            {
                var file = WallDump.JsonFor(sceneName) ?? WallDump.JsonFor(System.Text.RegularExpressions.Regex.Replace(sceneName, @"^L_Map(\d)_", "L_Map0$1_"));
                var scene = EditorSceneManager.OpenScene($"Assets/_Game/Levels/Generated/{sceneName}.unity", OpenSceneMode.Additive);
                var added = new List<MeshCollider>();
                try
                {
                    foreach (var mf in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>()))
                    {
                        if (!mf.sharedMesh || mf.GetComponentInParent<Rigidbody>(true)) continue;
                        var r = mf.GetComponent<Renderer>();
                        if (!r || !r.enabled) continue;
                        var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; added.Add(mc);
                    }
                    Physics.SyncTransforms();
                    var ground = new HashSet<Collider>(added);
                    bool Land(Vector3 p)
                    {
                        foreach (var h in Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 60f))
                            if (ground.Contains(h.collider) && h.point.y > -0.25f) return true;
                        return false;
                    }
                    var walls = JsonUtility.FromJson<Level>(File.ReadAllText(file)).items.Where(i => i.prefabId.StartsWith("wall_")).ToList();
                    float moved = 0f, most = 0f; int lost = 0;
                    foreach (var w in walls)
                    {
                        var c = new Vector3(w.x, 0f, w.z);
                        var rot = Quaternion.Euler(0f, -w.yaw, 0f);
                        var n = rot * Vector3.forward; var along = rot * Vector3.right;
                        bool plus = Land(c + n * Reach), minus = Land(c - n * Reach);
                        if (plus == minus) { lost++; continue; }
                        var d = plus ? n : -n;
                        float EdgeAt(Vector3 o)
                        {
                            int steps = Mathf.RoundToInt(Reach / Step);
                            for (int i = -steps; i <= steps; i++) if (Land(o + d * i * Step)) return i * Step;
                            return float.NaN;
                        }
                        float e = EdgeAt(c);
                        if (float.IsNaN(e)) { lost++; continue; }
                        foreach (var u in new[] { -0.4f, 0.4f })
                        {
                            float eu = EdgeAt(c + along * u * w.length);
                            if (!float.IsNaN(eu)) e = Mathf.Max(e, Mathf.Min(eu, e + 0.5f));
                        }
                        float half = UnitHalfThickness(w.prefabId) * w.width;
                        float shift = e + Inset + half;   // the middle line goes there; outer face Inset inside the land edge
                        var p = c + d * shift;
                        moved += Mathf.Abs(shift); most = Mathf.Max(most, Mathf.Abs(shift));
                        outp.AppendLine(string.Format(inv, "{0} {1} {2:F3} {3:F3}", sceneName, w.id, p.x, p.z));
                    }
                    Debug.Log($"[WallEdge] {sceneName}: {walls.Count} pieces, mean move {moved / Mathf.Max(1, walls.Count - lost):F2} m, most {most:F2} m, {lost} not on a shore");
                    outp.AppendLine($"# {sceneName} mean {moved / Mathf.Max(1, walls.Count - lost):F2} most {most:F2} lost {lost}");
                }
                finally
                {
                    foreach (var mc in added) if (mc) Object.DestroyImmediate(mc);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
            File.WriteAllText("Temp/wall_shift.txt", outp.ToString());
        }

        static readonly Dictionary<string, float> unitHalf = new Dictionary<string, float>();

        /// <summary>Half the fence model's thickness at scale 1 (its prefab; the levels scale it by width).</summary>
        static float UnitHalfThickness(string prefabId)
        {
            if (unitHalf.TryGetValue(prefabId, out var h)) return h;
            var guid = AssetDatabase.FindAssets($"{prefabId} t:Prefab").First(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == prefabId);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            return unitHalf[prefabId] = LocalBounds(prefab.transform).extents.z;
        }

        /// <summary>Depth (along the normal) of the end post and of the middle of the piece, in metres.</summary>
        static string Parts(Transform root, Bounds b)
        {
            float pMin = float.MaxValue, pMax = float.MinValue, mMin = float.MaxValue, mMax = float.MinValue, pxMax = float.MinValue;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh || mf.name.Contains("LOD1") || mf.name.Contains("LOD2")) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var p = root.InverseTransformPoint(mf.transform.TransformPoint(v));
                    float u = (p.x - b.min.x) / b.size.x;
                    if (u < 0.12f && p.y < b.min.y + b.size.y * 0.5f) { pMin = Mathf.Min(pMin, p.z); pMax = Mathf.Max(pMax, p.z); }
                    if (Mathf.Abs(u - 0.5f) < 0.04f) { mMin = Mathf.Min(mMin, p.z); mMax = Mathf.Max(mMax, p.z); }
                }
            }
            var sc = root.GetComponentsInChildren<MeshFilter>().First().transform.localScale;
            return string.Format(CultureInfo.InvariantCulture, "#parts postDepth={0:F2} middleDepth={1:F2} scale={2}", pMax - pMin, mMax - mMin, sc);
        }

        static void Shot(Camera cam, Vector3 from, Vector3 at, string file)
        {
            const int W = 1024, H = 640;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>The wall's drawn meshes in its own (root) space.</summary>
        static Bounds LocalBounds(Transform root)
        {
            bool any = false; var b = new Bounds();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
                    var p = root.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }
    }
}
