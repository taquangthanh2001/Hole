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
    /// The modeller's remade ground of each map (Assets/ThemeFix/mapNN.fbx + mapNN.png, made at the size the map had
    /// before grow_scale_map.py) becomes the mesh of the map's ground prefab background_no_wall_NN. The scenes are
    /// not touched: the mesh is written in the prefab's own frame so that, under each scene's ground transform, it
    /// lands where the land (GroundStrip) is. K and Yaw were fitted against the strips (overlap 92-98%) and the
    /// zone colours of the old ground. The walking surface is put at y 0; faces looking down are dropped.
    /// </summary>
    public static class GroundSwap
    {
        struct Map { public string Id, Art, Scene; public float K, Yaw; }

        static readonly Map[] Maps =
        {
            new Map { Id = "02", Art = "map02_beach_resort", Scene = "L_Map2_A", K = 1.355f, Yaw = 180f },
            new Map { Id = "05", Art = "map05_vuon_thu", Scene = "L_Map5_A", K = 1.365f, Yaw = 252f },
            new Map { Id = "08", Art = "map08_thi_tran_mua_dong", Scene = "L_Map8_A", K = 1.405f, Yaw = 180f },
            new Map { Id = "09", Art = "map09_lau_dai_co_tich", Scene = "L_Map9_A", K = 1.305f, Yaw = 0f },
            new Map { Id = "10", Art = "map10_cong_vien_giai_tri", Scene = "L_Map10_A", K = 1.47f, Yaw = 180f },
        };

        [MenuItem("Tools/Hole Dev/Theme Fix/Swap Ground Models (mapNN.fbx)")]
        static void SwapAll()
        {
            var log = new StringBuilder();
            foreach (var m in Maps)
            {
                try { Swap(m, log); }
                catch (System.Exception e) { log.AppendLine($"{m.Id}: FAILED {e.Message}"); }
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/ground_swap.txt", log.ToString());
            Debug.Log("[GroundSwap]\n" + log);
        }

        static void Swap(Map m, StringBuilder log)
        {
            string fbx = $"Assets/ThemeFix/map{m.Id}.fbx";
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            if (!imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var mf = go.GetComponentInChildren<MeshFilter>();
            var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
            var src = mf.sharedMesh;
            var toRoot = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;

            var dir = $"Assets/Art/{m.Art}/Built/background_no_wall_{m.Id}";
            var prefabPath = $"{dir}/background_no_wall_{m.Id}.prefab";
            var child = SceneGroundMatrix(m.Scene, out var sceneNote);

            var sv = src.vertices; var sn = src.normals; var suv = src.uv;
            var u = sv.Select(p => toRoot.MultiplyPoint3x4(p)).ToArray();
            var ub = new Bounds(u[0], Vector3.zero); foreach (var p in u) ub.Encapsulate(p);
            // Unity centres the mesh on its pivot: put it back where the file has it (the fit was made in the
            // file's frame, x mirrored as Unity reads it).
            var raw = RawVertices(fbx);
            var rb = new Bounds(raw[0], Vector3.zero); foreach (var p in raw) rb.Encapsulate(p);
            var shift = rb.center - ub.center;
            for (int i = 0; i < u.Length; i++) u[i] += shift;
            float dMir = MeanNearest(u, raw), dRaw = MeanNearest(u, raw.Select(p => new Vector3(-p.x, p.y, p.z)).ToArray());
            ub = new Bounds(u[0], Vector3.zero); foreach (var p in u) ub.Encapsulate(p);

            var rot = Quaternion.Euler(0f, m.Yaw, 0f);
            var w = u.Select(p => rot * (p * m.K)).ToArray();
            float top = w.Max(p => p.y);
            int flattened = 0;
            for (int i = 0; i < w.Length; i++)
            {
                // Map 2's islands are a few centimetres apart in height: one walking surface for all.
                if (w[i].y > top - .5f && w[i].y < top - 1e-4f) flattened++;
                if (w[i].y > top - .5f) w[i].y = top;
                w[i].y -= top;
            }
            var wb = new Bounds(w[0], Vector3.zero); foreach (var p in w) wb.Encapsulate(p);

            var toLocal = child.inverse;
            var nrmW = sn.Select(n => (rot * toRoot.MultiplyVector(n)).normalized).ToArray();
            var verts = w.Select(p => toLocal.MultiplyPoint3x4(p)).ToArray();
            var norms = nrmW.Select(n => toLocal.MultiplyVector(n).normalized).ToArray();

            bool textured = File.Exists($"Assets/ThemeFix/map{m.Id}.png");
            var uvs = new Vector2[verts.Length];
            var colors = new List<Color>();
            var tris = new List<int>();
            int dropped = 0, flipped = 0, surfUp = 0, surfDown = 0, nUp = 0, nDown = 0;
            // Vertices are shared between submeshes only in theory; copy per submesh for the palette case.
            var outV = new List<Vector3>(); var outN = new List<Vector3>(); var outUV = new List<Vector2>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s);
                var srcMat = mats[Mathf.Min(s, mats.Length - 1)];
                var col = srcMat ? (srcMat.HasProperty("_BaseColor") ? srcMat.GetColor("_BaseColor") : srcMat.color) : Color.white;
                col = new Color(Mathf.Clamp01(col.r), Mathf.Clamp01(col.g), Mathf.Clamp01(col.b), 1f);
                colors.Add(col);
                log.Append($"[sub{s} {(srcMat ? srcMat.name : "-")} {ColorUtility.ToHtmlStringRGB(col)} tris {t.Length / 3} y {t.Average(i => u[i].y):F2} top at {string.Join(";", Enumerable.Range(0, t.Length / 3).Where(q => w[t[q * 3]].y > -1e-3f && w[t[q * 3 + 1]].y > -1e-3f && w[t[q * 3 + 2]].y > -1e-3f).Select(q => (w[t[q * 3]] + w[t[q * 3 + 1]] + w[t[q * 3 + 2]]) / 3f).GroupBy(c => Mathf.RoundToInt(c.z / 60f)).Select(g => $"z~{g.Key * 60}:{g.Count()}"))}] ");
                var map = new Dictionary<int, int>();
                for (int k = 0; k < t.Length; k += 3)
                {
                    var a = w[t[k]]; var b = w[t[k + 1]]; var c = w[t[k + 2]];
                    // Unity draws the side Cross(b - a, c - a) points to.
                    var front = Vector3.Cross(b - a, c - a).normalized;
                    // The walking surface always looks up; other faces look the way the file's normals say.
                    bool surface = Mathf.Abs(a.y) < 1e-3f && Mathf.Abs(b.y) < 1e-3f && Mathf.Abs(c.y) < 1e-3f;
                    var want = surface ? Vector3.up : (nrmW[t[k]] + nrmW[t[k + 1]] + nrmW[t[k + 2]]).normalized;
                    if (want.y < -.9f) { dropped++; continue; }
                    bool swap = Vector3.Dot(front, want) < 0f;
                    if (swap) flipped++;
                    if (surface) { if (front.y > 0f) surfUp++; else surfDown++; if (nrmW[t[k]].y > 0f) nUp++; else nDown++; }
                    for (int j = 0; j < 3; j++)
                    {
                        int vi = t[k + (swap ? 2 - j : j)];
                        if (!map.TryGetValue(vi, out int o))
                        {
                            o = outV.Count; map[vi] = o;
                            outV.Add(verts[vi]);
                            // A flat face's normal (the surface's may come down from the file): up.
                            outN.Add(surface && Mathf.Abs(nrmW[vi].y) > .9f ? toLocal.MultiplyVector(Vector3.up).normalized : norms[vi]);
                            outUV.Add(textured ? suv[vi] : new Vector2((s + .5f) / src.subMeshCount, .5f));
                        }
                        tris.Add(o);
                    }
                }
            }

            var mesh = new Mesh { name = $"background_no_wall_{m.Id}_mesh_swap" };
            if (outV.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(outV); mesh.SetNormals(outN); mesh.SetUVs(0, outUV); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var meshPath = $"{dir}/background_no_wall_{m.Id}_mesh_swap.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            // A mesh re-created at an old path loads as nothing until it is imported again.
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(meshPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

            // Own texture and material: the old ground material ("Hole/Ground Surfaces") draws the old map's zones
            // from distance maps and ignores any picture, and the old files stay as they were.
            var texPath = $"{dir}/background_no_wall_{m.Id}_swap_albedo.png";
            if (textured)
            {
                File.Copy($"Assets/ThemeFix/map{m.Id}.png", texPath, true);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                // The modeller's picture is 4267 px: kept as sharp as it is (the nearest size, 4096).
                ti.maxTextureSize = 4096;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            else
            {
                const int cell = 16;
                var tex = new Texture2D(colors.Count * cell, cell, TextureFormat.RGBA32, false);
                for (int x = 0; x < tex.width; x++) for (int y = 0; y < cell; y++) tex.SetPixel(x, y, colors[x / cell]);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            var matPath = $"{dir}/background_no_wall_{m.Id}_swap.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Hole/Master Shader")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.EnableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            var pf = PrefabUtility.LoadPrefabContents(prefabPath);
            pf.GetComponentInChildren<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            pf.GetComponentInChildren<MeshRenderer>().sharedMaterial = mat;
            PrefabUtility.SaveAsPrefabAsset(pf, prefabPath);
            PrefabUtility.UnloadPrefabContents(pf);
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

            log.AppendLine($"{m.Id}: fbx bounds {ub.min:F1}..{ub.max:F1}, world {wb.min:F1}..{wb.max:F1}, " +
                           $"{outV.Count} verts {tris.Count / 3} tris, {dropped} downward dropped, {flipped} turned to face out (surface tris winding up {surfUp} down {surfDown}, normals up {nUp} down {nDown}), {flattened} raised to the surface, " +
                           (textured ? "texture map" + m.Id + ".png" : "palette " + string.Join(" ", colors.Select(c => ColorUtility.ToHtmlStringRGB(c)))) +
                           $", shift {shift:F2}, match mirrored {dMir:F3} m / unmirrored {dRaw:F3} m, {sceneNote}");
        }

        /// <summary>The file's vertices in metres, x mirrored the way Unity reads a Y-up FBX.</summary>
        static Vector3[] RawVertices(string fbx)
        {
            var text = File.ReadAllText(fbx);
            var m = System.Text.RegularExpressions.Regex.Match(text, @"Vertices: \*\d+ \{\s*a: ([^}]*)\}");
            var v = m.Groups[1].Value.Split(',').Select(x => float.Parse(x.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var r = new Vector3[v.Length / 3];
            for (int i = 0; i < r.Length; i++) r[i] = new Vector3(-v[i * 3], v[i * 3 + 1], v[i * 3 + 2]) / 100f;
            return r;
        }

        static float MeanNearest(Vector3[] a, Vector3[] b) =>
            a.Average(p => b.Min(q => (p - q).sqrMagnitude) is float d ? Mathf.Sqrt(d) : 0f);

        [MenuItem("Tools/Hole Dev/Theme Fix/Ground Check")]
        static void Check()
        {
            var log = new StringBuilder();
            foreach (var m in Maps)
            {
                var path = $"Assets/_Game/Levels/Generated/{m.Scene}.unity";
                var already = EditorSceneManager.GetSceneByPath(path);
                bool opened = !(already.IsValid() && already.isLoaded);
                var scene = opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : already;
                foreach (var r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).Where(r => r.name.StartsWith("background_no_wall")))
                {
                    var f = r.GetComponent<MeshFilter>();
                    log.AppendLine($"{m.Scene} {r.name} enabled {r.enabled} active {r.gameObject.activeInHierarchy} layer {r.gameObject.layer} mesh {(f.sharedMesh ? f.sharedMesh.name + " v" + f.sharedMesh.vertexCount + " sub" + f.sharedMesh.subMeshCount : "NONE")} bounds {r.bounds} mat {(r.sharedMaterial ? r.sharedMaterial.name + " tex " + (r.sharedMaterial.mainTexture ? r.sharedMaterial.mainTexture.name + " " + r.sharedMaterial.mainTexture.width + "x" + r.sharedMaterial.mainTexture.height : "none") : "NONE")}");
                }
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
            File.WriteAllText("Temp/ground_check.txt", log.ToString());
        }

        /// <summary>The world matrix of the ground model's mesh object in the scene (scale, yaw 180, surface offset).</summary>
        static Matrix4x4 SceneGroundMatrix(string sceneName, out string note)
        {
            var path = $"Assets/_Game/Levels/Generated/{sceneName}.unity";
            var already = EditorSceneManager.GetSceneByPath(path);
            bool opened = !(already.IsValid() && already.isLoaded);
            var scene = opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : already;
            try
            {
                var t = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .First(x => x.name == "GroundModel" && x.parent && x.parent.name == "Arena");
                var mf = t.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.StartsWith("background_no_wall"));
                var root = mf.transform.parent && mf.transform.parent != t ? mf.transform.parent : mf.transform;
                note = $"scene {sceneName}: scale {root.localScale.x:F3} yaw {root.eulerAngles.y:F0} y {root.position.y:F3}";
                return mf.transform.localToWorldMatrix;
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
