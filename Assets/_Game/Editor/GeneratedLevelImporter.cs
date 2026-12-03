using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Builds scenes from the layouts of Docs/LevelData/ExcelMaps_800/tools (unity_level.json). The item counts and positions come
    /// from that data, nothing is placed here. Items are coloured placeholder blocks with the real size until the models exist.
    /// </summary>
    public static class GeneratedLevelImporter
    {
        const string DataRoot = "Docs/LevelData/LayoutDemo";
        /// <summary>Every generated map is an island in this sea (the old levels' water).</summary>
        const string DefaultSea = "Assets/Material/Water_CityRevised.mat";
        /// <summary>A lighter, softer copy of the old levels' sea for the generated maps (the island should stand out, as in the demo).</summary>
        const string GeneratedSea = OutFolder + "/Materials/Sea_Generated.mat";

        static Material SeaFor(string requested)
        {
            if (!string.IsNullOrEmpty(requested) && requested != DefaultSea) return AssetDatabase.LoadAssetAtPath<Material>(requested);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GeneratedSea);
            if (!mat)
            {
                EnsureFolder(MaterialFolder);
                AssetDatabase.CopyAsset(DefaultSea, GeneratedSea);
                mat = AssetDatabase.LoadAssetAtPath<Material>(GeneratedSea);
            }
            mat.SetColor("_Color1", new Color(.52f, .86f, 1f));
            mat.SetColor("_Color2", new Color(.30f, .64f, .93f));
            EditorUtility.SetDirty(mat);
            return mat;
        }
        const string OutFolder = "Assets/_Game/Levels/Generated";
        const string MaterialFolder = OutFolder + "/Materials";
        const string TemplateScene = "MyLevel_Neon";
        const string LevelsAsset = "Assets/_Game/Data/Levels.asset";
        const string ReportFile = "Temp/generated_import.txt";
        const string RequestFile = "Temp/generated_request.txt";
        const float GroundCell = 2.5f;

        static readonly Color[] LevelColours =
        {
            new Color(1f, 1f, 1f), new Color(1f, .88f, .24f), new Color(.47f, .86f, .35f), new Color(.24f, .78f, .78f),
            new Color(.27f, .51f, .94f), new Color(.63f, .35f, .9f), new Color(.94f, .43f, .67f), new Color(.88f, .2f, .2f),
        };

        [Serializable]
        class GenItem
        {
            public string id, prefabId, type, kind;
            public int level;
            public float x, z, yaw, radius, length, width;
            // Optional: 1-based index into GenLevel.routes (0 = stands still) and the route point it starts on.
            public int route, routeStart;
            public float routeYaw;
            // Optional: height of its base (0 = on the ground; a piece stacked on others) and the pile it belongs to
            // (0 = none). The pieces of one pile share a parent, so MapRuntime collapses them together (EdibleGroup).
            public float y;
            public int pile;
            // Optional: points for the whole thing (0 = its level's points), e.g. a 5-floor cabin worth 2 a floor.
            public int points;
        }

        [Serializable]
        class GenRoute
        {
            public float[] x, z;
            public float speed;
            public bool loop;
        }

        [Serializable]
        class GenLevel
        {
            public string mapId, theme, scene, variant;
            public float time, skill, spawnX, spawnZ;
            public int bots, coins;
            public float[] groundColor, boundaryX, boundaryZ, botX, botZ, tileZ, tileX0, tileX1, palette;
            public int[] tileKind;
            public GenItem[] items;
            // Optional: a ground model (largest side groundSize metres, turned groundYaw) and wall pieces along the edge.
            public string groundModel, wallModel, seaMaterial;
            public float groundSize, groundYaw, groundSurface, seaY;
            public float[] wallX, wallZ, wallYaw, wallLength;
            public GenRoute[] routes;
            // Optional: the loop of the finale train (FinaleTrain), in its driving direction.
            public GenRoute finaleTrain;
        }

        /// <summary>The finale train's loop and cars (Built/toy_train_10, ThemeFixBuilder.BuildTrain), when the level has one.</summary>
        static void BuildFinaleTrain(Transform arena, GenLevel level)
        {
            var r = level.finaleTrain;
            if (r == null || r.x == null || r.x.Length < 3) return;
            var train = new GameObject("FinaleTrain").AddComponent<FinaleTrain>();
            train.transform.SetParent(arena, false);
            train.Points = Enumerable.Range(0, r.x.Length).Select(i => new Vector3(r.x[i], 0f, r.z[i])).ToList();
            if (r.speed > 0f) train.Speed = r.speed;
            const string dir = "Assets/Art/map10_cong_vien_giai_tri/Built/toy_train_10";
            train.Cars = new[] { "toy_train_engine_10", "toy_train_car1_10", "toy_train_car2_10", "toy_train_car3_10" }
                .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{n}.prefab")).Where(g => g).ToArray();
            if (train.Cars.Length < 2) Debug.LogWarning("[GeneratedLevels] finale train: build the train first (Tools/Hole Dev/Theme Fix/Build Train)");
            HoleGame.EditorTools.FinaleRails.Build(train);      // the track it runs on
        }

        [MenuItem("Tools/Hole Game/Generated Levels/Import All (Variant A)")]
        static void ImportAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            s_models.Clear();
            var report = new StringBuilder();
            foreach (var file in LevelFiles("A_Natural")) Import(file, report);
            AssetDatabase.SaveAssets();
            File.WriteAllText(ReportFile, report.ToString());
            Debug.Log("[GeneratedLevels] " + report);
        }

        /// <summary>
        /// Temp/generated_request.txt holds e.g. "5 A" or "5a A": map number (and island letter) and variant letter;
        /// several maps one per line.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Import From File")]
        static void ImportFromFile()
        {
            var report = new StringBuilder();
            foreach (var line in File.ReadAllLines(RequestFile).Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var p = line.Split(' ');
                var m = System.Text.RegularExpressions.Regex.Match(p[0], "^(\\d+)([a-z]?)$");
                var folder = Directory.GetDirectories(DataRoot, $"map{int.Parse(m.Groups[1].Value):00}{m.Groups[2].Value}_*").First();
                var variant = Directory.GetDirectories(folder).First(d => Path.GetFileName(d).StartsWith(p[1]));
                Import(Path.Combine(variant, "unity_level.json"), report);
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText(ReportFile, report.ToString());
            Debug.Log("[GeneratedLevels] " + report);
        }

        static IEnumerable<string> LevelFiles(string variant) =>
            Directory.GetDirectories(DataRoot, "map*").OrderBy(d => d).Select(d => Path.Combine(d, variant, "unity_level.json")).Where(File.Exists);

        static string SceneNameOf(GenLevel level) => $"{level.scene}_{level.variant}";

        static void Import(string file, StringBuilder report)
        {
            var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(file));
            var name = SceneNameOf(level);
            var path = $"{OutFolder}/{name}.unity";
            EnsureFolder(OutFolder);
            EnsureFolder(MaterialFolder);

            var active = SceneManager.GetActiveScene();
            var loaded = SceneManager.GetSceneByPath(path);
            if (loaded.IsValid() && loaded.isLoaded) EditorSceneManager.CloseScene(loaded, true);
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var template = GameSetup.FindScenePath(TemplateScene);
            if (template == null || !AssetDatabase.CopyAsset(template, path)) { report.AppendLine($"{name}: FAILED, could not copy {TemplateScene}"); return; }

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var arena = FindArena(scene);
            if (!arena) { report.AppendLine($"{name}: FAILED, the template has no Arena"); EditorSceneManager.CloseScene(scene, true); return; }
            foreach (Transform c in arena.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
            foreach (var r in scene.GetRootGameObjects())
            {
                if (arena.IsChildOf(r.transform)) continue;
                bool lighting = r.GetComponentInChildren<Light>(true) || r.GetComponentInChildren<UnityEngine.Rendering.Volume>(true) || r.GetComponentInChildren<ReflectionProbe>(true);
                if (!lighting) Object.DestroyImmediate(r);
            }
            if (arena.parent)
                foreach (Transform s in arena.parent.Cast<Transform>().ToList())
                    if (s != arena && !s.GetComponentInChildren<Light>(true)) Object.DestroyImmediate(s.gameObject);

            int strips = BuildGround(arena, level);
            BuildSpawns(arena, level);
            BuildItems(arena, level, name);
            BuildFinaleTrain(arena, level);
            EditorSceneManager.SaveScene(scene);

            // Counted from what is in the scene, not from what was asked for.
            var built = arena.GetComponentsInChildren<Rigidbody>(true).GroupBy(b => b.name).ToDictionary(g => g.Key, g => g.Count());
            var wanted = level.items.GroupBy(i => i.prefabId).ToDictionary(g => g.Key, g => g.Count());
            bool same = wanted.Count == built.Count && wanted.All(w => built.TryGetValue(w.Key, out var n) && n == w.Value);
            // A model whose mesh did not load would be an invisible item: count them.
            int noMesh = arena.GetComponentsInChildren<MeshFilter>(true).Count(f => !f.sharedMesh);
            report.AppendLine($"{name}: {level.theme}, {built.Values.Sum()}/{level.items.Length} items, {(same ? "counts match" : "COUNTS DIFFER")}, {strips} ground strips, " +
                              (noMesh == 0 ? "every model has its mesh" : $"MISSING MESH on {noMesh} objects") +
                              (!string.IsNullOrEmpty(level.groundModel) && !ModelFor(level.groundModel) ? $", GROUND MODEL {level.groundModel} MISSING" : "") +
                              (s_planes + s_planesDropped > 0 ? $", {s_planes} planes parked ({s_planesDropped} stairs without one, {s_unitsMoved} trucks moved to find room), {s_moved} small items moved aside for them" : ""));

            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(scene, true);
        }

        static int BuildGround(Transform arena, GenLevel level)
        {
            var ground = new GameObject("Ground").transform;
            ground.SetParent(arena, false);
            float minX = level.boundaryX.Min(), maxX = level.boundaryX.Max(), minZ = level.boundaryZ.Min(), maxZ = level.boundaryZ.Max();
            // One long block per run of a district or road: the walk grid reads each renderer's box, so a shape needs many straight pieces.
            var materials = new Material[level.palette.Length / 3];
            for (int k = 0; k < materials.Length; k++)
                materials[k] = SavedMaterial($"Ground_{level.scene}_{k}", new Color(level.palette[k * 3], level.palette[k * 3 + 1], level.palette[k * 3 + 2]));
            // With a ground model the strips only tell the game where the land is: they sit inside the model's slab.
            var model = string.IsNullOrEmpty(level.groundModel) ? null : ModelFor(level.groundModel);
            float stripY = model ? -1.9f : -.5f;
            if (model) PlaceGroundModel(arena, level, model);
            PlaceSea(arena, level);
            for (int i = 0; i < level.tileZ.Length; i++)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "GroundStrip";
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(ground, false);
                strip.transform.position = new Vector3((level.tileX0[i] + level.tileX1[i]) / 2, stripY, level.tileZ[i]);
                strip.transform.localScale = new Vector3(level.tileX1[i] - level.tileX0[i], 1f, GroundCell);
                strip.GetComponent<Renderer>().sharedMaterial = materials[level.tileKind[i]];
            }
            int strips = level.tileZ.Length;
            var col = new GameObject("GroundCollider");
            col.transform.SetParent(ground, false);
            var box = col.AddComponent<BoxCollider>();
            box.center = new Vector3((minX + maxX) / 2, -.5f, (minZ + maxZ) / 2);
            box.size = new Vector3(maxX - minX, 1f, maxZ - minZ);
            return strips;
        }

        static void BuildSpawns(Transform arena, GenLevel level)
        {
            var root = new GameObject("SpawnPoints").transform;
            root.SetParent(arena, false);
            void Add(string n, float x, float z)
            {
                var t = new GameObject(n).transform;
                t.SetParent(root, false);
                t.position = new Vector3(x, 0f, z);
            }
            Add(MapRuntime.PlayerStartName, level.spawnX, level.spawnZ);
            for (int i = 0; i < level.botX.Length; i++) Add(MapRuntime.BotStartName + i, level.botX[i], level.botZ[i]);
        }

        /// <summary>
        /// Floor stacks are not all the same height: about half the buildings of three floors lose their middle one (the
        /// top floor and roof come down onto the first). Picked from the item's id, so a rebuild gives the same town.
        /// </summary>
        static void DropAFloorSometimes(Transform stack, string id)
        {
            if (stack.childCount != 3) return;
            uint h = 2166136261;
            foreach (char c in id ?? "") h = (h ^ c) * 16777619;
            if ((h >> 7) % 2 == 0) return;
            var middle = stack.GetChild(1);
            var top = stack.GetChild(2);
            // One floor's height: how far the top floor's body sits above the middle one's.
            var bodyMid = middle.Find("body");
            var bodyTop = top.Find("body");
            if (!bodyMid || !bodyTop) return;
            float step = bodyTop.localPosition.y - bodyMid.localPosition.y;
            top.localPosition -= new Vector3(0f, step, 0f);
            Object.DestroyImmediate(middle.gameObject);
        }

        static int s_planes, s_planesDropped, s_moved, s_unitsMoved;
        static readonly StringBuilder s_planeLog = new StringBuilder();
        const float PlaneClearance = 0.4f;
        /// <summary>Items up to this level that stand where a plane parks are moved aside to the nearest free spot.</summary>
        const int MovableLevel = 5;
        /// <summary>Stairs and plane together are this share of the layout's size, so every truck finds room for its plane.</summary>
        const float StairsWithPlaneScale = 0.75f;
        /// <summary>How far a truck and its plane may be moved from the layout's spot to find room.</summary>
        const float MaxUnitMove = 120f;

        class Obstacle
        {
            public Transform owner; public Vector2[] area; public int level; public bool movable;
            public Vector2 centre; public float radius;
            public void Set(Vector2[] a) { area = a; centre = (a[0] + a[2]) * 0.5f; radius = (a[0] - centre).magnitude; }
        }

        /// <summary>
        /// Every boarding stairs truck gets its plane, the stairs leading up to the plane's door. The trucks stand in
        /// rings round the terminals with no room there, so: truck and plane are made a little smaller; a truck keeps
        /// its spot when its plane fits there (turned a quarter at a time if need be), otherwise the pair moves to the
        /// nearest free spot of the island. A plane never stands on the big models (stairs, towers, terminals, walls,
        /// other planes); small items under it are moved aside, so the counts stay those of the layout.
        /// Runs after every item is in place; each truck then gets its collider.
        /// </summary>
        static void ParkPlanes(List<(Transform root, GenItem it)> withPlane, Transform map, GenLevel level)
        {
            foreach (var (root, _) in withPlane) root.Find("Neon_parts_floor").localScale *= StairsWithPlaneScale;
            var mine = new HashSet<Transform>(withPlane.Select(w => w.root));
            var obstacles = new List<Obstacle>();
            foreach (var box in map.GetComponentsInChildren<BoxCollider>(true))
            {
                if (mine.Contains(box.transform)) continue;
                var tag = box.GetComponentInParent<ItemLevelTag>();
                bool moving = tag && tag.GetComponent<RouteRider>();
                bool wall = tag && tag.name.StartsWith("wall_");
                var o = new Obstacle { owner = tag ? tag.transform : box.transform, level = tag ? tag.Level : 99, movable = tag && tag.Level <= MovableLevel && !moving && !wall };
                o.Set(BoxOutline(box.transform.localToWorldMatrix, new Bounds(box.center, box.size), PlaneClearance));
                obstacles.Add(o);
            }
            // The trucks themselves (without their planes).
            var truckOf = new Dictionary<Transform, Obstacle>();
            foreach (var (root, it) in withPlane)
            {
                var o = new Obstacle { owner = root, level = it.level };
                o.Set(BoxOutline(root.localToWorldMatrix, LocalMeshBounds(root, root.Find("Neon_parts_floor/Airplane")), PlaneClearance));
                obstacles.Add(o);
                truckOf[root] = o;
            }
            var parked = new List<(Vector2[] box, List<Vector2> pts)>();
            bool hasIsland = level.boundaryX != null && level.boundaryX.Length >= 3;
            // Fixed order (by id): a rebuild parks the same planes.
            foreach (var (root, it) in withPlane.OrderBy(w => w.it.id))
            {
                var plane = root.Find("Neon_parts_floor/Airplane");
                var mf = plane.GetComponentInChildren<MeshFilter>();
                var home = root.position;
                // Plane and truck in the root's frame, turned and moved below by hand (fast).
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var (box0, pts0) = PlaneShape(mf);
                var truck0 = BoxOutline(root.localToWorldMatrix, LocalMeshBounds(root, plane), 0f);
                float reach = box0.Concat(truck0).Max(p => p.magnitude);

                Vector2[] Place(Vector2[] src, Vector2 at, float yaw) { var q = Quaternion.Euler(0f, yaw, 0f); return src.Select(p => { var w = q * new Vector3(p.x, 0f, p.y); return new Vector2(w.x + at.x, w.z + at.y); }).ToArray(); }
                // -1 when the pair does not fit there, else how many small items it would move aside.
                int Try(Vector2 at, float yaw, bool home0, bool sameFootprint)
                {
                    var near = obstacles.Where(o => o.owner != root && (o.centre - at).magnitude < o.radius + reach).ToList();
                    var nearPlanes = parked.Where(p => (((p.box[0] + p.box[2]) * 0.5f) - at).magnitude < (p.box[0] - p.box[2]).magnitude * 0.5f + reach).ToList();
                    var box = Place(box0, at, yaw);
                    if (hasIsland && !box.All(p => InPolygon(p, level.boundaryX, level.boundaryZ))) return -1;
                    var truck = Place(truck0, at, yaw);
                    if (!sameFootprint || !home0)
                        if (near.Any(o => !o.movable && Overlap(truck, o.area))) return -1;
                    var boxHits = near.Where(o => Overlap(box, o.area)).ToList();
                    var planeHits = nearPlanes.Where(p => Overlap(box, p.box)).ToList();
                    List<Vector2> pts = null;
                    if (boxHits.Count > 0 || planeHits.Count > 0) pts = Place(pts0.ToArray(), at, yaw).ToList();
                    foreach (var p in planeHits)
                        if (pts.Where((_, i) => i % 4 == 0).Any(q => InHull(q, p.pts)) || Covers(p.box, p.pts, truck)) return -1;
                    int moves = 0;
                    foreach (var o in near)
                        if ((boxHits.Contains(o) && Covers(box, pts, o.area)) || (!home0 && Overlap(truck, o.area)))
                        {
                            if (!o.movable) return -1;
                            moves++;
                        }
                    return moves;
                }

                var home2 = new Vector2(home.x, home.z);
                int bestTurn = -1, bestMoves = int.MaxValue;
                for (int turn = 0; turn < 4; turn++)
                {
                    int m = Try(home2, -it.yaw + 90f * turn, true, turn % 2 == 0);
                    if (m >= 0 && m < bestMoves) { bestTurn = turn; bestMoves = m; }
                }
                var at2 = home2;
                if (bestTurn < 0)
                    for (float r = 3f; r <= MaxUnitMove && bestTurn < 0; r += 3f)
                    {
                        int n = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * r / 3f));
                        for (int k = 0; k < n; k++)
                        {
                            float a = k * 2f * Mathf.PI / n;
                            var at = home2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                            for (int turn = 0; turn < 4; turn++)
                            {
                                int m = Try(at, -it.yaw + 90f * turn, false, false);
                                if (m >= 0 && m < bestMoves) { bestTurn = turn; bestMoves = m; at2 = at; }
                            }
                            if (bestTurn >= 0 && bestMoves == 0) break;
                        }
                    }

                if (bestTurn >= 0)
                {
                    root.SetPositionAndRotation(new Vector3(at2.x, home.y, at2.y), Quaternion.Euler(0f, -it.yaw + 90f * bestTurn, 0f));
                    var (area, pts) = PlaneShape(mf);
                    parked.Add((area, pts));
                    var truck = BoxOutline(root.localToWorldMatrix, LocalMeshBounds(root, plane), 0f);
                    truckOf[root].Set(BoxOutline(root.localToWorldMatrix, LocalMeshBounds(root, plane), PlaneClearance));
                    foreach (var o in obstacles.Where(o => o.owner != root && o.movable && (Covers(area, pts, o.area) || Overlap(truck, o.area))).ToList())
                        MoveAside(o, obstacles, parked, level);
                    bool moved = at2 != home2;
                    if (moved) s_unitsMoved++;
                    s_planeLog.AppendLine($"{it.id}: PARKED, turn {bestTurn}, {(moved ? $"moved {(at2 - home2).magnitude:F0} m" : "in place")}, {bestMoves} items moved aside");
                    s_planes++;
                }
                else
                {
                    root.SetPositionAndRotation(home, Quaternion.Euler(0f, -it.yaw, 0f));
                    Object.DestroyImmediate(plane.gameObject);
                    s_planeLog.AppendLine($"{it.id}: NO ROOM within {MaxUnitMove} m, no plane");
                    s_planesDropped++;
                }
                var local = LocalMeshBounds(root);
                var col = root.gameObject.AddComponent<BoxCollider>();
                col.center = local.center;
                col.size = local.size;
            }
        }

        /// <summary>The plane's box on the ground and its real shape (its mesh points): the wings leave room at the corners.</summary>
        static (Vector2[] box, List<Vector2> pts) PlaneShape(MeshFilter mf)
        {
            var m = mf.transform.localToWorldMatrix;
            var verts = mf.sharedMesh.vertices;
            int step = Mathf.Max(1, verts.Length / 600);
            var pts = new List<Vector2>();
            for (int v = 0; v < verts.Length; v += step) { var w = m.MultiplyPoint3x4(verts[v]); pts.Add(new Vector2(w.x, w.z)); }
            return (BoxOutline(m, mf.sharedMesh.bounds, 0f), pts);
        }

        /// <summary>Whether the plane (box, then real shape) covers part of an outline.</summary>
        static bool Covers(Vector2[] planeBox, List<Vector2> planePts, Vector2[] outline) =>
            Overlap(planeBox, outline) && (planePts.Any(q => InConvex(q, outline)) || outline.Any(c => InHull(c, planePts)));

        /// <summary>A corner well inside the plane's shape: near some of its points on every side.</summary>
        static bool InHull(Vector2 c, List<Vector2> pts)
        {
            const float r = 1.5f;
            bool l = false, rr = false, u = false, d = false;
            foreach (var p in pts)
            {
                if (Mathf.Abs(p.y - c.y) < r) { if (p.x < c.x) l = true; else rr = true; }
                if (Mathf.Abs(p.x - c.x) < r) { if (p.y < c.y) d = true; else u = true; }
                if (l && rr && u && d) return true;
            }
            return false;
        }

        /// <summary>Moves a small item out from under a parked plane to the nearest spot where it touches nothing.</summary>
        static void MoveAside(Obstacle o, List<Obstacle> obstacles, List<(Vector2[] box, List<Vector2> pts)> parked, GenLevel level)
        {
            for (float r = 1f; r < 100f; r += 1f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    var shift = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    var moved = o.area.Select(p => p + shift).ToArray();
                    if (level.boundaryX != null && level.boundaryX.Length >= 3 && !moved.All(p => InPolygon(p, level.boundaryX, level.boundaryZ))) continue;
                    if (parked.Any(pl => Covers(pl.box, pl.pts, moved))) continue;
                    if (obstacles.Any(x => x != o && Overlap(moved, x.area))) continue;
                    o.owner.position += new Vector3(shift.x, 0f, shift.y);
                    o.Set(moved);
                    s_moved++;
                    return;
                }
            s_planeLog.AppendLine($"could not move {o.owner.name} aside");
        }

        /// <summary>The ground outline (x, z) of a box under a transform, grown by a margin.</summary>
        static Vector2[] BoxOutline(Matrix4x4 m, Bounds b, float margin)
        {
            var c = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) }
                .Select(s => m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, s))).Select(p => new Vector2(p.x, p.z)).ToArray();
            if (margin <= 0f) return c;
            var mid = (c[0] + c[2]) * 0.5f;
            return c.Select(p => p + (p - mid).normalized * margin * 1.414f).ToArray();
        }

        /// <summary>Separating-axis test of two convex outlines.</summary>
        static bool Overlap(Vector2[] a, Vector2[] b)
        {
            foreach (var poly in new[] { a, b })
                for (int i = 0; i < poly.Length; i++)
                {
                    var e = poly[(i + 1) % poly.Length] - poly[i];
                    var n = new Vector2(-e.y, e.x);
                    float aMin = a.Min(p => Vector2.Dot(p, n)), aMax = a.Max(p => Vector2.Dot(p, n));
                    float bMin = b.Min(p => Vector2.Dot(p, n)), bMax = b.Max(p => Vector2.Dot(p, n));
                    if (aMax <= bMin || bMax <= aMin) return false;
                }
            return true;
        }

        static bool InConvex(Vector2 p, Vector2[] poly)
        {
            float sign = 0f;
            for (int i = 0; i < poly.Length; i++)
            {
                var e = poly[(i + 1) % poly.Length] - poly[i];
                float c = e.x * (p.y - poly[i].y) - e.y * (p.x - poly[i].x);
                if (c == 0f) continue;
                if (sign == 0f) sign = Mathf.Sign(c);
                else if (Mathf.Sign(c) != sign) return false;
            }
            return true;
        }

        static bool InPolygon(Vector2 p, float[] xs, float[] zs)
        {
            bool inside = false;
            for (int i = 0, j = xs.Length - 1; i < xs.Length; j = i++)
                if ((zs[i] > p.y) != (zs[j] > p.y) && p.x < (xs[j] - xs[i]) * (p.y - zs[i]) / (zs[j] - zs[i]) + xs[i])
                    inside = !inside;
            return inside;
        }

        /// <summary>
        /// The layout's yaw; a booth (front along +Z, blank back) takes the quarter turn of it that shows its front to
        /// the fixed camera (yaw 40), inside the same square footprint.
        /// </summary>
        static float FacingYaw(GenItem it)
        {
            if (it.prefabId != "game_booth_10") return -it.yaw;
            return Enumerable.Range(0, 4).Select(q => -it.yaw + 90f * q).OrderBy(y => Mathf.Abs(Mathf.DeltaAngle(y, 220f))).First();
        }

        static void BuildItems(Transform arena, GenLevel level, string name)
        {
            var falling = new GameObject("FallingObjects").transform;
            falling.SetParent(arena, false);
            var map = new GameObject(name + "_FallingObjects").transform;
            map.SetParent(falling, false);
            var groups = new Dictionary<string, Transform>();
            var withPlane = new List<(Transform root, GenItem it)>();
            s_planes = 0; s_planesDropped = 0; s_moved = 0; s_unitsMoved = 0;
            foreach (var it in level.items)
            {
                // MapRuntime knows a building by the word in its parent's name.
                bool building = it.type == "Nhà" || it.type == "Công trình";
                var groupName = (building ? "Building_" : "Items_") + it.prefabId;
                if (!groups.TryGetValue(groupName, out var group))
                {
                    group = new GameObject(groupName).transform;
                    group.SetParent(map, false);
                    groups[groupName] = group;
                }
                // A pile (popcorn and gift boxes heaped up, sheet page 5): Items_piles/Pile_<n>/<pieces>.
                if (it.pile > 0)
                {
                    if (!groups.TryGetValue("Items_piles", out var piles))
                    {
                        piles = new GameObject("Items_piles").transform;
                        piles.SetParent(map, false);
                        groups["Items_piles"] = piles;
                    }
                    var pileName = "Pile_" + it.pile;
                    if (!groups.TryGetValue(pileName, out group))
                    {
                        group = new GameObject(pileName).transform;
                        group.SetParent(piles, false);
                        groups[pileName] = group;
                    }
                }
                var root = new GameObject(it.prefabId);
                root.transform.SetParent(group, false);
                root.transform.SetPositionAndRotation(new Vector3(it.x, it.y, it.z), Quaternion.Euler(0f, FacingYaw(it), 0f));
                var body = root.AddComponent<Rigidbody>();
                body.isKinematic = true;
                var levelTag = root.AddComponent<ItemLevelTag>();
                levelTag.Level = it.level;
                levelTag.Points = it.points;
                if (it.route > 0 && level.routes != null && it.route <= level.routes.Length)
                {
                    var r = level.routes[it.route - 1];
                    var rider = root.AddComponent<RouteRider>();
                    for (int k = 0; k < r.x.Length; k++) rider.Points.Add(new Vector3(r.x[k], 0f, r.z[k]));
                    rider.StartIndex = it.routeStart;
                    rider.Speed = r.speed;
                    rider.Loop = r.loop;
                    rider.YawOffset = it.routeYaw;
                }

                bool round = it.kind == "circle";
                // A built model (Assets/Art/<map>/Built/<id>/<id>.prefab, largest side 1 m) scaled to the Excel footprint.
                var model = PickVariant(it.prefabId, it.id);
                if (model)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.scene);
                    inst.transform.SetParent(root.transform, false);
                    // Wall pieces: length along the model's long side, height and thickness from width (they stay those of
                    // the long piece however short the piece is cut).
                    inst.transform.localScale = it.prefabId.StartsWith("wall_") ? new Vector3(it.length, it.width, it.width)
                        : Vector3.one * (round ? it.radius * 2f : Mathf.Max(it.length, it.width));
                    // The stack of floors must sit right under the edible root for BuildingSlicer.
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    var stack = inst.transform.Find("Neon_warehouse_floor");
                    if (stack && it.points == 0) DropAFloorSometimes(stack, it.id);   // floors with set points stay as many as designed
                    stack = stack ? stack : inst.transform.Find("Neon_parts_floor");
                    if (stack) { stack.SetParent(root.transform, true); Object.DestroyImmediate(inst); }
                    if (stack && stack.Find("Airplane")) { withPlane.Add((root.transform, it)); continue; }
                    // A collider of the model's own box: the game would otherwise build one from the turned world box.
                    var local = LocalMeshBounds(root.transform);
                    var box = root.AddComponent<BoxCollider>();
                    box.center = local.center;
                    box.size = local.size;
                    continue;
                }
                var shape = GameObject.CreatePrimitive(round ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                shape.name = "Placeholder";
                shape.transform.SetParent(root.transform, false);
                float across = round ? it.radius * 2f : Mathf.Max(it.length, it.width);
                float height = across * HeightFactor(it.type);
                // A Unity cylinder is 2 units tall at scale 1.
                shape.transform.localScale = round ? new Vector3(across, height / 2f, across) : new Vector3(it.length, height, it.width);
                shape.transform.localPosition = new Vector3(0f, height / 2f, 0f);
                if (round)
                {
                    // Its capsule collider would not match the block: a box of the same size.
                    Object.DestroyImmediate(shape.GetComponent<Collider>());
                    shape.AddComponent<BoxCollider>().size = new Vector3(.7f, 2f, .7f);
                }
                shape.GetComponent<Renderer>().sharedMaterial = LevelMaterial(it.level);
            }
            s_planeLog.Clear();
            ParkPlanes(withPlane, map, level);
            File.WriteAllText("Temp/plane_park.txt", s_planeLog.ToString());
        }

        /// <summary>The ground model with its top at y 0 (Ground layer, so holes cut through it), and the wall pieces along its edge.</summary>
        /// <summary>
        /// Sea all round every generated map, as on the old levels: the Hole/Water material on a wide plane just under
        /// the ground (WaterShore finds it by its shader and draws the shore foam).
        /// </summary>
        static void PlaceSea(Transform arena, GenLevel level)
        {
            var sea = SeaFor(level.seaMaterial);
            if (!sea) return;
            // Under GroundModel: WaterShore leaves a sea there at the height set here.
            var root = arena.Find("GroundModel") ?? new GameObject("GroundModel").transform;
            root.SetParent(arena, false);
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Sea";
            Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.transform.SetParent(root, false);
            plane.transform.localPosition = new Vector3(0f, level.seaY < 0f ? level.seaY : -.2f, 0f);
            plane.transform.localScale = new Vector3(160f, 1f, 160f);
            plane.GetComponent<Renderer>().sharedMaterial = sea;
        }

        static void PlaceGroundModel(Transform arena, GenLevel level, GameObject model)
        {
            var root = new GameObject("GroundModel").transform;
            root.SetParent(arena, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, arena.gameObject.scene);
            inst.transform.SetParent(root, false);
            inst.transform.localScale = Vector3.one * level.groundSize;
            inst.transform.localRotation = Quaternion.Euler(0f, level.groundYaw, 0f);
            // The walking surface (not the highest bump) at y 0, where the game's ground and the objects are.
            float top = (level.groundSurface > 0f ? level.groundSurface : LocalMeshBounds(inst.transform).max.y) * level.groundSize;
            inst.transform.localPosition = new Vector3(0f, -top, 0f);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = GameLayers.Ground;

            var wall = string.IsNullOrEmpty(level.wallModel) || level.wallX == null ? null : ModelFor(level.wallModel);
            if (!wall) return;
            var walls = new GameObject("Walls").transform;
            walls.SetParent(arena, false);
            for (int i = 0; i < level.wallX.Length; i++)
            {
                var w = (GameObject)PrefabUtility.InstantiatePrefab(wall, arena.gameObject.scene);
                w.transform.SetParent(walls, false);
                w.transform.localScale = Vector3.one * level.wallLength[i] * 1.04f;
                w.transform.SetPositionAndRotation(new Vector3(level.wallX[i], 0f, level.wallZ[i]), Quaternion.Euler(0f, level.wallYaw[i], 0f));
            }
        }

        static Bounds LocalMeshBounds(Transform root, Transform skip = null)
        {
            var toLocal = root.worldToLocalMatrix;
            Bounds b = default;
            bool any = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || (skip && mf.transform.IsChildOf(skip))) continue;
                var m = toLocal * mf.transform.localToWorldMatrix;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return any ? b : new Bounds(Vector3.up * .5f, Vector3.one);
        }

        static readonly Dictionary<string, GameObject> s_models = new Dictionary<string, GameObject>();

        /// <summary>The model or one of its colour variants (&lt;id&gt;_v1.. next to it), always the same for the same item.</summary>
        static GameObject PickVariant(string id, string itemId)
        {
            var main = ModelFor(id);
            if (!main) return null;
            var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(main)).Replace('\\', '/');
            var all = new List<GameObject> { main };
            for (int k = 1; k < 10; k++)
            {
                var v = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{id}_v{k}.prefab");
                if (!v) break;
                all.Add(v);
            }
            if (all.Count == 1) return main;
            uint h = 2166136261;
            foreach (var c in itemId) h = (h ^ c) * 16777619;
            return all[(int)(h % (uint)all.Count)];
        }

        static GameObject ModelFor(string id)
        {
            if (s_models.TryGetValue(id, out var cached) && cached) return cached;
            var path = Directory.GetDirectories("Assets/Art").Select(d => $"{d.Replace('\\', '/')}/Built/{id}/{id}.prefab").FirstOrDefault(File.Exists);
            var go = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
            s_models[id] = go;
            return go;
        }

        static float HeightFactor(string type)
        {
            switch (type)
            {
                case "Công trình": return 2f;
                case "Nhà": return 1.5f;
                case "Cây": return 1.4f;
                case "Người": return 1f;
                case "Xe": return .4f;
                default: return .7f;
            }
        }

        static Material LevelMaterial(int level) => SavedMaterial($"Level_{level}", LevelColours[Mathf.Clamp(level - 1, 0, LevelColours.Length - 1)]);

        static Material SavedMaterial(string name, Color color)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Hole/Master Shader"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_Color", color);
            mat.DisableKeyword("_MS_USE_TEXTURE");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Transform FindArena(Scene scene)
        {
            foreach (var r in scene.GetRootGameObjects())
            {
                if (r.name == "Arena") return r.transform;
                var a = r.transform.Find("Arena");
                if (a) return a;
            }
            return null;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            EnsureFolder(Path.GetDirectoryName(folder).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
        }

        // ------------------------------------------------------------------ trying a level in the game

        /// <summary>Adds the imported level of Temp/generated_request.txt to the end of the level list and plays it on the next Play From Loading.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Register For Test From File")]
        static void RegisterForTest()
        {
            var p = File.ReadAllText(RequestFile).Trim().Split(' ');
            var folder = Directory.GetDirectories(DataRoot, $"map{int.Parse(p[0]):00}_*").First();
            var variant = Directory.GetDirectories(folder).First(d => Path.GetFileName(d).StartsWith(p[1]));
            var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(Path.Combine(variant, "unity_level.json")));
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var name = SceneNameOf(level);
            if (!db.Levels.Any(l => l.SceneName == name))
                db.Levels.Add(new LevelDef { DisplayName = level.theme, SceneName = name, Mode = LevelMode.Classic, TimeLimit = level.time, Bots = level.bots, BotSkill = level.skill, CoinReward = level.coins });
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            PlayerPrefs.SetString(LevelDesignerWindow.DevPlaySceneKey, name);
            PlayerPrefs.Save();
            Debug.Log($"[GeneratedLevels] registered {name} as level {db.Levels.Count}");
        }

        /// <summary>While playing: what the game counts as edible on this map, per object name, in Temp/generated_edibles.txt.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Dump Edibles")]
        static void DumpEdibles()
        {
            var gm = GameManager.Instance;
            if (!gm) { Debug.LogError("[GeneratedLevels] not playing"); return; }
            var sb = new StringBuilder();
            foreach (var g in gm.DebugHoles.Map.Edibles.Where(e => e).GroupBy(e => e.name + (e.IsBuilding ? " [building]" : "") + " under " + (e.transform.parent ? e.transform.parent.name : "-")).OrderByDescending(g => g.Count()))
                sb.AppendLine($"{g.Count()}\t{g.Key}");
            File.WriteAllText("Temp/generated_edibles.txt", sb.ToString());
        }

        /// <summary>Adds every imported level of variant A to the end of the list, for trying them all in one play session.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Register All For Test")]
        static void RegisterAllForTest()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var first = db.Levels.Count;
            foreach (var file in LevelFiles("A_Natural"))
            {
                var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(file));
                var name = SceneNameOf(level);
                if (!db.Levels.Any(l => l.SceneName == name))
                    db.Levels.Add(new LevelDef { DisplayName = level.theme, SceneName = name, Mode = LevelMode.Classic, TimeLimit = level.time, Bots = level.bots, BotSkill = level.skill, CoinReward = level.coins });
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            File.WriteAllText("Temp/generated_first_level.txt", first.ToString());
        }

        /// <summary>While playing: puts the player's hole at Temp/generated_teleport.txt ("x z"), e.g. at a reward zone.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Dump Movers")]
        static void DumpMovers()
        {
            var sb = new StringBuilder();
            foreach (var m in Object.FindObjectsByType<PathMover>(FindObjectsSortMode.None))
                sb.AppendLine($"{m.name} at {m.transform.position:F1} speed {m.CurrentSpeed:F1} blocked by {m.BlockedBy}");
            File.WriteAllText("Temp/movers.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Generated Levels/Teleport Player From File")]
        static void Teleport()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            var p = File.ReadAllText("Temp/generated_teleport.txt").Trim().Split(' ');
            var hole = gm.DebugHoles.Player;
            var at = new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), hole.Position.y, float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
            hole.transform.position = at;
            hole.GetComponent<Rigidbody>().position = at;
        }

        /// <summary>While playing: how many pieces of each object have been swallowed, in Temp/generated_eaten.txt.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Dump Eaten")]
        static void DumpEaten()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            var sb = new StringBuilder();
            foreach (var g in gm.DebugHoles.Map.Edibles.Where(e => e).GroupBy(e => System.Text.RegularExpressions.Regex.Replace(e.name, "_F\\d+$", "")))
                sb.AppendLine($"{g.Key}\t{g.Count(e => e.Current == Edible.State.Eaten)}\t{g.Count()}");
            File.WriteAllText("Temp/generated_eaten.txt", sb.ToString());
        }

        // ------------------------------------------------------------------ testing one generated map as the whole game

        const string LevelsBackup = "Library/levels_backup.json";

        [Serializable] class LevelList { public List<LevelDef> levels; }

        /// <summary>
        /// Hides every level and makes the variant-A Map 1 of DataRoot the only one (Level 1), with no unfinished match to
        /// resume. The full list is kept in Library/levels_backup.json; Restore All Levels puts it back.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Test Map 1 As The Only Level")]
        static void OnlyMap1() => OnlyMap("/map01_");

        /// <summary>The map whose folder name starts as in Temp/test_map.txt (e.g. map02) becomes the only level.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Test Map From File As The Only Level")]
        static void OnlyMapFromFile() => OnlyMap("/" + File.ReadAllText("Temp/test_map.txt").Trim());

        static void OnlyMap(string folder)
        {
            var file = LevelFiles("A_Natural").FirstOrDefault(f => f.Replace('\\', '/').Contains(folder));
            if (file == null) { Debug.LogError($"[GeneratedLevels] no layout for {folder} in " + DataRoot); return; }
            var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(file));
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            // Never overwrite a backup that already holds the full list.
            if (!File.Exists(LevelsBackup)) File.WriteAllText(LevelsBackup, JsonUtility.ToJson(new LevelList { levels = db.Levels }, true));
            db.Levels = new List<LevelDef> { new LevelDef { DisplayName = level.theme, SceneName = SceneNameOf(level), Mode = LevelMode.Classic, TimeLimit = level.time, Bots = level.bots, BotSkill = level.skill, CoinReward = level.coins } };
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
            Debug.Log($"[GeneratedLevels] {SceneNameOf(level)} is now the only level; the full list is in {LevelsBackup}");
        }

        [MenuItem("Tools/Hole Dev/Generated Levels/Restore All Levels")]
        static void RestoreAll()
        {
            if (!File.Exists(LevelsBackup)) { Debug.LogError("[GeneratedLevels] no backup at " + LevelsBackup); return; }
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            db.Levels = JsonUtility.FromJson<LevelList>(File.ReadAllText(LevelsBackup)).levels;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => !s.path.StartsWith(OutFolder + "/")).ToArray();
            AssetDatabase.SaveAssets();
            MatchSave.Delete();
            File.Delete(LevelsBackup);
            Debug.Log($"[GeneratedLevels] restored {db.Levels.Count} levels");
        }

        /// <summary>English names shown in the game for the generated maps (Map 1..10).</summary>
        static readonly string[] NewMapNames =
        {
            "Industrial Zone", "Beach Resort", "Volcano Island", "Mushroom Valley", "Zoo Park",
            "Airport", "Happy Farm", "Winter Town", "Fairytale Castle", "Amusement Park",
        };

        /// <summary>
        /// Levels 1-10 play the ten maps built from the user's models (L_Map1_A .. L_Map10_A), in map order. Each slot
        /// keeps its mode, timer, bots, bot skill and reward, so the difficulty curve stays as it was; levels 11+ are
        /// unchanged. A saved unfinished match is dropped (it belongs to the old map).
        /// </summary>
        [MenuItem("Tools/Hole Game/Levels/Use New Maps For Levels 1-10")]
        static void UseNewMapsForFirstTen()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var report = new StringBuilder();
            for (int i = 0; i < NewMapNames.Length; i++)
            {
                var scene = $"L_Map{i + 1}_A";
                if (!File.Exists($"{OutFolder}/{scene}.unity")) { report.AppendLine($"level {i + 1}: MISSING {scene}, left as it was"); continue; }
                while (db.Levels.Count <= i) db.Levels.Add(new LevelDef());
                var def = db.Levels[i];
                report.AppendLine($"level {i + 1}: {def.DisplayName} ({def.SceneName}) -> {NewMapNames[i]} ({scene})");
                def.DisplayName = NewMapNames[i];
                def.SceneName = scene;
                def.FreeRoam = false;
                def.Night = false;
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
            File.WriteAllText("Temp/levels_new_maps.txt", report.ToString());
            Debug.Log("[GeneratedLevels] new maps for levels 1-10: " + report);
        }

        const string GoalsFile = "Docs/LevelData/level_goals_v3.json";
        [System.Serializable] class GoalRow { public string scene; public string[] models; public int[] counts; }
        [System.Serializable] class GoalFile { public GoalRow[] levels; }

        /// <summary>
        /// The v3 Excel (2026-11-12): five themes, two islands each, in this order as levels 1-10. Levels 11-30
        /// (2026-11-14): four more islands per theme (b-e, other island shapes, item counts copied from the theme's
        /// first two), again two per theme in turn.
        /// </summary>
        static readonly (string scene, string name)[] V3Maps =
        {
            ("L_Map2_A", "Beach Resort"), ("L_Map2a_A", "Beach Resort 2"), ("L_Map5_A", "Zoo Park"), ("L_Map5a_A", "Zoo Park 2"),
            ("L_Map8_A", "Winter Town"), ("L_Map8a_A", "Winter Town 2"), ("L_Map9_A", "Fairytale Castle"), ("L_Map9a_A", "Fairytale Castle 2"),
            ("L_Map10_A", "Amusement Park"), ("L_Map10a_A", "Amusement Park 2"),
            ("L_Map2b_A", "Beach Resort 3"), ("L_Map2c_A", "Beach Resort 4"), ("L_Map5b_A", "Zoo Park 3"), ("L_Map5c_A", "Zoo Park 4"),
            ("L_Map8b_A", "Winter Town 3"), ("L_Map8c_A", "Winter Town 4"), ("L_Map9b_A", "Fairytale Castle 3"), ("L_Map9c_A", "Fairytale Castle 4"),
            ("L_Map10b_A", "Amusement Park 3"), ("L_Map10c_A", "Amusement Park 4"),
            ("L_Map2d_A", "Beach Resort 5"), ("L_Map2e_A", "Beach Resort 6"), ("L_Map5d_A", "Zoo Park 5"), ("L_Map5e_A", "Zoo Park 6"),
            ("L_Map8d_A", "Winter Town 5"), ("L_Map8e_A", "Winter Town 6"), ("L_Map9d_A", "Fairytale Castle 5"), ("L_Map9e_A", "Fairytale Castle 6"),
            ("L_Map10d_A", "Amusement Park 5"), ("L_Map10e_A", "Amusement Park 6"),
        };

        /// <summary>
        /// Levels 1-30 play the v3 maps (V3Maps) with the timer, bots, bot skill and reward of their Excel row (the layout
        /// file carries them); a map not built yet leaves its level as it was. A saved unfinished match is dropped.
        /// </summary>
        /// <summary>
        /// Test level with the design sheet's page-5 data (Docs/LevelData/Test_Sheet5): scene L_Map2t_A, a fixed growth
        /// table for sizes 1-20 and fixed points per item level. Added once at the end of the level list (level 31).
        /// </summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Register Sheet 5 Test Level")]
        static void RegisterSheet5Test()
        {
            const string scene = "L_Map2t_A";
            if (!File.Exists($"{OutFolder}/{scene}.unity")) { Debug.LogError($"[GeneratedLevels] {scene} is not imported yet"); return; }
            var level = JsonUtility.FromJson<GenLevel>(File.ReadAllText(LevelFiles("A_Natural").First(f => f.Replace('\\', '/').Contains("/map02t_"))));
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var def = db.Levels.FirstOrDefault(l => l.SceneName == scene);
            if (def == null) { def = new LevelDef(); db.Levels.Add(def); }
            def.DisplayName = "Test trang 5";
            def.SceneName = scene;
            def.Mode = LevelMode.Classic;
            def.TimeLimit = 300f;   // 5 minutes to try the whole growth table (asked 2026-11-19)
            def.Bots = level.bots;
            def.BotSkill = level.skill;
            def.CoinReward = level.coins;
            def.GoalModels = new List<string> { "seashell_02", "beach_ball_02" };
            def.GoalCounts = new List<int> { 25, 20 };
            def.GrowthPoints = new List<int> { 0, 10, 30, 70, 120, 170, 220, 270, 330, 450, 700, 1000, 1300, 1600, 1900, 2200, 2500, 2800, 3100, 3400 };   // v2 (2026-11-27)
            def.PointLevels = new List<int> { 1, 2, 4, 7, 9, 10, 12, 15 };
            def.PointValues = new List<int> { 1, 2, 3, 5, 7, 8, 10, 13 };
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            File.WriteAllText("Temp/sheet5_level.txt", (db.Levels.IndexOf(def)).ToString());
            Debug.Log($"[GeneratedLevels] sheet 5 test level is level {db.Levels.IndexOf(def) + 1}");
        }

        /// <summary>Puts the sheet 5 test level (L_Map2t_A) first in the level list; the other levels move down one.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Move Sheet 5 Test Level To Level 1")]
        static void MoveSheet5TestFirst()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var def = db.Levels.FirstOrDefault(l => l.SceneName == "L_Map2t_A");
            if (def == null) { Debug.LogError("[GeneratedLevels] the sheet 5 test level is not registered"); return; }
            db.Levels.Remove(def);
            db.Levels.Insert(0, def);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
            File.WriteAllText("Temp/sheet5_level.txt", "0");
            Debug.Log("[GeneratedLevels] sheet 5 test level is now level 1");
        }

        [MenuItem("Tools/Hole Game/Levels/Use V3 Maps For Levels 1-30")]
        static void UseV3Maps()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var layouts = LevelFiles("A_Natural").Select(f => JsonUtility.FromJson<GenLevel>(File.ReadAllText(f))).ToDictionary(SceneNameOf);
            // Win goals of the Excel (Docs/LevelData/excel_goals.py writes them): "eat 25 seashell_02, 20 beach_ball_02".
            var goals = File.Exists(GoalsFile)
                ? JsonUtility.FromJson<GoalFile>(File.ReadAllText(GoalsFile)).levels.ToDictionary(g => g.scene)
                : new Dictionary<string, GoalRow>();
            var report = new StringBuilder();
            for (int i = 0; i < V3Maps.Length; i++)
            {
                var (scene, name) = V3Maps[i];
                if (!File.Exists($"{OutFolder}/{scene}.unity") || !layouts.TryGetValue(scene, out var level)) { report.AppendLine($"level {i + 1}: MISSING {scene}, left as it was"); continue; }
                while (db.Levels.Count <= i) db.Levels.Add(new LevelDef());
                var def = db.Levels[i];
                report.AppendLine($"level {i + 1}: {def.DisplayName} ({def.SceneName}) -> {name} ({scene}), {level.time} s, {level.bots} bots, skill {level.skill}, {level.coins} coins");
                def.DisplayName = name;
                def.SceneName = scene;
                def.Mode = LevelMode.Classic;
                def.FreeRoam = false;
                def.Night = false;
                def.TimeLimit = level.time;
                def.Bots = level.bots;
                def.BotSkill = level.skill;
                def.CoinReward = level.coins;
                def.GoalModels = goals.TryGetValue(scene, out var g) ? new List<string>(g.models) : new List<string>();
                def.GoalCounts = goals.TryGetValue(scene, out g) ? new List<int>(g.counts) : new List<int>();
                report.AppendLine("  goals: " + (def.GoalModels.Count == 0 ? "picked from the map (none in the Excel)"
                    : string.Join(", ", def.GoalModels.Select((m, k) => $"{def.GoalCounts[k]} {m}"))));
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
            File.WriteAllText("Temp/levels_new_maps.txt", report.ToString());
            Debug.Log("[GeneratedLevels] v3 maps for levels 1-30: " + report);
        }

        /// <summary>Growth table v2 of the design sheet (2026-11-27): total points to reach size 1..20.</summary>
        static readonly int[] GrowthV2 = { 0, 10, 30, 70, 120, 170, 220, 270, 330, 450, 700, 1000, 1300, 1600, 1900, 2200, 2500, 2800, 3100, 3400 };
        /// <summary>Growth table v3 of the design sheet, used since 2026-11-30 (the menu below writes it).</summary>
        static readonly int[] GrowthV3 = { 0, 10, 25, 60, 110, 160, 230, 290, 350, 450, 620, 800, 1100, 1350, 1600, 1900, 2200, 2500, 2800, 3100, 3400, 3700, 4000 };
        /// <summary>Round length of every level since 2026-11-30: 4 minutes.</summary>
        const float RoundTime = 240f;
        /// <summary>Points of the sheet's item levels in order (1.1 and 1.2 share the first): 1, 2, 3, 5, 7, 8, 10, 13.</summary>
        static readonly int[] SheetPoints = { 1, 2, 3, 5, 7, 8, 10, 13 };

        /// <summary>
        /// The normal game (asked 2026-11-27): levels 1-30 are the v3 maps in their usual order, no test level, and
        /// every level grows by the v3 table (v2 until 2026-11-30), runs 4 minutes, with each map's item levels worth the sheet's points by rank (its lowest
        /// item level 1 point, the next 2, then 3, 5, 7, 8, 10, 13). Each level keeps its other settings.
        /// </summary>
        [MenuItem("Tools/Hole Game/Levels/Normal Game With Growth V2")]
        static void NormalGameGrowthV2()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var layouts = LevelFiles("A_Natural").Select(f => JsonUtility.FromJson<GenLevel>(File.ReadAllText(f))).ToDictionary(SceneNameOf);
            var report = new StringBuilder();
            var list = new List<LevelDef>();
            foreach (var (scene, name) in V3Maps)
            {
                var def = db.Levels.FirstOrDefault(l => l.SceneName == scene);
                if (def == null || !layouts.TryGetValue(scene, out var level)) { report.AppendLine($"MISSING {scene}"); continue; }
                var levels = level.items.Where(i => !i.prefabId.StartsWith("wall_")).Select(i => Mathf.Max(1, i.level)).Distinct().OrderBy(l => l).ToList();
                def.GrowthPoints = new List<int>(GrowthV3);   // v3 since 2026-11-30 (was v2)
                def.TimeLimit = RoundTime;
                def.PointLevels = levels.Take(SheetPoints.Length).ToList();
                def.PointValues = SheetPoints.Take(def.PointLevels.Count).ToList();
                int total = level.items.Where(i => !i.prefabId.StartsWith("wall_"))
                    .Sum(i => { int k = def.PointLevels.IndexOf(Mathf.Max(1, i.level)); return k >= 0 ? def.PointValues[k] : 1; });
                list.Add(def);
                report.AppendLine($"level {list.Count}: {def.DisplayName} ({scene}), item levels {string.Join("/", def.PointLevels)} = {string.Join("/", def.PointValues)} points, map total {total}");
            }
            var dropped = db.Levels.Where(l => !list.Contains(l)).Select(l => l.SceneName).ToList();
            db.Levels.Clear();
            db.Levels.AddRange(list);
            report.AppendLine("taken off the list: " + (dropped.Count == 0 ? "none" : string.Join(", ", dropped)));
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            MatchSave.Delete();
            File.WriteAllText("Temp/levels_v2.txt", report.ToString());
            Debug.Log("[GeneratedLevels] normal game, growth v2:\n" + report);
        }

        /// <summary>Takes every generated level off the list again.</summary>
        [MenuItem("Tools/Hole Dev/Generated Levels/Unregister All")]
        static void Unregister()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            int removed = db.Levels.RemoveAll(l => GameSetup.FindScenePath(l.SceneName)?.StartsWith(OutFolder + "/") == true);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => !s.path.StartsWith(OutFolder + "/")).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[GeneratedLevels] removed {removed} generated levels from the list");
        }
    }
}
