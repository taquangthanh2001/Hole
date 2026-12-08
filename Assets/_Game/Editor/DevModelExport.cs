using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Exports built item prefabs as the game draws them (full mesh, the game's texture and colour) to .glb, with a side
    /// view picture of each, for sending the models out to be redone. Reads Temp/model_export.txt, one line per model:
    /// "prefabId|output path without extension". Writes a line per model to Temp/model_export_log.txt.
    /// </summary>
    public static class DevModelExport
    {
        const int Layer = 30, Shot = 1024;

        [MenuItem("Tools/Hole Dev/Export Game Models")]
        static void Run()
        {
            var log = new StringBuilder();
            foreach (var raw in File.ReadAllLines("Temp/model_export.txt"))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                var parts = line.Split('|');
                string id = parts[0], outBase = parts[1];
                try { log.AppendLine(Export(id, outBase)); }
                catch (System.Exception ex) { log.AppendLine($"{id}\tERROR\t{ex.Message}"); }
            }
            log.AppendLine("DONE");
            File.WriteAllText("Temp/model_export_log.txt", log.ToString());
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

        class Part { public Mesh mesh; public Matrix4x4 m; public Material[] mats; }

        static string Export(string id, string outBase)
        {
            var prefab = FindPrefab(id);
            if (!prefab) return $"{id}\tERROR\tno prefab";
            var go = (GameObject)Object.Instantiate(prefab);
            go.transform.SetPositionAndRotation(new Vector3(0f, -800f, 0f), Quaternion.identity);
            go.transform.localScale = Vector3.one;
            try
            {
                // Only the closest LOD when a LOD group is there.
                var skip = new HashSet<Renderer>();
                foreach (var lg in go.GetComponentsInChildren<LODGroup>(true))
                {
                    var lods = lg.GetLODs();
                    for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) skip.Add(r);
                }
                var toRoot = go.transform.worldToLocalMatrix;
                var list = new List<Part>();
                foreach (var r in go.GetComponentsInChildren<Renderer>(false))
                {
                    if (skip.Contains(r) || !r.enabled) continue;
                    Mesh mesh = null;
                    Matrix4x4 m;
                    if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
                    {
                        mesh = HoleGame.ModelLods.FullOf(mf.sharedMesh);
                        m = toRoot * r.transform.localToWorldMatrix;
                    }
                    else if (r is SkinnedMeshRenderer smr)
                    {
                        mesh = new Mesh();
                        smr.BakeMesh(mesh, true);
                        m = toRoot * r.transform.localToWorldMatrix;
                    }
                    else continue;
                    if (!mesh) continue;
                    list.Add(new Part { mesh = mesh, m = m, mats = r.sharedMaterials });
                }
                if (list.Count == 0) return $"{id}\tERROR\tno meshes";

                int tris = 0;
                var bounds = new Bounds();
                bool any = false;
                foreach (var p in list)
                {
                    for (int s = 0; s < p.mesh.subMeshCount; s++) tris += (int)p.mesh.GetIndexCount(s) / 3;
                    foreach (var v in p.mesh.vertices)
                    {
                        var w = p.m.MultiplyPoint3x4(v);
                        if (!any) { bounds = new Bounds(w, Vector3.zero); any = true; } else bounds.Encapsulate(w);
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(outBase));
                WriteGlb(outBase + ".glb", list);
                Picture(go, outBase + ".png");
                var sz = bounds.size;
                return $"{id}\tOK\t{tris}\t{sz.x:0.###}\t{sz.y:0.###}\t{sz.z:0.###}\t{new FileInfo(outBase + ".glb").Length}";
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---------- picture (same look as the goal icons: from the front, a little above) ----------

        static void Picture(GameObject go, string path)
        {
            var oldLayers = new Dictionary<GameObject, int>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) { oldLayers[t.gameObject] = t.gameObject.layer; t.gameObject.layer = Layer; }
            Bounds b = default;
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(false))
            {
                if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) mf.sharedMesh = HoleGame.ModelLods.FullOf(mf.sharedMesh);
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            var camGo = new GameObject("ExportCamera");
            var lightGo = new GameObject("ExportLight");
            try
            {
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.cullingMask = 1 << Layer;
                lightGo.transform.rotation = Quaternion.Euler(50f, 150f, 0f);
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(1f, 1f, 1f, 1f);
                cam.orthographic = true;
                float radius = b.extents.magnitude;
                var rot = Quaternion.Euler(15f, HoleGame.IconRenderer.FrontYaw, 0f);
                var rt = RenderTexture.GetTemporary(Shot, Shot, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * (radius * 4f), rot);
                cam.orthographicSize = radius * 1.05f;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = radius * 8f;
                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(Shot, Shot, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Shot, Shot), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(lightGo);
                foreach (var kv in oldLayers) if (kv.Key) kv.Key.layer = kv.Value;
            }
        }

        // ---------- glb ----------

        static byte[] TexturePng(Texture t)
        {
            if (!t) return null;
            var p = AssetDatabase.GetAssetPath(t);
            if (!string.IsNullOrEmpty(p) && p.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return File.ReadAllBytes(p);
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return bytes;
        }

        static string F(float v) => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

        static void WriteGlb(string path, List<Part> parts)
        {
            var bin = new MemoryStream();
            var bw = new BinaryWriter(bin);
            var views = new List<string>();
            var accessors = new List<string>();
            var meshesJson = new List<string>();
            var matIndex = new Dictionary<Material, int>();
            var matsJson = new List<string>();
            var texJson = new List<string>();
            var imgJson = new List<string>();
            var texIndex = new Dictionary<Texture, int>();

            int AddView(byte[] data, int target)
            {
                while (bin.Length % 4 != 0) bw.Write((byte)0);
                long off = bin.Length;
                bw.Write(data);
                views.Add($"{{\"buffer\":0,\"byteOffset\":{off},\"byteLength\":{data.Length}" + (target > 0 ? $",\"target\":{target}" : "") + "}");
                return views.Count - 1;
            }
            int AddAccessor(int view, int compType, int count, string type, string extra = "")
            {
                accessors.Add($"{{\"bufferView\":{view},\"componentType\":{compType},\"count\":{count},\"type\":\"{type}\"{extra}}}");
                return accessors.Count - 1;
            }
            int MatFor(Material mat)
            {
                if (!mat) mat = null;
                if (mat != null && matIndex.TryGetValue(mat, out int mi)) return mi;
                Color c = Color.white;
                Texture t = null;
                if (mat)
                {
                    if (mat.HasProperty("_BaseColor")) c = mat.GetColor("_BaseColor");
                    else if (mat.HasProperty("_Color")) c = mat.GetColor("_Color");
                    if (mat.HasProperty("_BaseMap")) t = mat.GetTexture("_BaseMap");
                    if (!t && mat.HasProperty("_MainTex")) t = mat.GetTexture("_MainTex");
                }
                c = c.linear;
                string tex = "";
                if (t)
                {
                    if (!texIndex.TryGetValue(t, out int ti))
                    {
                        var png = TexturePng(t);
                        int v = AddView(png, 0);
                        imgJson.Add($"{{\"bufferView\":{v},\"mimeType\":\"image/png\"}}");
                        texJson.Add($"{{\"source\":{imgJson.Count - 1},\"sampler\":0}}");
                        ti = texJson.Count - 1;
                        texIndex[t] = ti;
                    }
                    tex = $",\"baseColorTexture\":{{\"index\":{ti}}}";
                }
                string name = mat ? mat.name.Replace("\"", "") : "default";
                matsJson.Add($"{{\"name\":\"{name}\",\"pbrMetallicRoughness\":{{\"baseColorFactor\":[{F(c.r)},{F(c.g)},{F(c.b)},{F(c.a)}],\"metallicFactor\":0,\"roughnessFactor\":0.9{tex}}}}}");
                int idx = matsJson.Count - 1;
                if (mat) matIndex[mat] = idx;
                return idx;
            }

            foreach (var p in parts)
            {
                var mesh = p.mesh;
                var verts = mesh.vertices;
                var norms = mesh.normals;
                var uvs = mesh.uv;
                var cols = mesh.colors;
                int n = verts.Length;
                var nm = p.m.inverse.transpose;
                // Unity is left-handed; glTF right-handed: x is mirrored and the triangle order reversed.
                var pos = new byte[n * 12];
                Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
                using (var w = new BinaryWriter(new MemoryStream(pos)))
                    for (int i = 0; i < n; i++)
                    {
                        var v = p.m.MultiplyPoint3x4(verts[i]);
                        v.x = -v.x;
                        min = Vector3.Min(min, v); max = Vector3.Max(max, v);
                        w.Write(v.x); w.Write(v.y); w.Write(v.z);
                    }
                int posAcc = AddAccessor(AddView(pos, 34962), 5126, n, "VEC3",
                    $",\"min\":[{F(min.x)},{F(min.y)},{F(min.z)}],\"max\":[{F(max.x)},{F(max.y)},{F(max.z)}]");
                string attrs = $"\"POSITION\":{posAcc}";
                if (norms != null && norms.Length == n)
                {
                    var nb = new byte[n * 12];
                    using (var w = new BinaryWriter(new MemoryStream(nb)))
                        for (int i = 0; i < n; i++)
                        {
                            var v = nm.MultiplyVector(norms[i]).normalized;
                            w.Write(-v.x); w.Write(v.y); w.Write(v.z);
                        }
                    attrs += $",\"NORMAL\":{AddAccessor(AddView(nb, 34962), 5126, n, "VEC3")}";
                }
                if (uvs != null && uvs.Length == n)
                {
                    var ub = new byte[n * 8];
                    using (var w = new BinaryWriter(new MemoryStream(ub)))
                        for (int i = 0; i < n; i++) { w.Write(uvs[i].x); w.Write(1f - uvs[i].y); }
                    attrs += $",\"TEXCOORD_0\":{AddAccessor(AddView(ub, 34962), 5126, n, "VEC2")}";
                }
                if (cols != null && cols.Length == n)
                {
                    var cb = new byte[n * 16];
                    using (var w = new BinaryWriter(new MemoryStream(cb)))
                        for (int i = 0; i < n; i++) { var c = cols[i].linear; w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
                    attrs += $",\"COLOR_0\":{AddAccessor(AddView(cb, 34962), 5126, n, "VEC4")}";
                }
                var prims = new List<string>();
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    var idx = mesh.GetTriangles(s);
                    if (idx.Length == 0) continue;
                    var ib = new byte[idx.Length * 4];
                    using (var w = new BinaryWriter(new MemoryStream(ib)))
                        for (int i = 0; i < idx.Length; i += 3) { w.Write((uint)idx[i]); w.Write((uint)idx[i + 2]); w.Write((uint)idx[i + 1]); }
                    int ia = AddAccessor(AddView(ib, 34963), 5125, idx.Length, "SCALAR");
                    var mat = p.mats != null && p.mats.Length > 0 ? p.mats[Mathf.Min(s, p.mats.Length - 1)] : null;
                    prims.Add($"{{\"attributes\":{{{attrs}}},\"indices\":{ia},\"material\":{MatFor(mat)}}}");
                }
                if (prims.Count > 0) meshesJson.Add($"{{\"name\":\"{mesh.name.Replace("\"", "")}\",\"primitives\":[{string.Join(",", prims)}]}}");
            }
            while (bin.Length % 4 != 0) bw.Write((byte)0);

            var nodes = new List<string>();
            for (int i = 0; i < meshesJson.Count; i++) nodes.Add($"{{\"mesh\":{i}}}");
            var nodeIdx = new List<string>();
            for (int i = 0; i < nodes.Count; i++) nodeIdx.Add(i.ToString());
            var json = new StringBuilder();
            json.Append("{\"asset\":{\"version\":\"2.0\",\"generator\":\"Black Hole: Eat All model export\"},");
            json.Append("\"scene\":0,\"scenes\":[{\"nodes\":[" + string.Join(",", nodeIdx) + "]}],");
            json.Append("\"nodes\":[" + string.Join(",", nodes) + "],");
            json.Append("\"meshes\":[" + string.Join(",", meshesJson) + "],");
            json.Append("\"materials\":[" + string.Join(",", matsJson) + "],");
            if (texJson.Count > 0)
            {
                json.Append("\"samplers\":[{\"magFilter\":9729,\"minFilter\":9987,\"wrapS\":10497,\"wrapT\":10497}],");
                json.Append("\"textures\":[" + string.Join(",", texJson) + "],");
                json.Append("\"images\":[" + string.Join(",", imgJson) + "],");
            }
            json.Append("\"accessors\":[" + string.Join(",", accessors) + "],");
            json.Append("\"bufferViews\":[" + string.Join(",", views) + "],");
            json.Append($"\"buffers\":[{{\"byteLength\":{bin.Length}}}]}}");
            var jb = Encoding.UTF8.GetBytes(json.ToString());
            int jpad = (4 - jb.Length % 4) % 4;
            var binBytes = bin.ToArray();
            using (var f = new BinaryWriter(File.Create(path)))
            {
                int total = 12 + 8 + jb.Length + jpad + 8 + binBytes.Length;
                f.Write(0x46546C67u); f.Write(2u); f.Write((uint)total);
                f.Write((uint)(jb.Length + jpad)); f.Write(0x4E4F534Au);
                f.Write(jb); for (int i = 0; i < jpad; i++) f.Write((byte)0x20);
                f.Write((uint)binBytes.Length); f.Write(0x004E4942u);
                f.Write(binBytes);
            }
        }
    }
}
