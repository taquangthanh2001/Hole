using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Gives the Hole/Water shader its shoreline: a small distance-to-land texture built from the map's ground
    /// grid at load time (no depth texture needed). The shader draws shallow colour, a foam rim and waves
    /// rolling in from it. Maps with a sea also get a quay wall along every coast, so the flat ground tiles
    /// do not end in a paper-thin edge (the ripped maps used boundary walls there, which the Neon swap removes).
    /// On top of the quay stands a railing of edible sea wall segments (GameArt.SeaWallMesh): eat one and the way
    /// out to sea is open.
    /// </summary>
    public static class WaterShore
    {
        /// <summary>Metres from land at which the water counts as fully deep.</summary>
        public const float Range = 12f;
        const int Padding = 16;

        static readonly int s_tex = Shader.PropertyToID("_ShoreTex");
        static readonly int s_rect = Shader.PropertyToID("_ShoreRect");
        static readonly int s_enabled = Shader.PropertyToID("_ShoreEnabled");
        static Texture2D s_texture;
        // Distance field kept for gameplay queries (wake, "got lost" guide): cells, padded grid.
        static float[] s_dist;
        static int s_w, s_h;
        static Vector2 s_min;

        /// <summary>True while the loaded map has a sea around its land.</summary>
        public static bool Sea { get; private set; }

        public static void Apply(MapRuntime map)
        {
            Clear();
            if (map == null || map.LandCells == null) return;
            bool sea = HasSea(map);
            Sea = sea;
            if (sea) RaiseDeepSea(map, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"[WaterShore] {map.LandWidth}x{map.LandHeight} land cells, sea={sea}");
            // Generated levels with their own ground model have their own edge (edible brick wall): no quay.
            var groundModel = map.Arena ? map.Arena.Find("GroundModel") : null;
            bool ownEdge = groundModel && groundModel.childCount > 1;
            if (sea && !ownEdge) BuildQuay(map);

            int lw = map.LandWidth, lh = map.LandHeight;
            int w = lw + Padding * 2, h = lh + Padding * 2;
            float cell = MapRuntime.LandCellSize;
            const float Far = 1e6f;

            // Two-pass chamfer distance (in cells) from every water cell to the nearest land cell.
            var dist = new float[w * h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int gx = x - Padding, gz = z - Padding;
                    bool land = gx >= 0 && gz >= 0 && gx < lw && gz < lh && map.LandCells[gz * lw + gx];
                    dist[z * w + x] = land ? 0f : Far;
                }
            const float D = 1f, Diag = 1.4142f;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    float v = dist[i];
                    if (x > 0) v = Mathf.Min(v, dist[i - 1] + D);
                    if (z > 0)
                    {
                        v = Mathf.Min(v, dist[i - w] + D);
                        if (x > 0) v = Mathf.Min(v, dist[i - w - 1] + Diag);
                        if (x < w - 1) v = Mathf.Min(v, dist[i - w + 1] + Diag);
                    }
                    dist[i] = v;
                }
            for (int z = h - 1; z >= 0; z--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = z * w + x;
                    float v = dist[i];
                    if (x < w - 1) v = Mathf.Min(v, dist[i + 1] + D);
                    if (z < h - 1)
                    {
                        v = Mathf.Min(v, dist[i + w] + D);
                        if (x < w - 1) v = Mathf.Min(v, dist[i + w + 1] + Diag);
                        if (x > 0) v = Mathf.Min(v, dist[i + w - 1] + Diag);
                    }
                    dist[i] = v;
                }

            var format = SystemInfo.SupportsTextureFormat(TextureFormat.R8) ? TextureFormat.R8 : TextureFormat.RGBA32;
            s_texture = new Texture2D(w, h, format, false, true) { name = "ShoreDistance", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                // Land cells sit half a cell inside the coast: shift so the value reaches 0 at the cell edge.
                float metres = Mathf.Max(0f, dist[i] - 0.5f) * cell;
                byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(metres / Range) * 255f);
                px[i] = new Color32(b, b, b, 255);
            }
            s_texture.SetPixels32(px);
            s_texture.Apply(false, true);

            var min = map.LandMin - new Vector2(Padding * cell, Padding * cell);
            s_dist = dist;
            s_w = w;
            s_h = h;
            s_min = min;
            Shader.SetGlobalTexture(s_tex, s_texture);
            Shader.SetGlobalVector(s_rect, new Vector4(min.x, min.y, 1f / (w * cell), 1f / (h * cell)));
            Shader.SetGlobalFloat(s_enabled, 1f);
        }

        /// <summary>Metres from p to the nearest land (0 on land). Past the shore grid it adds the straight distance to the grid.</summary>
        public static float DistanceToLand(Vector3 p)
        {
            if (s_dist == null) return 0f;
            Grid(p, out float gx, out float gz, out float cx, out float cz);
            float outside = new Vector2(gx - cx, gz - cz).magnitude;
            return Mathf.Max(0f, Sample(cx, cz) - 0.5f + outside) * MapRuntime.LandCellSize;
        }

        /// <summary>Flat unit direction from p towards the nearest coast (down the distance field).</summary>
        public static Vector3 DirectionToLand(Vector3 p)
        {
            if (s_dist == null) return Vector3.zero;
            Grid(p, out float gx, out float gz, out float cx, out float cz);
            Vector2 d;
            if ((gx - cx) * (gx - cx) + (gz - cz) * (gz - cz) > 0.01f) d = new Vector2(cx - gx, cz - gz);
            else
            {
                // A few cells apart: the chamfer field is blocky up close.
                const float k = 2.5f;
                d = -new Vector2(Sample(cx + k, cz) - Sample(cx - k, cz), Sample(cx, cz + k) - Sample(cx, cz - k));
            }
            return d.sqrMagnitude < 1e-6f ? Vector3.zero : new Vector3(d.x, 0f, d.y).normalized;
        }

        static void Grid(Vector3 p, out float gx, out float gz, out float cx, out float cz)
        {
            float cell = MapRuntime.LandCellSize;
            gx = (p.x - s_min.x) / cell - 0.5f;
            gz = (p.z - s_min.y) / cell - 0.5f;
            cx = Mathf.Clamp(gx, 0f, s_w - 1);
            cz = Mathf.Clamp(gz, 0f, s_h - 1);
        }

        static float Sample(float x, float z)
        {
            x = Mathf.Clamp(x, 0f, s_w - 1);
            z = Mathf.Clamp(z, 0f, s_h - 1);
            int x0 = Mathf.Min((int)x, s_w - 2), z0 = Mathf.Min((int)z, s_h - 2);
            if (x0 < 0 || z0 < 0) return s_dist[0];
            float fx = x - x0, fz = z - z0;
            int i = z0 * s_w + x0;
            float a = Mathf.Lerp(s_dist[i], s_dist[i + 1], fx), b = Mathf.Lerp(s_dist[i + s_w], s_dist[i + s_w + 1], fx);
            return Mathf.Lerp(a, b, fz);
        }

        // ------------------------------------------------------------------ quay wall

        /// <summary>The quay: Neon plinth lavender, one colour from the kerb top down (a pale lip read as a white stripe under the sea wall).</summary>
        public static Color QuayBody = new Color(0.66f, 0.58f, 0.9f);
        /// <summary>The quay rises a little above the ground (a kerb), so the coast reads as a solid edge even
        /// where the sea is only 0.3 m under the ground.</summary>
        const float Rise = 0.3f, QuayDepth = 4f;
        /// <summary>The edible railing along the coast. Off: a map on the sea reads as an open island.</summary>
        public static bool SeaWallRailing = false;
        /// <summary>The sea sits just under the ground on every map; further down, a gap opens under the quay.</summary>
        const float SeaBelowGround = 0.2f, DeepestSea = 1f;

        static void RaiseDeepSea(MapRuntime map, UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.sharedMaterial || r.sharedMaterial.shader.name != "Hole/Water") continue;
                    var t = r.transform;
                    // Generated levels set their sea under an uneven ground model on purpose.
                    if (t.parent && t.parent.name == "GroundModel") continue;
                    float y = r.bounds.center.y;
                    if (y < map.GroundY - DeepestSea) t.position += Vector3.up * (map.GroundY - SeaBelowGround - y);
                }
        }
        static Material s_body;

        static bool HasSea(MapRuntime map)
        {
            if (!map.Arena) return false;
            foreach (var root in map.Arena.gameObject.scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial && r.sharedMaterial.shader.name == "Hole/Water") return true;
            return false;
        }

        /// <summary>
        /// One mesh of vertical walls on every land cell side that faces water, merged into runs along each row
        /// and column, from the kerb top down below the waterline. It sits on the
        /// Ground layer so holes cut through it like through the ground.
        /// </summary>
        static void BuildQuay(MapRuntime map)
        {
            int lw = map.LandWidth, lh = map.LandHeight;
            float cell = MapRuntime.LandCellSize;
            var land = map.LandCells;
            bool Land(int x, int z) => x >= 0 && z >= 0 && x < lw && z < lh && land[z * lw + x];
            float top = map.GroundY + Rise, bottom = map.GroundY - QuayDepth;
            var origin = map.LandMin;

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            var runs = new List<(Vector3 P0, Vector3 P1, Vector3 N)>();
            // p0 -> p1 runs left to right as seen from the water (outside), normal points out to the water.
            void Wall(Vector3 p0, Vector3 p1, Vector3 n)
            {
                runs.Add((p0, p1, n));
                Band(p0, p1, n, top, bottom);
                // Kerb top and its land-side face, half a metre wide.
                var inward = -n * 0.5f;
                Cap(p0, p1, inward, top);
                Band(p1 + inward, p0 + inward, -n, top, map.GroundY);
            }
            void Cap(Vector3 p0, Vector3 p1, Vector3 inward, float y)
            {
                int i = verts.Count;
                verts.Add(new Vector3(p0.x, y, p0.z)); verts.Add(new Vector3((p0 + inward).x, y, (p0 + inward).z));
                verts.Add(new Vector3((p1 + inward).x, y, (p1 + inward).z)); verts.Add(new Vector3(p1.x, y, p1.z));
                for (int k = 0; k < 4; k++) normals.Add(Vector3.up);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            void Band(Vector3 p0, Vector3 p1, Vector3 n, float y0, float y1)
            {
                int i = verts.Count;
                verts.Add(new Vector3(p0.x, y1, p0.z)); verts.Add(new Vector3(p0.x, y0, p0.z));
                verts.Add(new Vector3(p1.x, y0, p1.z)); verts.Add(new Vector3(p1.x, y1, p1.z));
                for (int k = 0; k < 4; k++) normals.Add(n);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            Vector3 P(float gx, float gz) => new Vector3(origin.x + gx * cell, 0f, origin.y + gz * cell);

            // Rows: south (-Z) and north (+Z) faces.
            for (int z = 0; z < lh; z++)
            {
                int runS = -1, runN = -1;
                for (int x = 0; x <= lw; x++)
                {
                    bool s = x < lw && Land(x, z) && !Land(x, z - 1);
                    bool n = x < lw && Land(x, z) && !Land(x, z + 1);
                    if (s && runS < 0) runS = x;
                    if (!s && runS >= 0) { Wall(P(runS, z), P(x, z), Vector3.back); runS = -1; }
                    if (n && runN < 0) runN = x;
                    if (!n && runN >= 0) { Wall(P(x, z + 1), P(runN, z + 1), Vector3.forward); runN = -1; }
                }
            }
            // Columns: west (-X) and east (+X) faces.
            for (int x = 0; x < lw; x++)
            {
                int runW = -1, runE = -1;
                for (int z = 0; z <= lh; z++)
                {
                    bool w = z < lh && Land(x, z) && !Land(x - 1, z);
                    bool e = z < lh && Land(x, z) && !Land(x + 1, z);
                    if (w && runW < 0) runW = z;
                    if (!w && runW >= 0) { Wall(P(x, z), P(x, runW), Vector3.left); runW = -1; }
                    if (e && runE < 0) runE = z;
                    if (!e && runE >= 0) { Wall(P(x + 1, runE), P(x + 1, z), Vector3.right); runE = -1; }
                }
            }
            if (verts.Count == 0) return;

            var mesh = new Mesh { name = "Quay", indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject("Quay");
            // World-space vertices: a scene root, not a child of a possibly transformed Arena (unloads with the map).
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, map.Arena.gameObject.scene);
            go.layer = GameLayers.Ground;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Hole/Master Shader");
            if (!s_body) s_body = new Material(shader) { name = "QuayBody" };
            s_body.SetColor("_Color", QuayBody);
            mr.sharedMaterial = s_body;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Debug.Log($"[WaterShore] quay wall: {verts.Count / 12} segments");
            if (SeaWallRailing) BuildSeaWall(map, runs, top);
        }

        /// <summary>Sea wall segments shorter than this are not placed (1 m steps of a diagonal coast).</summary>
        const float MinSeaWallRun = 1.5f;

        /// <summary>
        /// Edible railing segments along every straight coast run, standing on the quay kerb. Each run gets whole
        /// segments, stretched a little so they meet end to end; at a corner the two runs' end posts meet.
        /// </summary>
        static void BuildSeaWall(MapRuntime map, List<(Vector3 P0, Vector3 P1, Vector3 N)> runs, float y)
        {
            var art = GameArt.I;
            if (!art.SeaWallMesh || !art.SeaWallMaterial) return;
            var mb = art.SeaWallMesh.bounds;
            float length = mb.size.x, inset = mb.size.z * 0.5f;
            var root = new GameObject("SeaWall");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, map.Arena.gameObject.scene);
            int placed = 0, cleared = 0;
            // Idle things standing on the coast line (benches cut through by the railing).
            var others = map.Edibles.Where(e => e && e.gameObject.activeInHierarchy && e.Current == Edible.State.Idle).Select(e => (E: e, B: e.WorldBounds())).ToList();
            foreach (var (p0, p1, n) in runs)
            {
                float run = Vector3.Distance(p0, p1);
                if (run < MinSeaWallRun) continue;
                int count = Mathf.Max(1, Mathf.RoundToInt(run / length));
                float seg = run / count;
                var dir = (p1 - p0) / run;
                // Length along X, facing the water.
                var rot = Quaternion.LookRotation(n);
                for (int i = 0; i < count; i++)
                {
                    var c = p0 + dir * (seg * (i + 0.5f)) - n * inset;
                    var along = new Vector3(Mathf.Abs(dir.x), 0f, Mathf.Abs(dir.z));
                    var wall = new Bounds(new Vector3(c.x, y + mb.size.y * 0.5f, c.z), along * seg + (Vector3.one - along) * mb.size.z + Vector3.up * mb.size.y);
                    // A building on the quay keeps its spot (no railing through its wall); smaller things make way.
                    bool blocked = false;
                    foreach (var (e, b) in others)
                    {
                        if (!e.gameObject.activeSelf || !b.Intersects(wall)) continue;
                        if (e.IsBuilding) { blocked = true; break; }
                    }
                    if (blocked) continue;
                    foreach (var (e, b) in others)
                        if (e.gameObject.activeSelf && !e.IsBuilding && b.Intersects(wall)) { map.Hide(e); cleared++; }
                    var go = new GameObject("SeaWall_" + placed);
                    go.transform.SetParent(root.transform, false);
                    go.transform.SetPositionAndRotation(new Vector3(c.x, y - mb.min.y, c.z), rot);
                    go.transform.localScale = new Vector3(seg / length, 1f, 1f);
                    go.AddComponent<MeshFilter>().sharedMesh = art.SeaWallMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = art.SeaWallMaterial;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    map.AddEdible(go).CanBeGolden = false;
                    placed++;
                }
            }
            Debug.Log($"[WaterShore] sea wall: {placed} segments, cleared {cleared} things standing in its way");
        }

        public static void Clear()
        {
            Shader.SetGlobalFloat(s_enabled, 0f);
            if (s_texture) Object.Destroy(s_texture);
            s_texture = null;
            s_dist = null;
            Sea = false;
        }
    }
}
