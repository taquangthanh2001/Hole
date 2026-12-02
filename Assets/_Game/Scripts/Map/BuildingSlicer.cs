using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Long-play feel (reference video): tall buildings are stacks of floors that crumble into the hole one by one,
    /// each floor +1. The Neon buildings are single meshes, so at map load every tall building is cut into floor
    /// slices (triangles clipped at each floor plane, open cuts closed with a roof-coloured cap) and replaced by one
    /// edible per floor, grouped so the whole stack collapses once the bottom goes. Slices are cached per mesh and
    /// floor count, so all copies of a model share them. Buildings made of stacked floor modules (ModelSwap Stacks:
    /// Neon_apartment_floor / Neon_office_floor with Floor0..N children) are split per module instead, no cutting.
    /// </summary>
    public static class BuildingSlicer
    {
        /// <summary>Metres per floor; buildings lower than two floors stay whole.</summary>
        public static float FloorHeight = 2.2f;
        public const int MaxFloors = 7;

        static readonly Dictionary<(Mesh, int), Mesh[]> s_cache = new Dictionary<(Mesh, int), Mesh[]>();

        /// <summary>Floors for a building of this height (0 = leave it whole).</summary>
        public static int FloorsFor(Edible e)
        {
            if (e.GetComponentInChildren<SkinnedMeshRenderer>()) return 0;
            var stack = StackOf(e.transform);
            // A model of separate parts (plane at the stairs truck, Ferris wheel cabins) comes apart whatever it is.
            if (stack && IsParts(stack)) return stack.childCount >= 2 ? stack.childCount : 0;
            if (!e.IsBuilding) return 0;
            if (stack) return stack.childCount >= 2 ? stack.childCount : 0;
            // Generated levels: only models built as a floor stack come apart; the rest is eaten whole at its item level.
            if (e.GetComponent<ItemLevelTag>()) return 0;
            // One-storey models (house, cafe, shop, gas station) are eaten whole; only the tall ones have floors.
            var model = e.NeonModel;
            if (model != null && model != "Neon_apartment" && model != "Neon_office") return 0;
            float h = e.WorldBounds().size.y;
            int n = Mathf.Min(MaxFloors, Mathf.RoundToInt(h / FloorHeight));
            return n >= 2 ? n : 0;
        }

        /// <summary>A stack of separate parts (ModelPart children), not floors.</summary>
        public static bool IsParts(Transform stack) => stack.childCount > 0 && stack.GetChild(0).GetComponent<ModelPart>();

        /// <summary>The floor module stack under a building (its Floor0..N children, bottom first), if it is one.</summary>
        static Transform StackOf(Transform building)
        {
            foreach (Transform c in building)
                if (c.name.StartsWith("Neon_") && c.name.EndsWith("_floor")) return c;
            return null;
        }

        /// <summary>
        /// Builds the floor copies of a building (inactive objects are skipped by the caller). Returns null when the
        /// meshes cannot be cut (not readable). The caller registers the floors and removes the original.
        /// </summary>
        public static List<Edible> Slice(Edible building, int floors)
        {
            var filters = building.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length == 0) return null;
            var sourceStack = StackOf(building.transform);
            bool stacked = sourceStack;
            bool parts = stacked && IsParts(sourceStack);
            if (!stacked)
                foreach (var f in filters) if (!f.sharedMesh || !f.sharedMesh.isReadable) return null;

            var result = new List<Edible>(floors);
            var group = new EdibleGroup();
            Edible main = null;
            var drops = new List<Edible>();
            for (int k = 0; k < floors; k++)
            {
                var copy = Object.Instantiate(building.gameObject, building.transform.parent);
                copy.name = building.name + (parts ? "_P" : "_F") + k;
                var kept = new List<MeshFilter>();
                ModelPart part = null;
                if (stacked)
                {
                    // Keep module k, drop the others (deactivated now, Destroy is deferred).
                    var stack = StackOf(copy.transform);
                    for (int j = stack.childCount - 1; j >= 0; j--)
                    {
                        var floor = stack.GetChild(j).gameObject;
                        if (j == k) { kept.AddRange(floor.GetComponentsInChildren<MeshFilter>(true)); part = floor.GetComponent<ModelPart>(); continue; }
                        floor.SetActive(false);
                        Object.Destroy(floor);
                    }
                }
                else
                {
                    var copyFilters = copy.GetComponentsInChildren<MeshFilter>(true);
                    for (int i = 0; i < copyFilters.Length; i++)
                    {
                        var slices = SlicesFor(filters[i].sharedMesh, floors);
                        copyFilters[i].sharedMesh = slices[k];
                        if (slices[k].vertexCount > 0) kept.Add(copyFilters[i]);
                    }
                }
                Bounds local = default;
                bool any = false;
                foreach (var mf in kept)
                {
                    if (!mf.sharedMesh) continue;
                    // Floor bounds in the copy's root space, for its collider.
                    var m = copy.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    var mb = mf.sharedMesh.bounds;
                    for (int c = 0; c < 8; c++)
                    {
                        var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                        if (!any) { local = new Bounds(p, Vector3.zero); any = true; }
                        else local.Encapsulate(p);
                    }
                }
                if (!any) { Object.Destroy(copy); continue; }
                // Reuse the root box (Destroy is deferred and Init would still measure the full-height one).
                var box = copy.GetComponent<BoxCollider>();
                if (!box) box = copy.AddComponent<BoxCollider>();
                foreach (var col in copy.GetComponentsInChildren<Collider>(true)) if (col != box) col.enabled = false;
                box.center = local.center;
                box.size = Vector3.Max(local.size, Vector3.one * 0.1f);
                // A part has its own item level (the plane is bigger than its stairs truck, a cabin smaller than its wheel).
                if (part && part.Level > 0 && copy.TryGetComponent<ItemLevelTag>(out var tag)) tag.Level = part.Level;
                var e = copy.GetComponent<Edible>();
                e.Init(copy.GetComponent<Rigidbody>());
                if (parts)
                {
                    // Parts are eaten one by one, they do not collapse together like floors.
                    e.Group = null;
                    if (part && part.DropsWithMain)
                    {
                        drops.Add(e);
                        e.DropsOff = true;
                        // Sheet page 5: what drops off a ride (a wheel's cabin, a carousel horse) is +1; the ride itself
                        // keeps the points of its item level.
                        if (Edible.FixedItemPoints != null) e.SetRewards(1, 1);
                    }
                    else if (!main) main = e;
                }
                else
                {
                    e.Group = group;
                    group.Members.Add(e);
                }
                result.Add(e);
            }
            if (main && drops.Count > 0) main.DropOnFall = drops;
            // Parts touch or overlap each other (a cabin inside the wheel's box): never knock each other about.
            if (parts)
                for (int a = 0; a < result.Count; a++)
                    for (int b = a + 1; b < result.Count; b++)
                        foreach (var ca in result[a].Colliders)
                            foreach (var cb in result[b].Colliders)
                                if (ca && cb) Physics.IgnoreCollision(ca, cb, true);
            return result;
        }

        /// <summary>The floor meshes of one mesh, cut at the building's world floor planes (cached per mesh + count).</summary>
        static Mesh[] SlicesFor(Mesh mesh, int floors)
        {
            if (s_cache.TryGetValue((mesh, floors), out var cached)) return cached;
            // Even floors over the mesh's own height (the same for every copy of the model).
            var mb = mesh.bounds;
            var planes = new float[floors + 1];
            for (int k = 0; k <= floors; k++) planes[k] = Mathf.Lerp(mb.min.y, mb.max.y, k / (float)floors);
            planes[0] = float.NegativeInfinity;
            planes[floors] = float.PositiveInfinity;

            var src = new Source(mesh);
            var capUv = src.RoofUv();
            var result = new Mesh[floors];
            for (int k = 0; k < floors; k++)
                result[k] = Cut(src, planes[k], planes[k + 1], k > 0, k < floors - 1, capUv, mesh.name + "_F" + k);
            s_cache[(mesh, floors)] = result;
            return result;
        }

        /// <summary>Mesh data read once per source mesh.</summary>
        class Source
        {
            public readonly Vector3[] Pos, Nrm;
            public readonly Vector2[] Uv;
            public readonly Color[] Col;
            public readonly int[][] Tris;

            public Source(Mesh m)
            {
                Pos = m.vertices;
                Nrm = m.normals;
                Uv = m.uv;
                Col = m.colors;
                if (Nrm.Length != Pos.Length) Nrm = null;
                if (Uv.Length != Pos.Length) Uv = null;
                if (Col.Length != Pos.Length) Col = null;
                Tris = new int[m.subMeshCount][];
                for (int s = 0; s < m.subMeshCount; s++) Tris[s] = m.GetTriangles(s);
            }

            /// <summary>UV (and colour) of the highest up-facing triangle: the roof, used to colour the cut caps.</summary>
            public (Vector2 uv, Color col) RoofUv()
            {
                float best = float.NegativeInfinity;
                var uv = Vector2.zero;
                var col = Color.white;
                foreach (var tris in Tris)
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                        var n = Vector3.Cross(Pos[b] - Pos[a], Pos[c] - Pos[a]);
                        if (n.y <= 0f || n.y * n.y < n.sqrMagnitude * 0.8f) continue;
                        float y = (Pos[a].y + Pos[b].y + Pos[c].y) / 3f;
                        if (y <= best) continue;
                        best = y;
                        if (Uv != null) uv = (Uv[a] + Uv[b] + Uv[c]) / 3f;
                        if (Col != null) col = Col[a];
                    }
                return (uv, col);
            }
        }

        struct V
        {
            public Vector3 P, N; public Vector2 U; public Color C;
            public static V Lerp(V a, V b, float t) => new V { P = Vector3.Lerp(a.P, b.P, t), N = Vector3.Lerp(a.N, b.N, t), U = Vector2.Lerp(a.U, b.U, t), C = Color.Lerp(a.C, b.C, t) };
        }

        static readonly List<V> s_poly = new List<V>(8), s_tmp = new List<V>(8);

        /// <summary>Every triangle clipped to lo..hi (Sutherland-Hodgman on two planes), plus caps on the cut faces.</summary>
        static Mesh Cut(Source s, float lo, float hi, bool capBottom, bool capTop, (Vector2 uv, Color col) cap, string name)
        {
            var pos = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var subs = new List<int>[s.Tris.Length];
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int sm = 0; sm < s.Tris.Length; sm++)
            {
                var outTris = subs[sm] = new List<int>();
                var tris = s.Tris[sm];
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    s_poly.Clear();
                    for (int j = 0; j < 3; j++) s_poly.Add(Vert(s, tris[i + j]));
                    Clip(s_poly, lo, true);
                    if (s_poly.Count >= 3) Clip(s_poly, hi, false);
                    if (s_poly.Count < 3) continue;
                    int start = pos.Count;
                    foreach (var v in s_poly)
                    {
                        pos.Add(v.P); nrm.Add(v.N); uv.Add(v.U); col.Add(v.C);
                        minX = Mathf.Min(minX, v.P.x); maxX = Mathf.Max(maxX, v.P.x);
                        minZ = Mathf.Min(minZ, v.P.z); maxZ = Mathf.Max(maxZ, v.P.z);
                    }
                    for (int j = 1; j + 1 < s_poly.Count; j++) { outTris.Add(start); outTris.Add(start + j); outTris.Add(start + j + 1); }
                }
            }

            // Caps: the cut faces would show the hollow inside when a floor tips over. A footprint rectangle a little
            // inside the walls, roof-coloured.
            if (pos.Count > 0 && subs.Length > 0)
            {
                float ix = (maxX - minX) * 0.04f, iz = (maxZ - minZ) * 0.04f;
                void Cap(float y, bool up)
                {
                    int start = pos.Count;
                    var n = up ? Vector3.up : Vector3.down;
                    pos.Add(new Vector3(minX + ix, y, minZ + iz)); pos.Add(new Vector3(minX + ix, y, maxZ - iz));
                    pos.Add(new Vector3(maxX - ix, y, maxZ - iz)); pos.Add(new Vector3(maxX - ix, y, minZ + iz));
                    for (int j = 0; j < 4; j++) { nrm.Add(n); uv.Add(cap.uv); col.Add(cap.col); }
                    var t = subs[0];
                    if (up) { t.Add(start); t.Add(start + 1); t.Add(start + 2); t.Add(start); t.Add(start + 2); t.Add(start + 3); }
                    else { t.Add(start); t.Add(start + 2); t.Add(start + 1); t.Add(start); t.Add(start + 3); t.Add(start + 2); }
                }
                if (capTop) Cap(hi, true);
                if (capBottom) Cap(lo, false);
            }

            var mesh = new Mesh { name = name };
            if (pos.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos);
            if (s.Nrm != null) mesh.SetNormals(nrm);
            if (s.Uv != null) mesh.SetUVs(0, uv);
            if (s.Col != null) mesh.SetColors(col);
            mesh.subMeshCount = subs.Length;
            for (int sm = 0; sm < subs.Length; sm++) mesh.SetTriangles(subs[sm], sm, false);
            mesh.RecalculateBounds();
            if (s.Nrm == null) mesh.RecalculateNormals();
            mesh.UploadMeshData(false);
            return mesh;
        }

        static V Vert(Source s, int i) => new V
        {
            P = s.Pos[i],
            N = s.Nrm != null ? s.Nrm[i] : Vector3.up,
            U = s.Uv != null ? s.Uv[i] : Vector2.zero,
            C = s.Col != null ? s.Col[i] : Color.white,
        };

        /// <summary>Keeps the part of the polygon above (keepAbove) or below the plane y = h.</summary>
        static void Clip(List<V> poly, float h, bool keepAbove)
        {
            if (float.IsInfinity(h)) return;
            s_tmp.Clear();
            for (int i = 0; i < poly.Count; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % poly.Count];
                float da = keepAbove ? a.P.y - h : h - a.P.y;
                float db = keepAbove ? b.P.y - h : h - b.P.y;
                if (da >= 0f) s_tmp.Add(a);
                if ((da >= 0f) != (db >= 0f)) s_tmp.Add(V.Lerp(a, b, da / (da - db)));
            }
            poly.Clear();
            poly.AddRange(s_tmp);
        }
    }
}
