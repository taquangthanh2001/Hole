using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// The finale train's track (asked 2026-12-03): a ballast bed, sleepers and two steel rails all along the train's loop,
    /// built as meshes under the FinaleTrain (Ground layer, so the holes cut through it like through the road; no
    /// collider, never food). The cars ride on the rails' top (FinaleTrain.RideHeight). Sizes are for the train at Scale 2.
    /// </summary>
    public static class FinaleRails
    {
        const string Dir = "Assets/Art/map10_cong_vien_giai_tri/Built/toy_train_10";
        const float Bed = 3.6f, BedH = .04f;                    // ballast: width, height
        const float SleeperLen = 3.0f, SleeperW = .42f, SleeperH = .10f, SleeperStep = 1.25f;
        const float Gauge = 2.1f, RailW = .16f, RailH = .14f;   // rail centres 2.1 m apart (the wheels at Scale 2)
        const float Chunk = 60f;                                 // one mesh per 60 m, so the camera skips what it cannot see
        public const float Top = SleeperH + RailH;

        static readonly Color Ballast = new Color32(0x8C, 0x82, 0x76, 255), Wood = new Color32(0x7A, 0x4E, 0x2C, 255),
            Steel = new Color32(0xC3, 0xC9, 0xD2, 255), SteelSide = new Color32(0x6E, 0x74, 0x80, 255);

        [MenuItem("Tools/Hole Dev/Finale Train/Build Rails In Open Scene")]
        static void BuildInOpenScene()
        {
            var train = Object.FindObjectsByType<FinaleTrain>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (!train) { Debug.LogWarning("[Rails] no FinaleTrain in the open scene"); return; }
            Build(train);
            EditorSceneManager.MarkSceneDirty(train.gameObject.scene);
            EditorSceneManager.SaveScene(train.gameObject.scene);
        }

        [System.Serializable] class Route { public float[] x, z; public float speed; }
        [System.Serializable] class Level { public Route finaleTrain; }

        /// <summary>The train's loop from the layout json (finaleTrain), then the track along it, in the open scene.</summary>
        [MenuItem("Tools/Hole Dev/Finale Train/Loop From Json + Rails (open scene)")]
        static void LoopFromJson()
        {
            var train = Object.FindObjectsByType<FinaleTrain>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            var file = train ? WallDump.JsonFor(train.gameObject.scene.name) : null;
            var r = file != null ? JsonUtility.FromJson<Level>(File.ReadAllText(file)).finaleTrain : null;
            if (r == null || r.x == null || r.x.Length < 3) { Debug.LogWarning("[Rails] no train or no finaleTrain in the layout json"); return; }
            Undo.RecordObject(train, "Train loop from json");
            train.Points = Enumerable.Range(0, r.x.Length).Select(i => new Vector3(r.x[i], 0f, r.z[i])).ToList();
            if (r.speed > 0f) train.Speed = r.speed;
            BuildInOpenScene();
        }

        /// <summary>(Re)builds the track under the train from its loop.</summary>
        public static void Build(FinaleTrain train)
        {
            var old = train.transform.Find("Rails");
            if (old) Object.DestroyImmediate(old.gameObject);
            if (train.Points.Count < 3) return;
            var scene = train.gameObject.scene.name;

            // The loop every 0.5 m, its corners rounded (the points are 2 m apart).
            var pts = Resample(train.Points, .5f);
            int n = pts.Count;
            var dir = new Vector3[n];
            for (int i = 0; i < n; i++) { var d = pts[(i + 1) % n] - pts[(i - 1 + n) % n]; d.y = 0f; dir[i] = d.normalized; }
            float total = n * .5f;

            var mat = Palette();
            var root = new GameObject("Rails").transform;
            root.SetParent(train.transform, false);
            root.gameObject.layer = GameLayers.Ground;

            int chunks = Mathf.Max(1, Mathf.RoundToInt(total / Chunk));
            // A whole number of sleeper steps round the loop, so the first and the last do not meet where it closes.
            float step = total / Mathf.Max(1, Mathf.RoundToInt(total / SleeperStep));
            for (int c = 0; c < chunks; c++)
            {
                int i0 = c * n / chunks, i1 = (c + 1) * n / chunks;
                var m = new MeshBuild();
                // Ballast bed and rails: strips swept along the loop (one step past the chunk's end to close the gap).
                Sweep(m, pts, dir, i0, i1, 0f, Bed, 0f, BedH, Ballast, Ballast);
                foreach (float side in new[] { -Gauge / 2f, Gauge / 2f })
                    Sweep(m, pts, dir, i0, i1, side, RailW, SleeperH, Top, Steel, SteelSide);
                // Sleepers across the track.
                for (int q = Mathf.CeilToInt(i0 * .5f / step - 1e-3f); q * step < i1 * .5f - 1e-3f; q++)
                {
                    // Between two samples, so each sleeper sits exactly at its place along the loop.
                    float f = q * step / .5f; int k = Mathf.FloorToInt(f) % n, k2 = (k + 1) % n;
                    var at = Vector3.Lerp(pts[k], pts[k2], f - Mathf.Floor(f));
                    m.Box(at, (dir[k] + dir[k2]).normalized, SleeperLen, SleeperW, BedH * .5f, SleeperH, Wood);
                }
                var mesh = m.ToMesh($"rails_{scene}_{c:00}");
                var path = $"{Dir}/rails/{mesh.name}.asset";
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing) { existing.Clear(); EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
                else AssetDatabase.CreateAsset(mesh, path);

                var go = new GameObject(mesh.name);
                go.transform.SetParent(root, false);
                go.layer = GameLayers.Ground;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            // Any meshes left from a longer loop.
            for (int c = chunks; ; c++)
            {
                var p = $"{Dir}/rails/rails_{scene}_{c:00}.asset";
                if (!AssetDatabase.LoadAssetAtPath<Mesh>(p)) break;
                AssetDatabase.DeleteAsset(p);
            }
            AssetDatabase.SaveAssets();
            train.RideHeight = Top;
            EditorUtility.SetDirty(train);
            Debug.Log($"[Rails] {scene}: {total:F0} m of track in {chunks} pieces, cars ride {Top:F2} m up");
        }

        static List<Vector3> Resample(List<Vector3> loop, float step)
        {
            int n = loop.Count;
            var cum = new float[n + 1];
            for (int i = 0; i < n; i++) { var d = loop[(i + 1) % n] - loop[i]; d.y = 0f; cum[i + 1] = cum[i] + d.magnitude; }
            var raw = new List<Vector3>();
            int seg = 0;
            for (float s = 0f; s < cum[n]; s += step)
            {
                while (cum[seg + 1] < s) seg++;
                var a = loop[seg]; var b = loop[(seg + 1) % n];
                var p = Vector3.Lerp(a, b, (s - cum[seg]) / Mathf.Max(1e-4f, cum[seg + 1] - cum[seg])); p.y = 0f;
                raw.Add(p);
            }
            // Rounded a little (a moving average over 2.5 m), the same way round the whole loop.
            int m = raw.Count, h = 2;
            var smooth = new List<Vector3>(m);
            for (int i = 0; i < m; i++)
            {
                var acc = Vector3.zero;
                for (int k = -h; k <= h; k++) acc += raw[(i + k + m) % m];
                smooth.Add(acc / (2 * h + 1));
            }
            return smooth;
        }

        /// <summary>A strip of the given width and heights along the loop, at side metres right of its middle.</summary>
        static void Sweep(MeshBuild m, List<Vector3> pts, Vector3[] dir, int i0, int i1, float side, float width, float y0, float y1,
            Color top, Color sides)
        {
            int n = pts.Count;
            for (int i = i0; i < i1; i++)
            {
                int j = (i + 1) % n;
                Vector3 R(int k) => Vector3.Cross(Vector3.up, dir[k]).normalized;
                Vector3 P(int k, float across, float y) => pts[k] + R(k) * (side + across) + Vector3.up * y;
                float w = width / 2f;
                m.Quad(P(i, -w, y1), P(j, -w, y1), P(j, w, y1), P(i, w, y1), top);          // top
                m.Quad(P(i, w, y0), P(i, w, y1), P(j, w, y1), P(j, w, y0), sides);          // right side
                m.Quad(P(j, -w, y0), P(j, -w, y1), P(i, -w, y1), P(i, -w, y0), sides);       // left side
            }
        }

        /// <summary>Wood, steel and ballast as cells of one small texture on the train's shader.</summary>
        static Material Palette()
        {
            var matPath = $"{Dir}/rails_10.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat) return mat;
            var texPath = $"{Dir}/rails_10_albedo.png";
            var cols = new[] { Ballast, Wood, Steel, SteelSide };
            var t = new Texture2D(cols.Length * 16, 16, TextureFormat.RGBA32, false);
            for (int x = 0; x < t.width; x++) for (int y = 0; y < 16; y++) t.SetPixel(x, y, cols[x / 16]);
            t.Apply();
            File.WriteAllBytes(texPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.npotScale = TextureImporterNPOTScale.None; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
            var train = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/toy_train_10.mat");
            mat = train ? new Material(train) : new Material(Shader.Find("Hole/Master Shader"));
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.EnableKeyword("_MS_USE_TEXTURE");
            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }

        static float U(Color c)
        {
            int i = c == Ballast ? 0 : c == Wood ? 1 : c == Steel ? 2 : 3;
            return (i + .5f) / 4f;
        }

        class MeshBuild
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector3> nrm = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
            {
                var nn = Vector3.Cross(b - a, d - a).normalized;
                if (nn.sqrMagnitude < .5f) nn = Vector3.Cross(c - b, a - b).normalized;
                int k = v.Count;
                v.AddRange(new[] { a, b, c, d });
                for (int i = 0; i < 4; i++) { nrm.Add(nn); uv.Add(new Vector2(U(col), .5f)); }
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }

            /// <summary>A box lying across the direction: length across, width along, from y0 to y1.</summary>
            public void Box(Vector3 at, Vector3 along, float length, float width, float y0, float y1, Color col)
            {
                var r = Vector3.Cross(Vector3.up, along).normalized * (length / 2f);
                var f = along.normalized * (width / 2f);
                Vector3 P(float sr, float sf, float y) => at + r * sr + f * sf + Vector3.up * y;
                Quad(P(-1, -1, y1), P(-1, 1, y1), P(1, 1, y1), P(1, -1, y1), col);    // top
                Quad(P(-1, 1, y0), P(1, 1, y0), P(1, 1, y1), P(-1, 1, y1), col);      // front
                Quad(P(1, -1, y0), P(-1, -1, y0), P(-1, -1, y1), P(1, -1, y1), col);  // back
                Quad(P(1, 1, y0), P(1, -1, y0), P(1, -1, y1), P(1, 1, y1), col);      // right end
                Quad(P(-1, -1, y0), P(-1, 1, y0), P(-1, 1, y1), P(-1, -1, y1), col);  // left end
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(nrm); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
