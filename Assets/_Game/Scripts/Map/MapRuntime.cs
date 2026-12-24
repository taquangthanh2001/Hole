using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoleGame
{
    /// <summary>
    /// Prepares a ripped Hole.io map scene for our gameplay at load time:
    /// ground goes to the stencil-cut Ground layer, FallingObjects become Edibles, stray colliders are disabled.
    /// Works on any map that follows the Arena/{Ground,MapBounds,FallingObjects,SpawnPoints} layout.
    /// </summary>
    public class MapRuntime
    {
        public Transform Arena { get; private set; }
        public float GroundY { get; private set; }
        public Bounds PlayBounds { get; private set; }
        public readonly List<Vector3> SpawnPoints = new List<Vector3>();
        public const string PlayerStartName = "GeneratedPlayerStart", BotStartName = "GeneratedBotStart";
        /// <summary>Only on generated levels: where the first round starts. Respawns still pick a free spot.</summary>
        public Vector3? PlayerStart { get; private set; }

        /// <summary>The level's own start (LevelDef.Spawn), over the map's.</summary>
        public void SetPlayerStart(Vector3 p) { p.y = GroundY; PlayerStart = p; }
        public readonly List<Vector3> BotStarts = new List<Vector3>();
        public readonly List<Edible> Edibles = new List<Edible>();
        public readonly Dictionary<Rigidbody, Edible> ByBody = new Dictionary<Rigidbody, Edible>();
        public int TotalPoints { get; private set; }
        public int TotalScore { get; private set; }
        public readonly List<List<Vector3>> CarPaths = new List<List<Vector3>>();
        public readonly List<List<Vector3>> CharacterPaths = new List<List<Vector3>>();

        /// <summary>
        /// Largest footprint (m, mean of the two ground sides) a small Neon model may have. The model swap fitted
        /// these to whatever large original had no match (fountains, market stalls, lifeguard towers, rocks, dumpsters),
        /// which made bushes and planters 4-5 times their size; anything bigger is shrunk back to this.
        /// </summary>
        static readonly Dictionary<string, float> s_maxFootprint = new Dictionary<string, float>
        {
            { "Neon_bush", 2.2f }, { "Neon_flower_planter", 1.6f }, { "Neon_trash_can", 1.1f }, { "Neon_hydrant", 0.9f },
            { "Neon_bench", 2.2f }, { "Neon_hotdog_cart", 2.6f }, { "Neon_cone_barrier", 1f },
            { "Neon_oak_tree", 4.5f }, { "Neon_pine_tree", 4.5f },
        };

        /// <summary>
        /// The rigged Neon people (Neon_boy, Neon_police_officer) lost their mesh in the level scenes when the rigged
        /// meshes were rebuilt (the scenes kept {fileID: 0}): without it they are invisible and the People goal icon
        /// is blank. Puts the rigged mesh back on every one that has none.
        /// </summary>
        static void FixCharacterMeshes(Scene scene)
        {
            var art = GameArt.I;
            int fixedCount = 0, mismatched = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh) continue;
                    var mesh = smr.name == "Neon_boy" ? art.BoyMesh : smr.name == "Neon_police_officer" ? art.PoliceOfficerMesh : null;
                    if (!mesh) continue;
                    if (smr.bones.Length != mesh.bindposeCount) mismatched++;
                    smr.sharedMesh = mesh;
                    smr.localBounds = mesh.bounds;
                    fixedCount++;
                }
            if (fixedCount > 0) Debug.Log($"[Map] put the rigged mesh back on {fixedCount} characters" + (mismatched > 0 ? $" ({mismatched} with a different bone count)" : ""));
        }

        static Mesh s_seaQuad;

        /// <summary>
        /// 15 level scenes kept their WaterPlane with the water material but lost its mesh ({fileID: 0}): no sea was
        /// drawn, so the land floated over the camera's clear colour and the quay / sea walls built along the coast
        /// hung in the air. The water shader shades by world position, so a big flat quad is all it needs.
        /// </summary>
        static void FixWaterPlanes(Scene scene)
        {
            int fixedCount = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr.sharedMaterial || mr.sharedMaterial.shader.name != "Hole/Water") continue;
                    if (!mr.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh) continue;
                    if (!s_seaQuad)
                    {
                        const float h = 800f;
                        s_seaQuad = new Mesh { name = "SeaQuad" };
                        s_seaQuad.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) };
                        s_seaQuad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
                        s_seaQuad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                        s_seaQuad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                        s_seaQuad.RecalculateBounds();
                    }
                    mf.sharedMesh = s_seaQuad;
                    fixedCount++;
                }
            if (fixedCount > 0) Debug.Log($"[Map] water plane without a mesh: gave {fixedCount} a sea quad");
        }

        static void ClampOversizedProp(Transform root)
        {
            foreach (Transform model in root)
            {
                if (!s_maxFootprint.TryGetValue(model.name, out float max)) continue;
                var renderers = model.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;
                var b = RendererBounds(renderers);
                float footprint = (b.size.x + b.size.z) * 0.5f;
                if (footprint <= max) continue;
                // Shrink about the base centre, so it still stands where the big one stood.
                var basePoint = new Vector3(b.center.x, b.min.y, b.center.z);
                model.localScale *= max / footprint;
                var nb = RendererBounds(renderers);
                model.position += basePoint - new Vector3(nb.center.x, nb.min.y, nb.center.z);
                nb = RendererBounds(renderers);
                // The swap fitted the root's box collider to the big model: fit it to the new size.
                foreach (var box in root.GetComponents<BoxCollider>())
                {
                    box.center = root.InverseTransformPoint(nb.center);
                    var size = root.InverseTransformVector(nb.size);
                    box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                }
                Physics.SyncTransforms();
            }
        }

        static Bounds RendererBounds(Renderer[] renderers)
        {
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        public static MapRuntime Build(Scene scene, Material[] vatMaterials = null)
        {
            var map = new MapRuntime();
            map.FixVertexAnimations(scene, vatMaterials);
            FixCharacterMeshes(scene);
            FixWaterPlanes(scene);
            map.Setup(scene);
            return map;
        }

        static readonly Dictionary<Material, Material> s_staticCopies = new Dictionary<Material, Material>();

        /// <summary>
        /// The original game assigned each character its own vertex-animation atlas from code (lost in the rip),
        /// so many characters share a VAT material whose data belongs to another mesh and explode / flicker.
        /// Re-match by vertex count; characters with no matching atlas are shown in their rest pose.
        /// </summary>
        void FixVertexAnimations(Scene scene, Material[] vatMaterials)
        {
            var byCount = new Dictionary<int, Material>();
            if (vatMaterials != null)
                foreach (var m in vatMaterials)
                    if (m && m.HasProperty("_VATVertexCount")) byCount[Mathf.RoundToInt(m.GetFloat("_VATVertexCount"))] = m;
            int matched = 0, frozen = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mat = r.sharedMaterial;
                    if (!mat || !mat.IsKeywordEnabled("_MS_USE_VAT")) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    int count = mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : -1;
                    if (count == Mathf.RoundToInt(mat.GetFloat("_VATVertexCount"))) { matched++; continue; }
                    if (byCount.TryGetValue(count, out var good)) { r.sharedMaterial = good; matched++; continue; }
                    if (!s_staticCopies.TryGetValue(mat, out var still))
                    {
                        still = new Material(mat) { name = mat.name + "_Static" };
                        still.DisableKeyword("_MS_USE_VAT");
                        s_staticCopies[mat] = still;
                    }
                    r.sharedMaterial = still;
                    frozen++;
                }
            if (matched + frozen > 0) Debug.Log($"[MapRuntime] VAT characters: animated={matched} static={frozen}");
        }

        /// <summary>Hand-made level (Level Designer, Assets/_Game/Levels): keep exactly what the designer placed.</summary>
        public bool IsCustomLevel { get; private set; }

        void Setup(Scene scene)
        {
            IsCustomLevel = scene.path.Contains("/_Game/Levels/");
            var roots = scene.GetRootGameObjects();
            Arena = roots.Select(r => r.name == "Arena" ? r.transform : r.transform.Find("Arena")).FirstOrDefault(a => a);
            if (!Arena)
            {
                Debug.LogError($"[MapRuntime] No Arena in {scene.name}");
                return;
            }

            // 1) Ground collider + ground height.
            var groundCols = Arena.GetComponentsInChildren<Collider>(true)
                .Where(c => c.name == "GroundCollider" && !c.attachedRigidbody)
                // Big city maps also keep a sunken, rotated slab (y -6) for another mode: not the street level.
                .Where(c => c.bounds.max.y > -1f).ToList();
            Bounds gb;
            if (groundCols.Count > 0)
            {
                gb = groundCols[0].bounds;
                foreach (var c in groundCols)
                {
                    c.enabled = true;
                    c.isTrigger = false;
                    c.gameObject.layer = GameLayers.Ground;
                    gb.Encapsulate(c.bounds);
                }
                GroundY = groundCols.Max(c => c.bounds.max.y);
            }
            else
            {
                gb = new Bounds(Vector3.zero, new Vector3(100, 1, 100));
                GroundY = 0;
                var go = new GameObject("GroundCollider(Generated)");
                go.transform.SetParent(Arena, false);
                go.layer = GameLayers.Ground;
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0, -0.5f, 0);
                box.size = new Vector3(400, 1, 400);
                // Cover the whole ground the map draws (the 300 m cities do not fit in 400 m around the origin).
                var tiles = Arena.Find("Ground") ? Arena.Find("Ground").GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                if (tiles.Length > 0)
                {
                    var tb = tiles[0].bounds;
                    foreach (var r in tiles) tb.Encapsulate(r.bounds);
                    box.center = new Vector3(tb.center.x, -0.5f, tb.center.z);
                    box.size = new Vector3(Mathf.Max(400f, tb.size.x + 40f), 1f, Mathf.Max(400f, tb.size.z + 40f));
                    // Play area of a big city: its whole ground (smaller maps keep the old 100 m square).
                    if (tb.size.x > 100f || tb.size.z > 100f) gb = new Bounds(new Vector3(tb.center.x, -0.5f, tb.center.z), new Vector3(tb.size.x, 1f, tb.size.z));
                }
                groundCols.Add(box);
            }

            // Hand-made levels: the ground the designer painted is the whole play area. A huge ground collider
            // supports loose objects anywhere; the walk grid (painted tiles) decides where holes can go.
            if (IsCustomLevel)
            {
                var go = new GameObject("GroundCollider(CustomLevel)");
                go.transform.SetParent(Arena, false);
                go.layer = GameLayers.Ground;
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0, GroundY - 0.5f, 0);
                box.size = new Vector3(4000, 1, 4000);
                groundCols.Add(box);
                gb = box.bounds;
            }

            // Playable area: the original marks it with a SpriteMask (bright area) or a WarningTrigger box.
            Bounds? area = null;
            var mapBoundsRoot = IsCustomLevel ? null : Arena.Find("MapBounds");
            if (mapBoundsRoot)
            {
                var mask = mapBoundsRoot.GetComponentsInChildren<SpriteMask>(true).FirstOrDefault();
                if (mask && mask.bounds.size.x * mask.bounds.size.z > 400f) area = mask.bounds;
                if (area == null)
                {
                    var warn = mapBoundsRoot.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => c.name == "WarningTrigger");
                    if (warn && warn.bounds.size.x * warn.bounds.size.z > 400f) area = warn.bounds;
                }
            }

            // 2) Disable every other static collider (old triggers, tower grounds, kill zones...).
            foreach (var root in roots)
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                    if (!c.attachedRigidbody && !groundCols.Contains(c)) c.enabled = false;

            // 3) Ground visuals -> Ground layer so the stencil pass can cut holes into them.
            var groundRoot = Arena.Find("Ground");
            if (groundRoot)
                foreach (var r in groundRoot.GetComponentsInChildren<Renderer>(true))
                    r.gameObject.layer = GameLayers.Ground;
            var mapBounds = Arena.Find("MapBounds");
            if (mapBounds)
                foreach (var r in mapBounds.GetComponentsInChildren<Renderer>(true))
                    r.gameObject.layer = GameLayers.Ground;
            // Flat decals lying on the ground (no rigidbody, very thin) behave like ground too.
            foreach (var r in Arena.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.layer == GameLayers.Ground || r.GetComponentInParent<Rigidbody>()) continue;
                var b = r.bounds;
                if (b.size.y < 0.25f && b.max.y < GroundY + 0.3f && b.size.x * b.size.z > 1f)
                    r.gameObject.layer = GameLayers.Ground;
            }

            ResolveGroundZFighting();
            BuildWalkGrid();

            // 4) Edibles.
            var falling = Arena.Find("FallingObjects");
            {
                // Every rigidbody in the arena is food: FallingObjects, but also NPC queues under Movables etc.
                var bodies = Arena.Cast<Transform>()
                    .Where(sec => !s_nonEdibleSections.Contains(sec.name) || sec.name == "Movables")
                    .SelectMany(sec => sec.GetComponentsInChildren<Rigidbody>(true));
                var detached = new GameObject("DetachedGround").transform;
                detached.SetParent(Arena, false);
                foreach (var rb in bodies.ToList())
                {
                    if (!rb.gameObject.activeInHierarchy) continue;
                    // Floors baked into prefabs (grass patches, sidewalks) stay as ground when the object is eaten.
                    foreach (var r in rb.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.transform == rb.transform || r.transform.childCount > 0) continue;
                        var fb = r.bounds;
                        if (fb.size.y < 0.35f && fb.size.x * fb.size.z > 2f && fb.max.y < GroundY + 0.5f)
                        {
                            foreach (var c in r.GetComponents<Collider>()) c.enabled = false;
                            r.transform.SetParent(detached, true);
                            r.gameObject.layer = GameLayers.Ground;
                        }
                    }
                    ClampOversizedProp(rb.transform);
                    if (!rb.TryGetComponent<Edible>(out var e)) e = rb.gameObject.AddComponent<Edible>();
                    e.Init(rb);
                    Edibles.Add(e);
                    ByBody[rb] = e;
                    TotalPoints += e.Points; TotalScore += e.Score;
                }
                if (falling) BuildGroups(falling);
            }

            // 4b) Scenery without a rigidbody (crowds, props) gets a kinematic body so it can be eaten too.
            MakeSceneryEdible();

            // 4c) Some maps (tutorial maps especially) have content floating where no ground exists:
            // hide it, it was never meant to be reachable.
            HideOffGroundEdibles();

            // 4d) Props the swap left standing where nothing like them belongs: hydrants in the road, vans on the pavement.
            HideStrayProps();

            // 5) Play area: ground collider footprint, a bit inset.
            var pb = area ?? gb;
            if (area.HasValue)
            {
                // Never larger than the physical ground.
                pb.SetMinMax(Vector3.Max(pb.min, gb.min), Vector3.Min(pb.max, gb.max));
            }
            // ponytail: play area = the whole physical ground, no shrink to the walk grid or to
            // where the edibles are - holes may roam the entire map. Add a shrink back only if
            // holes start wandering into empty void areas that feel broken.
            var inset = 0f;
            PlayBounds = new Bounds(new Vector3(pb.center.x, GroundY, pb.center.z),
                new Vector3(Mathf.Max(4, pb.size.x - inset * 2), 0, Mathf.Max(4, pb.size.z - inset * 2)));

            // 6) Spawn points.
            var spawnRoot = Arena.Find("SpawnPoints");
            if (spawnRoot)
                foreach (var t in spawnRoot.GetComponentsInChildren<Transform>(true))
                    if (t.childCount == 0 && t != spawnRoot && PlayBounds.Contains(new Vector3(t.position.x, GroundY, t.position.z)) && IsOnGround(t.position))
                    {
                        var at = new Vector3(t.position.x, GroundY, t.position.z);
                        SpawnPoints.Add(at);
                        // Generated levels fix who starts where: the start was checked for food and clearance.
                        if (t.name == PlayerStartName) PlayerStart = at;
                        else if (t.name.StartsWith(BotStartName)) BotStarts.Add(at);
                    }
            if (SpawnPoints.Count < 8)
                for (int i = 0; i < 16; i++)
                    SpawnPoints.Add(RandomPointInBounds());

            // 7) Paths for moving cars / pedestrians.
            var movables = Arena.Find("Movables");
            if (movables)
            {
                ReadPaths(movables, "CarPaths", CarPaths);
                ReadPaths(movables, "CharacterPaths", CharacterPaths);
            }

            SetupTraffic();

            // 8) More food: empty lots get buildings cloned from the map's own, then small clusters of props/people/cars.
            FillWithBuildings();
            FillEmptyGround();

            // 9) People: the ripped Animators lost their controllers (T-pose). Give them idle / dance / walk anims.
            AnimateCharacters();
            SetupPanic();
            // Generated maps: one-mesh Hyper3D people and animals wander, hop and run like wind-up toys.
            int critters = CritterLife.SetupAll(this);
            if (critters > 0) Debug.Log($"[MapRuntime] {critters} people and animals come alive");

            // 10) Pieces hanging in the air with nothing under them (decks whose supports are not in the map).
            HideUnsupported();

            // 11) Tall buildings become stacks of floors that crumble into the hole (+1 each).
            SliceBuildings();

            Debug.Log($"[MapRuntime] {scene.name}: edibles={Edibles.Count} buildings={Edibles.Count(e => e.IsBuilding)} points={TotalPoints} score={TotalScore} groundY={GroundY:F2} bounds={PlayBounds.size} spawns={SpawnPoints.Count} carPaths={CarPaths.Count} charPaths={CharacterPaths.Count} movers={m_movers}");
        }

        /// <summary>
        /// Ground tiles, grass patches and decals often lie in exactly the same plane; the original shader
        /// biased them in depth. Lift flat pieces by a few millimetres, smaller pieces on top of bigger ones.
        /// </summary>
        void ResolveGroundZFighting()
        {
            int moved = 0;
            foreach (var r in Arena.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.layer != GameLayers.Ground || r is SpriteRenderer || r is SpriteMask) continue;
                var b = r.bounds;
                if (b.size.y > 0.06f || b.size.x > 400f) continue; // only flat pieces, not water planes
                float area = b.size.x * b.size.z;
                int tier = area > 400f ? 0 : area > 30f ? 1 : area > 8f ? 2 : 3;
                var t = r.transform;
                if (t.childCount > 0) continue;
                t.position += Vector3.up * (0.006f + tier * 0.006f);
                moved++;
            }
            if (moved > 0) Debug.Log($"[MapRuntime] lifted {moved} flat ground pieces to avoid z-fighting");
        }

        void BuildGroups(Transform falling)
        {
            // FallingObjects/<MapName>_FallingObjects/<Category>/<GroupRoot>/.../rigidbody
            var container = falling.childCount == 1 ? falling.GetChild(0) : falling;
            var byRoot = new Dictionary<Transform, EdibleGroup>();
            foreach (var e in Edibles)
            {
                var t = e.transform;
                Transform groupRoot = null;
                while (t && t.parent && t.parent.parent != container && t.parent != container) t = t.parent;
                if (t && t.parent && t.parent.parent == container) groupRoot = t;
                if (!groupRoot || groupRoot == e.transform) continue;
                if (!byRoot.TryGetValue(groupRoot, out var g)) byRoot[groupRoot] = g = new EdibleGroup();
                g.Members.Add(e);
                e.Group = g;
            }
            // Only small clusters (a building's floors, a stack of crates) collapse together;
            // big containers are just folders and must not wake hundreds of bodies at once.
            // A pile made on purpose (Pile_<n>: a pyramid of 14 gift boxes) may be bigger.
            foreach (var kv in byRoot)
                if (kv.Value.Members.Count < 2 || kv.Value.Members.Count > (kv.Key.name.StartsWith("Pile_") ? 20 : 12))
                    foreach (var m in kv.Value.Members) m.Group = null;
        }

        static void ReadPaths(Transform movables, string name, List<List<Vector3>> into)
        {
            var root = movables.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            if (!root) return;
            foreach (Transform spline in root)
            {
                if (spline.GetComponent<RouteSettings>()) continue; // designed routes spawn their own movers
                var pts = spline.Cast<Transform>().Where(c => c.name.StartsWith("CP")).OrderBy(c => c.name).Select(c => c.position).ToList();
                if (pts.Count >= 2) into.Add(pts);
            }
        }

        int m_movers;

        static readonly HashSet<string> s_nonEdibleSections = new HashSet<string>
        {
            "Ground", "MapBounds", "Triggers", "SpawnPoints", "Movables", "Coins", "Gems", "LiveOpsSpawners",
            // Generated levels: the ground model and the edge walls are scenery, never food.
            "GroundModel", "Walls",
            // The finale train and its track: the train is caught only in the finale, never eaten as scenery.
            "FinaleTrain",
        };

        void MakeSceneryEdible()
        {
            int added = 0;
            foreach (Transform section in Arena)
            {
                if (s_nonEdibleSections.Contains(section.name)) continue;
                // Pass 1: flat pieces (grass patches, markings, floor tiles) are ground, never food.
                foreach (var r in section.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is SpriteRenderer || r.GetComponentInParent<Rigidbody>()) continue;
                    var fb = r.bounds;
                    if (fb.size.y < 0.35f && fb.size.x * fb.size.z > 1f) r.gameObject.layer = GameLayers.Ground;
                }
                var done = new HashSet<Transform>();
                foreach (var r in section.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is SpriteRenderer || r is ParticleSystemRenderer || !r.gameObject.activeInHierarchy) continue;
                    if (r.GetComponentInParent<Rigidbody>()) continue;
                    // Flat pieces (grass patches, road markings, floor tiles) are ground, never food.
                    var rb0 = r.bounds;
                    if (r.gameObject.layer == GameLayers.Ground || (rb0.size.y < 0.35f && rb0.size.x * rb0.size.z > 1f))
                    {
                        r.gameObject.layer = GameLayers.Ground;
                        continue;
                    }
                    // Climb to the object's root: stop before reaching a folder that holds many objects.
                    var t = r.transform;
                    while (t.parent && t.parent != section && t.parent.GetComponentsInChildren<Renderer>(true).Length <= 12)
                    {
                        var pb = RendererBounds(t.parent);
                        if (pb.size.x > 25f || pb.size.z > 25f) break;
                        if (t.parent.GetComponentsInChildren<Renderer>(true).Any(x => x.gameObject.layer == GameLayers.Ground)) break;
                        t = t.parent;
                    }
                    if (!done.Add(t) || t.GetComponentInParent<Rigidbody>()) continue;
                    var b = RendererBounds(t);
                    if (b.size.x > 40f || b.size.z > 40f || b.max.y < GroundY + 0.05f) continue;
                    foreach (var c in t.GetComponentsInChildren<Collider>(true)) { c.enabled = true; c.isTrigger = false; }
                    var rb = t.gameObject.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    var e = t.gameObject.AddComponent<Edible>();
                    e.Init(rb);
                    Edibles.Add(e);
                    ByBody[rb] = e;
                    TotalPoints += e.Points; TotalScore += e.Score;
                    added++;
                }
            }
            if (added > 0) Debug.Log($"[MapRuntime] made {added} scenery objects edible");
        }

        static Bounds RendererBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Clone a few cars / pedestrians and send them along the map's paths.</summary>
        void SetupTraffic()
        {
            var vehicles = Edibles.Where(e => IsUnder(e.transform, "Vehicles") && e.Group == null && e.Metric > 1.5f && e.Metric < 6f).ToList();
            var people = Edibles.Where(e => IsUnder(e.transform, "Characters") && e.Group == null && e.Metric < 1.5f).ToList();
            SpawnMovers(CarPaths, vehicles, 22f, 5.5f, 4);
            SpawnMovers(CharacterPaths, people, 9f, 1.4f, 5);
            SpawnDesignedRoutes(vehicles, people);
            StartRouteRiders();
        }

        /// <summary>Placed items that carry their own route (generated levels) start driving it.</summary>
        void StartRouteRiders()
        {
            int started = 0;
            foreach (var rider in Arena.GetComponentsInChildren<RouteRider>(true))
            {
                if (rider.Points.Count < 2 || !rider.TryGetComponent<Edible>(out var e) || !e.Body) continue;
                var pts = new List<Vector3>(rider.Points.Count);
                foreach (var p in rider.Points) pts.Add(new Vector3(p.x, GroundY, p.z));
                var mover = rider.gameObject.AddComponent<PathMover>();
                mover.Init(e, pts, rider.Speed * Random.Range(0.95f, 1.05f), rider.StartIndex, ForwardYawOffset(rider.transform) + rider.YawOffset,
                    rider.Loop, null, rider.BrakeForHoles);
                mover.OnlyMovers = true;   // its road is kept clear: only other movers stop it
                started++;
                m_movers++;
            }
            if (started > 0) Debug.Log($"[MapRuntime] {started} placed items drive their own routes");
        }

        /// <summary>Routes drawn in the Level Designer: evenly spread movers with the route's own settings.</summary>
        void SpawnDesignedRoutes(List<Edible> vehicles, List<Edible> people)
        {
            var routes = Arena.GetComponentsInChildren<RouteSettings>(true);
            if (routes.Length == 0) return;
            var parent = new GameObject("RouteMovers").transform;
            parent.SetParent(Arena, false);
            int spawned = 0;
            foreach (var route in routes)
            {
                var pts = route.Points();
                if (pts.Count < 2) continue;
                bool cars = route.Kind == RouteSettings.RouteKind.Cars;
                var fallback = cars ? vehicles : people;
                var prefabs = route.Prefabs.Where(x => x).ToList();
                if (prefabs.Count == 0 && fallback.Count == 0) continue;

                // Segment lengths so movers start evenly along the whole route.
                int segs = route.Loop ? pts.Count : pts.Count - 1;
                var lengths = new float[segs];
                float total = 0f;
                for (int i = 0; i < segs; i++) total += lengths[i] = Vector3.Distance(pts[i], pts[(i + 1) % pts.Count]);
                for (int k = 0; k < route.Count; k++)
                {
                    float d = total * k / route.Count;
                    int seg = 0;
                    while (seg < segs - 1 && d > lengths[seg]) { d -= lengths[seg]; seg++; }
                    var a = pts[seg];
                    var b = pts[(seg + 1) % pts.Count];
                    var start = Vector3.Lerp(a, b, lengths[seg] > 0.01f ? Mathf.Clamp01(d / lengths[seg]) : 0f);

                    GameObject go;
                    if (prefabs.Count > 0) go = Object.Instantiate(prefabs[Random.Range(0, prefabs.Count)], parent);
                    else
                    {
                        var template = fallback[Random.Range(0, fallback.Count)];
                        go = Object.Instantiate(template.gameObject, parent);
                    }
                    go.name = (prefabs.Count > 0 ? go.name.Replace("(Clone)", "") : go.name) + "_Route";
                    go.SetActive(true);
                    var e = MakeMoverEdible(go);
                    if (!e) { Object.Destroy(go); continue; }
                    // Stand on the ground at the start point.
                    var bounds = e.WorldBounds();
                    float y = GroundY + (go.transform.position.y - bounds.min.y);
                    go.transform.position = new Vector3(start.x, y, start.z);
                    e.Body.position = go.transform.position;
                    e.InvalidateBounds();
                    var mover = go.AddComponent<PathMover>();
                    mover.Init(e, pts, route.Speed * Random.Range(0.9f, 1.1f), seg,
                        ForwardYawOffset(go.transform), route.Loop, start, cars && route.BrakeForHoles);
                    spawned++;
                    m_movers++;
                }
            }
            if (spawned > 0) Debug.Log($"[MapRuntime] designed routes: {routes.Length} routes, {spawned} movers");
        }

        /// <summary>Kinematic body + Edible for an object spawned at runtime (prefab instances have neither).</summary>
        Edible MakeMoverEdible(GameObject go)
        {
            if (!go.TryGetComponent<Rigidbody>(out var rb)) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) { c.enabled = true; c.isTrigger = false; }
            if (!go.TryGetComponent<Edible>(out var e)) e = go.AddComponent<Edible>();
            e.Init(rb);
            Edibles.Add(e);
            ByBody[rb] = e;
            TotalPoints += e.Points; TotalScore += e.Score;
            return e;
        }

        void SpawnMovers(List<List<Vector3>> paths, List<Edible> templates, float spacing, float speed, int maxPerPath)
        {
            if (templates.Count == 0) return;
            foreach (var path in paths)
            {
                float length = 0;
                for (int i = 1; i < path.Count; i++) length += Vector3.Distance(path[i - 1], path[i]);
                int count = Mathf.Clamp(Mathf.RoundToInt(length / spacing), 1, maxPerPath);
                for (int k = 0; k < count; k++)
                {
                    var template = templates[Random.Range(0, templates.Count)];
                    var start = path[(k * path.Count / count) % path.Count];
                    var tb = template.WorldBounds();
                    float floorY = start.y < GroundY + 0.5f ? GroundY : start.y;
                    float y = floorY + (template.transform.position.y - tb.min.y);
                    var clone = Object.Instantiate(template.gameObject, new Vector3(start.x, y, start.z), template.transform.rotation, template.transform.parent);
                    clone.name = template.name + "_Moving";
                    var rb = clone.GetComponent<Rigidbody>();
                    var e = clone.GetComponent<Edible>();
                    e.Init(rb);
                    Edibles.Add(e);
                    ByBody[rb] = e;
                    TotalPoints += e.Points; TotalScore += e.Score;
                    var mover = clone.AddComponent<PathMover>();
                    mover.Init(e, path, speed * Random.Range(0.85f, 1.15f), (k * path.Count / count) % path.Count, ForwardYawOffset(clone.transform));
                    m_movers++;
                }
            }
        }

        static float ForwardYawOffset(Transform t)
        {
            // Toy figures face +Z; their long axis is the arm span.
            if (t.GetComponentInChildren<ToyRig>()) return 0f;
            // Models are authored either along local Z or local X; drive along the long axis.
            var r = t.GetComponentInChildren<MeshFilter>();
            if (!r || !r.sharedMesh) return 0f;
            var b = r.sharedMesh.bounds;
            var sx = Mathf.Abs(r.transform.lossyScale.x) * b.size.x;
            var sz = Mathf.Abs(r.transform.lossyScale.z) * b.size.z;
            var local = Quaternion.Inverse(t.rotation) * r.transform.rotation;
            var longAxis = sx > sz ? local * Vector3.right : local * Vector3.forward;
            return Mathf.Abs(longAxis.x) > Mathf.Abs(longAxis.z) ? 90f : 0f;
        }

        static bool IsUnder(Transform t, string name)
        {
            for (var p = t.parent; p; p = p.parent)
                if (p.name == name) return true;
            return false;
        }

        static string GetPath(Transform t) => t.parent ? GetPath(t.parent) + "/" + t.name : t.name;

        void HideUnsupported()
        {
            Physics.SyncTransforms();
            int mask = (1 << GameLayers.OnGround) | (1 << GameLayers.Ground);
            var hits = new Collider[16];
            int hidden = 0;
            // Repeat: hiding a floating deck can leave things that stood on it unsupported.
            for (int pass = 0; pass < 4; pass++)
            {
                int before = hidden;
                for (int i = Edibles.Count - 1; i >= 0; i--)
                {
                    var e = Edibles[i];
                    if (e.Current != Edible.State.Idle || e.GetComponent<PathMover>()) continue;
                    var b = e.WorldBounds();
                    if (b.min.y < GroundY + 3f) continue;
                    var probe = new Vector3(b.center.x, b.min.y - 0.3f, b.center.z);
                    int n = Physics.OverlapBoxNonAlloc(probe, new Vector3(b.extents.x * 0.8f, 0.4f, b.extents.z * 0.8f), hits, Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
                    bool supported = false;
                    for (int k = 0; k < n && !supported; k++) supported = hits[k].attachedRigidbody != e.Body && hits[k].gameObject.activeInHierarchy;
                    if (supported) continue;
                    e.gameObject.SetActive(false);
                    Edibles.RemoveAt(i);
                    ByBody.Remove(e.Body);
                    TotalPoints -= e.Points; TotalScore -= e.Score;
                    hidden++;
                }
                if (hidden == before) break;
                Physics.SyncTransforms();
            }
            if (hidden > 0) Debug.Log($"[MapRuntime] hid {hidden} objects hanging in the air");
        }

        // ------------------------------------------------------------------ character animation

        void AnimateCharacters()
        {
            var set = CharacterAnimationSet.Current;
            if (!set) { Debug.LogWarning("[MapRuntime] no CharacterAnimationSet in Resources: characters stay in T-pose"); return; }
            int idle = 0, dance = 0, walk = 0;
            foreach (var animator in Arena.GetComponentsInChildren<Animator>(true))
            {
                if (animator.runtimeAnimatorController || !animator.GetComponentInChildren<SkinnedMeshRenderer>(true)) continue;
                RuntimeAnimatorController c;
                if (animator.GetComponentInParent<PathMover>())
                {
                    c = CharacterAnimationSet.Pick(Random.value < set.WalkerRunChance ? set.Run : set.Walk);
                    walk++;
                }
                else if (animator.GetComponentInParent<CharacterBehaviour>() is CharacterBehaviour cb && cb.Style != CharacterStyle.Random
                         && set.ForStyle(cb.Style) is RuntimeAnimatorController chosen)
                {
                    c = chosen;
                    if (cb.Style >= CharacterStyle.Dance) dance++; else idle++;
                }
                else if (IsUnderMatching(animator.transform, "Danc") || Random.value < set.IdleDanceChance)
                {
                    c = CharacterAnimationSet.Pick(set.Dance);
                    dance++;
                }
                else
                {
                    c = CharacterAnimationSet.Pick(set.Idle);
                    idle++;
                }
                CharacterAnimationSet.Apply(animator, c);
            }
            if (idle + dance + walk > 0) Debug.Log($"[MapRuntime] animated characters: idle={idle} dance={dance} walk={walk}");
        }

        /// <summary>Standing people run away from holes that could eat them (designer can switch it off per person).</summary>
        void SetupPanic()
        {
            if (!PanicFlee.Enabled) return;
            int count = 0;
            foreach (var e in Edibles)
            {
                if (!e || !e.gameObject.activeInHierarchy || e.GetComponent<PathMover>() || e.GetComponent<PanicFlee>()) continue;
                var animator = e.GetComponentInChildren<Animator>();
                // Rigged people, or static toy figures that hop by script (Neon set).
                if ((!animator || !animator.isHuman) && !e.GetComponentInChildren<ToyRig>()) continue;
                var cb = e.GetComponentInChildren<CharacterBehaviour>() ?? e.GetComponentInParent<CharacterBehaviour>();
                if (cb && !cb.PanicWhenHoleNear) continue;
                e.gameObject.AddComponent<PanicFlee>().Init(e, this);
                count++;
            }
            if (count > 0) Debug.Log($"[MapRuntime] {count} people will flee from holes");
        }

        static bool IsUnderMatching(Transform t, string part)
        {
            for (var p = t; p; p = p.parent)
                if (p.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // ------------------------------------------------------------------ extra items

        /// <summary>Extra clusters per square metre of free ground (0 = off). Tuned for a dense, "always something to eat" feel.</summary>
        public static float ExtraItemDensity = 0.025f;
        int m_extra;

        /// <summary>Cells under anything standing (edibles and any other visible scenery) plus clear lanes along roads and walkways.</summary>
        bool[] Occupancy()
        {
            var occupied = new bool[m_cells.Length];
            foreach (var r in Arena.GetComponentsInChildren<Renderer>())
            {
                if (r.gameObject.layer == GameLayers.Ground || r is SpriteRenderer || r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                if (b.max.y < GroundY + 0.2f || b.size.x > 200f || b.size.z > 200f) continue;
                Mark(occupied, b, 0.5f);
            }
            // Keep roads and walkways clear: traffic must never be blocked by extra props.
            void MarkPath(List<Vector3> pts, float pad)
            {
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    float len = Vector3.Distance(pts[i], pts[i + 1]);
                    for (float d = 0; d <= len; d += 1f)
                        Mark(occupied, new Bounds(Vector3.Lerp(pts[i], pts[i + 1], len > 0 ? d / len : 0), Vector3.zero), pad);
                }
            }
            foreach (var path in CarPaths) MarkPath(path, 2.5f);
            foreach (var path in CharacterPaths) MarkPath(path, 1.2f);
            foreach (var route in Arena.GetComponentsInChildren<RouteSettings>(true))
                MarkPath(route.Points(), route.Kind == RouteSettings.RouteKind.Cars ? 2.5f : 1.2f);
            return occupied;
        }

        void Mark(bool[] occupied, Bounds b, float pad)
        {
            int x0 = Mathf.FloorToInt((b.min.x - pad - m_gridMin.x) / CellSize), x1 = Mathf.FloorToInt((b.max.x + pad - m_gridMin.x) / CellSize);
            int z0 = Mathf.FloorToInt((b.min.z - pad - m_gridMin.y) / CellSize), z1 = Mathf.FloorToInt((b.max.z + pad - m_gridMin.y) / CellSize);
            for (int z = Mathf.Max(0, z0); z <= Mathf.Min(m_gh - 1, z1); z++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(m_gw - 1, x1); x++)
                    occupied[z * m_gw + x] = true;
        }

        bool Free(bool[] occupied, Bounds b)
        {
            int x0 = Mathf.FloorToInt((b.min.x - m_gridMin.x) / CellSize), x1 = Mathf.FloorToInt((b.max.x - m_gridMin.x) / CellSize);
            int z0 = Mathf.FloorToInt((b.min.z - m_gridMin.y) / CellSize), z1 = Mathf.FloorToInt((b.max.z - m_gridMin.y) / CellSize);
            if (x0 < 0 || z0 < 0 || x1 >= m_gw || z1 >= m_gh) return false;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (!m_cells[z * m_gw + x] || occupied[z * m_gw + x]) return false;
            return PlayBounds.Contains(new Vector3(b.center.x, GroundY, b.center.z));
        }

        int FreeCells(bool[] occupied)
        {
            int free = 0;
            for (int i = 0; i < m_cells.Length; i++) if (m_cells[i] && !occupied[i]) free++;
            return free;
        }

        /// <summary>Makes a scene object built at runtime (sea wall) edible: kinematic body, Edible, registered.</summary>
        public Edible AddEdible(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var e = go.AddComponent<Edible>();
            e.Init(rb);
            Edibles.Add(e);
            ByBody[rb] = e;
            TotalPoints += e.Points; TotalScore += e.Score;
            return e;
        }

        /// <summary>Copies an edible standing on the ground to pos (yaw in 90° steps) and registers it.</summary>
        Edible Place(Edible template, Vector3 pos, float yaw, Transform parent, string suffix)
        {
            var tb = template.WorldBounds();
            // Keep the template's pivot-to-bottom offset so it stands on the ground.
            var pivotOffset = Quaternion.Euler(0, yaw, 0) * (template.transform.position - new Vector3(tb.center.x, tb.min.y, tb.center.z));
            var go = Object.Instantiate(template.gameObject, new Vector3(pos.x, GroundY, pos.z) + pivotOffset, Quaternion.Euler(0, yaw, 0) * template.transform.rotation, parent);
            go.name = template.name + suffix;
            go.SetActive(true);
            var rb = go.GetComponent<Rigidbody>();
            var e = go.GetComponent<Edible>();
            e.Init(rb);
            e.Group = null;
            Edibles.Add(e);
            ByBody[rb] = e;
            TotalPoints += e.Points; TotalScore += e.Score;
            return e;
        }

        // ------------------------------------------------------------------ long play: more buildings, floors

        /// <summary>Share of the free ground (after roads and walkways) that extra buildings may cover.</summary>
        public static float ExtraBuildingCoverage = 0.45f;
        const float BuildingGap = 2f;
        /// <summary>Gap between the buildings of one extra row.</summary>
        const float RowGap = 1.2f;

        /// <summary>True when a part of the edible (its own name or a model under it) contains one of the words.</summary>
        static bool HasPart(Edible e, params string[] words)
        {
            foreach (var t in e.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name.ToLowerInvariant();
                foreach (var w in words) if (n.Contains(w)) return true;
            }
            return false;
        }

        /// <summary>
        /// Empty lots (lawns, bare ground) get copies of the map's own buildings, so a big hole still finds a city to
        /// eat late in a long round (reference video: wall-to-wall blocks).
        /// </summary>
        void FillWithBuildings()
        {
            if (!m_hasGrid || ExtraBuildingCoverage <= 0f || IsCustomLevel) return;
            // A gas station belongs on its own corner, not in a row of houses.
            var templates = Edibles.Where(e => e.IsBuilding && e.gameObject.activeInHierarchy && !e.GetComponentInChildren<SkinnedMeshRenderer>() && !HasPart(e, "gas_station"))
                .Where(e => { var b = e.WorldBounds(); return b.min.y < GroundY + 0.3f && b.size.y > 4f && Mathf.Max(b.size.x, b.size.z) < 16f; })
                .ToList();
            if (templates.Count == 0) return;
            var occupied = Occupancy();
            float budget = FreeCells(occupied) * CellSize * CellSize * ExtraBuildingCoverage;
            var parent = new GameObject("ExtraBuildings").transform;
            parent.SetParent(Arena, false);
            int placed = 0;
            for (int tries = 0; budget > 0f && tries < 3000; tries++)
            {
                var pos = RandomPointInBounds();
                // The nearest building's kind, so the new row matches its block (no house among the offices).
                var template = templates.OrderBy(e => (e.transform.position - pos).sqrMagnitude).First();
                var tb = template.WorldBounds();
                float yaw = Random.Range(0, 4) * 90f;
                bool swap = Mathf.RoundToInt(yaw / 90f) % 2 == 1;
                var size = swap ? new Vector3(tb.size.z, tb.size.y, tb.size.x) : tb.size;
                // A short street of the same building side by side (longest row that fits), not scattered singles.
                bool alongX = Random.value < 0.5f;
                var step = alongX ? new Vector3(size.x + RowGap, 0f, 0f) : new Vector3(0f, 0f, size.z + RowGap);
                for (int count = Random.Range(2, 5); count >= 1; count--)
                {
                    var row = new Bounds(new Vector3(pos.x, GroundY + size.y * 0.5f, pos.z) + step * ((count - 1) * 0.5f), size + step * (count - 1));
                    row.Expand(new Vector3(BuildingGap * 2f, 0f, BuildingGap * 2f));
                    if (!Free(occupied, row)) continue;
                    for (int k = 0; k < count; k++)
                    {
                        var e = Place(template, pos + step * k, yaw, parent, "_Extra");
                        Mark(occupied, e.WorldBounds(), BuildingGap);
                        budget -= size.x * size.z;
                        placed++;
                    }
                    break;
                }
            }
            if (placed > 0) Debug.Log($"[MapRuntime] added {placed} extra buildings");
        }

        void SliceBuildings()
        {
            int sliced = 0, floors = 0;
            foreach (var e in Edibles.ToList())
            {
                if (!e || !e.gameObject.activeInHierarchy || e.Current != Edible.State.Idle) continue;
                int n = BuildingSlicer.FloorsFor(e);
                if (n == 0) continue;
                var parts = BuildingSlicer.Slice(e, n);
                if (parts == null || parts.Count == 0) continue;
                // Same growth as the whole building, +1 score per floor.
                int share = Mathf.Max(1, Mathf.RoundToInt(e.Points / (float)parts.Count));
                // A wider balcony or roof floor must not stay too big (and see-through) once the floor under it is gone.
                float metric = parts.Min(p => p.Metric);
                // Separate parts (plane, cabins) keep their own size and rewards; floors share the building's.
                bool separate = parts[0].Group == null;
                // A fixed points table (design sheet test level): the floors add up to exactly the item's points.
                bool exact = Edible.FixedItemPoints != null && e.Points >= parts.Count;
                for (int k = 0; k < parts.Count; k++)
                {
                    var part = parts[k];
                    if (!separate)
                    {
                        part.SetMetric(metric);
                        part.SetRewards(exact ? e.Points / parts.Count + (k < e.Points % parts.Count ? 1 : 0) : share, 1);
                    }
                    Edibles.Add(part);
                    ByBody[part.Body] = part;
                    TotalPoints += part.Points; TotalScore += part.Score;
                }
                if (e.Group != null) e.Group.Members.Remove(e);
                Edibles.Remove(e);
                ByBody.Remove(e.Body);
                TotalPoints -= e.Points; TotalScore -= e.Score;
                e.gameObject.SetActive(false);
                Object.Destroy(e.gameObject);
                sliced++;
                floors += parts.Count;
            }
            if (sliced > 0) Debug.Log($"[MapRuntime] sliced {sliced} buildings into {floors} floors");
        }

        void FillEmptyGround()
        {
            if (!m_hasGrid || ExtraItemDensity <= 0f || IsCustomLevel) return;
            // Extra food only where a park would have it: lawns get short rows of bushes, planters and trees.
            // Roads, pavements, parking lots and courts keep what the map put there (grids of bins and benches
            // scattered over the pavement read as litter, cars on a lawn as a mistake).
            var templates = Edibles.Where(e => e.gameObject.activeInHierarchy && e.Group == null && !e.GetComponent<PathMover>()
                                               && e.Metric > 0.3f && e.Metric < 4.5f
                                               && HasPart(e, "neon_bush", "neon_flower_planter", "neon_oak_tree", "neon_pine_tree"))
                .Where(e => { var b = e.WorldBounds(); return b.min.y < GroundY + 0.3f && b.size.y < 6f; })
                .GroupBy(e => e.NeonModel).Select(g => g.First())
                .ToList();
            if (templates.Count == 0) { Debug.Log("[MapRuntime] park extras: no park templates"); return; }

            var occupied = Occupancy();
            void Mark(Bounds b, float pad) => this.Mark(occupied, b, pad);
            bool Free(Bounds b) => this.Free(occupied, b);

            KindAt(Vector3.zero);   // builds the tile list
            var parks = m_groundKinds.Where(g => g.Kind == GroundKind.Park).Select(g => g.B).ToList();
            float parkArea = parks.Sum(b => b.size.x * b.size.z);
            if (parks.Count == 0) return;
            int clusters = Mathf.RoundToInt(parkArea * ExtraItemDensity);
            var parent = new GameObject("ExtraItems").transform;
            parent.SetParent(Arena, false);
            for (int c = 0, tries = 0; c < clusters && tries < clusters * 20; tries++)
            {
                // A random spot on a lawn (tiles picked by area).
                float pick = Random.value * parkArea;
                var tile = parks[parks.Count - 1];
                foreach (var b in parks) { pick -= b.size.x * b.size.z; if (pick <= 0f) { tile = b; break; } }
                var center = new Vector3(Random.Range(tile.min.x, tile.max.x), GroundY, Random.Range(tile.min.z, tile.max.z));
                if (KindAt(center) != GroundKind.Park) continue;
                var template = templates[Random.Range(0, templates.Count)];
                var tb = template.WorldBounds();
                float yaw = Random.Range(0, 4) * 90f;
                var rot = Quaternion.Euler(0, yaw, 0) * template.transform.rotation;
                bool swap = Mathf.RoundToInt(yaw / 90f) % 2 == 1;
                var size = swap ? new Vector3(tb.size.z, tb.size.y, tb.size.x) : tb.size;
                // A short row of the same thing, like a planted hedge.
                bool alongX = Random.value < 0.5f;
                var step = alongX ? new Vector3(size.x + 1f, 0f, 0f) : new Vector3(0f, 0f, size.z + 1f);
                int count = Random.Range(2, 4), placed = 0;
                for (int k = 0; k < count; k++)
                {
                    var pos = center + step * k;
                    var footprint = new Bounds(new Vector3(pos.x, GroundY + size.y * 0.5f, pos.z), size);
                    if (KindAt(pos) != GroundKind.Park || !Free(footprint)) break;
                    var pivotOffset = Quaternion.Euler(0, yaw, 0) * (template.transform.position - new Vector3(tb.center.x, tb.min.y, tb.center.z));
                    var go = Object.Instantiate(template.gameObject, new Vector3(pos.x, GroundY, pos.z) + pivotOffset, rot, parent);
                    go.name = template.name + "_Extra";
                    go.SetActive(true);
                    var rb = go.GetComponent<Rigidbody>();
                    var e = go.GetComponent<Edible>();
                    e.Init(rb);
                    Edibles.Add(e);
                    ByBody[rb] = e;
                    TotalPoints += e.Points; TotalScore += e.Score;
                    Mark(e.WorldBounds(), 0.5f);
                    placed++;
                }
                if (placed > 0) { c++; m_extra += placed; }
            }
            Debug.Log($"[MapRuntime] park extras: {m_extra} items in {clusters} clusters ({templates.Count} kinds, {parkArea:F0} m² of park)");
        }

        // ------------------------------------------------------------------ ground kinds

        public enum GroundKind { None, Road, Pavement, Park, Parking, Court }

        List<(Bounds B, GroundKind Kind)> m_groundKinds;

        /// <summary>Kind of a ground tile from its name (the city maps are painted from named tiles: Straight, Crosswalk, Sidewalk, Park...).</summary>
        static GroundKind KindOf(string name)
        {
            var n = name.ToLowerInvariant();
            if (n.Contains("parking")) return GroundKind.Parking;
            if (n.Contains("tennis") || n.Contains("basket") || n.Contains("court") || n.Contains("football") || n.Contains("soccer")) return GroundKind.Court;
            if (n.Contains("park") || n.Contains("grass") || n.Contains("lawn")) return GroundKind.Park;
            if (n.Contains("straight") || n.Contains("crosswalk") || n.Contains("road") || n.Contains("intersection") || n.Contains("curve")
                || n.Contains("turn") || n.Contains("junction") || n.Contains("roundabout") || n.Contains("street")) return GroundKind.Road;
            if (n.Contains("sidewalk") || n.Contains("pavement") || n.Contains("blank") || n.Contains("plaza")) return GroundKind.Pavement;
            return GroundKind.None;
        }

        /// <summary>The kind of the topmost flat ground tile under p (None where the map has no named tiles).</summary>
        public GroundKind KindAt(Vector3 p)
        {
            if (m_groundKinds == null)
            {
                m_groundKinds = new List<(Bounds, GroundKind)>();
                foreach (Transform section in Arena)
                    foreach (var r in section.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.gameObject.layer != GameLayers.Ground || !r.gameObject.activeInHierarchy) continue;
                        var b = r.bounds;
                        if (b.size.y > 1f || b.size.x > 120f || b.size.z > 120f) continue;
                        var kind = KindOf(r.name);
                        if (kind != GroundKind.None) m_groundKinds.Add((b, kind));
                    }
            }
            var result = GroundKind.None;
            float top = float.NegativeInfinity;
            foreach (var (b, kind) in m_groundKinds)
            {
                if (b.max.y <= top || p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                top = b.max.y;
                result = kind;
            }
            return result;
        }

        static readonly string[] s_vehicleModels = { "Neon_sedan", "Neon_taxi", "Neon_van", "Neon_police", "Neon_bus", "Neon_fire_truck" };
        static readonly string[] s_peopleModels = { "Neon_boy", "Neon_police_officer" };

        /// <summary>
        /// Swapped props that ended up somewhere they make no sense: street furniture standing in the road or on a
        /// sports court, parked cars on the pavement or a lawn. Moving traffic and people are left alone.
        /// </summary>
        void HideStrayProps()
        {
            int hidden = 0;
            foreach (var e in Edibles.ToList())
            {
                var model = e.NeonModel;
                if (model == null || e.IsBuilding || e.GetComponent<PathMover>() || System.Array.IndexOf(s_peopleModels, model) >= 0) continue;
                var kind = KindAt(e.WorldBounds().center);
                bool vehicle = System.Array.IndexOf(s_vehicleModels, model) >= 0;
                bool stray = vehicle ? kind == GroundKind.Pavement || kind == GroundKind.Park || kind == GroundKind.Court
                                     : kind == GroundKind.Road || kind == GroundKind.Court || kind == GroundKind.Parking;
                if (!stray) continue;
                Hide(e);
                hidden++;
            }
            if (hidden > 0) Debug.Log($"[MapRuntime] hid {hidden} props standing where they do not belong");
        }

        /// <summary>Takes an idle edible off the map (deactivated, no longer counted).</summary>
        public void Hide(Edible e)
        {
            if (e.Group != null) e.Group.Members.Remove(e);
            e.gameObject.SetActive(false);
            Edibles.Remove(e);
            ByBody.Remove(e.Body);
            TotalPoints -= e.Points; TotalScore -= e.Score;
        }

        public Vector3 RandomPointInBounds()
        {
            var b = PlayBounds;
            Vector3 p = b.center;
            for (int i = 0; i < 40; i++)
            {
                p = new Vector3(Random.Range(b.min.x, b.max.x), GroundY, Random.Range(b.min.z, b.max.z));
                if (IsOnGround(p)) return p;
            }
            return p;
        }

        // ------------------------------------------------------------------ walkable ground grid

        const float CellSize = 1f;
        bool[] m_cells;
        int m_gw, m_gh;
        Vector2 m_gridMin, m_gridMax;
        bool m_hasGrid;

        /// <summary>Every visible ground cell, islands included (the walk grid keeps only the main area). Used for water shores.</summary>
        public bool[] LandCells { get; private set; }
        public int LandWidth { get; private set; }
        public int LandHeight { get; private set; }
        public Vector2 LandMin { get; private set; }
        public const float LandCellSize = CellSize;

        void BuildWalkGrid()
        {
            var groundRoot = Arena.Find("Ground");
            if (!groundRoot) { Debug.Log("[MapRuntime] walk grid: no Arena/Ground"); return; }
            var rends = groundRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && !(r is SpriteRenderer)).ToList();
            var rects = rends.Select(r => r.bounds)
                .Where(b => b.size.x < 300f && b.size.z < 300f && b.size.x * b.size.z > 0.5f && b.max.y > GroundY - 1.5f)
                .ToList();
            // 2026-12-21: the remade grounds (ThemeFix mapNN, one mesh of 300-480 m) were left out by the size limit above
            // (meant for the 1600 m sea), so the grid only had the old strips: on Map 9 a hundred items on the island,
            // knight statues among them, were hidden as "outside the ground". Such a mesh is laid into the grid by its
            // own upward faces, so the grid follows the island's real outline.
            var meshes = new List<(Vector3[] v, int[] t)>();
            // The remade ground sits in Arena/GroundModel (next to the sea plane), not under Arena/Ground.
            var model = Arena.Find("GroundModel");
            var big = model ? rends.Concat(model.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy)) : rends;
            foreach (var r in big)
            {
                var b = r.bounds;
                if (b.size.x < 300f && b.size.z < 300f) continue;
                if (b.size.x > 1000f || b.size.z > 1000f || b.max.y < GroundY - 1.5f) continue;
                var mf = r.GetComponent<MeshFilter>();
                var mesh = mf ? mf.sharedMesh : null;
                if (!mesh || !mesh.isReadable) continue;
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++) v[i] = r.transform.TransformPoint(v[i]);
                meshes.Add((v, mesh.triangles));
                rects.Add(b);
            }
            if (rects.Count == 0) { Debug.Log($"[MapRuntime] walk grid: no usable ground renderers ({groundRoot.GetComponentsInChildren<Renderer>(true).Length} under Ground)"); return; }
            m_gridMin = new Vector2(rects.Min(b => b.min.x), rects.Min(b => b.min.z));
            m_gridMax = new Vector2(rects.Max(b => b.max.x), rects.Max(b => b.max.z));
            m_gw = Mathf.CeilToInt((m_gridMax.x - m_gridMin.x) / CellSize) + 1;
            m_gh = Mathf.CeilToInt((m_gridMax.y - m_gridMin.y) / CellSize) + 1;
            if ((long)m_gw * m_gh > 4_000_000) { Debug.Log($"[MapRuntime] walk grid: too big {m_gw}x{m_gh} ({m_gridMin} .. {m_gridMax})"); return; }
            m_cells = new bool[m_gw * m_gh];
            foreach (var b in rects)
            {
                if (b.size.x >= 300f || b.size.z >= 300f) continue;   // a big ground mesh: laid in by its faces below
                int x0 = Mathf.FloorToInt((b.min.x - m_gridMin.x) / CellSize), x1 = Mathf.FloorToInt((b.max.x - m_gridMin.x) / CellSize);
                int z0 = Mathf.FloorToInt((b.min.z - m_gridMin.y) / CellSize), z1 = Mathf.FloorToInt((b.max.z - m_gridMin.y) / CellSize);
                for (int z = Mathf.Max(0, z0); z <= Mathf.Min(m_gh - 1, z1); z++)
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(m_gw - 1, x1); x++)
                        m_cells[z * m_gw + x] = true;
            }
            foreach (var (v, tris) in meshes)
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    Vector3 a = v[tris[i]], b = v[tris[i + 1]], c = v[tris[i + 2]];
                    if (Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) < 0.3f) continue;     // sides of the island
                    if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < GroundY - 1.5f) continue;            // under the sea
                    int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - m_gridMin.x) / CellSize));
                    int x1 = Mathf.Min(m_gw - 1, Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - m_gridMin.x) / CellSize));
                    int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - m_gridMin.y) / CellSize));
                    int z1 = Mathf.Min(m_gh - 1, Mathf.FloorToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - m_gridMin.y) / CellSize));
                    for (int z = z0; z <= z1; z++)
                        for (int x = x0; x <= x1; x++)
                        {
                            if (m_cells[z * m_gw + x]) continue;
                            var p = new Vector2(m_gridMin.x + (x + 0.5f) * CellSize, m_gridMin.y + (z + 0.5f) * CellSize);
                            if (InTriangle(p, new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(c.x, c.z))) m_cells[z * m_gw + x] = true;
                        }
                }
            LandCells = (bool[])m_cells.Clone();
            LandWidth = m_gw;
            LandHeight = m_gh;
            LandMin = m_gridMin;
            KeepLargestGroundArea();
            m_hasGrid = true;
        }

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>Islands cut off by water would trap holes: keep only the biggest connected ground area.</summary>
        void KeepLargestGroundArea()
        {
            var label = new int[m_cells.Length];
            var sizes = new List<int> { 0 };
            var stack = new Stack<int>();
            for (int start = 0; start < m_cells.Length; start++)
            {
                if (!m_cells[start] || label[start] != 0) continue;
                int id = sizes.Count, count = 0;
                label[start] = id;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    int c = stack.Pop();
                    count++;
                    int x = c % m_gw, z = c / m_gw;
                    void Visit(int nx, int nz)
                    {
                        if (nx < 0 || nz < 0 || nx >= m_gw || nz >= m_gh) return;
                        int n = nz * m_gw + nx;
                        if (m_cells[n] && label[n] == 0) { label[n] = id; stack.Push(n); }
                    }
                    Visit(x + 1, z); Visit(x - 1, z); Visit(x, z + 1); Visit(x, z - 1);
                }
                sizes.Add(count);
            }
            if (sizes.Count <= 2) return;
            int best = 1;
            for (int i = 2; i < sizes.Count; i++) if (sizes[i] > sizes[best]) best = i;
            // An island cut into pieces by water channels (Map 2's leaf, 2026-12-03) keeps every big piece: at least a
            // fifth of the largest. Stray bits of ground far off stay out.
            var keep = new bool[sizes.Count];
            for (int i = 1; i < sizes.Count; i++) keep[i] = sizes[i] * 5 >= sizes[best];
            int minX = int.MaxValue, minZ = int.MaxValue, maxX = -1, maxZ = -1;
            for (int c = 0; c < m_cells.Length; c++)
            {
                m_cells[c] = keep[label[c]];
                if (!m_cells[c]) continue;
                int x = c % m_gw, z = c / m_gw;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minZ = Mathf.Min(minZ, z); maxZ = Mathf.Max(maxZ, z);
            }
            var origin = m_gridMin;
            m_gridMax = origin + new Vector2((maxX + 1) * CellSize, (maxZ + 1) * CellSize);
            m_gridMin = origin + new Vector2(minX * CellSize, minZ * CellSize);
            // Re-base indices so IsOnGround keeps working with the shrunken min corner.
            int ox = minX, oz = minZ, nw = maxX - minX + 1, nh = maxZ - minZ + 1;
            var cells = new bool[nw * nh];
            for (int z = 0; z < nh; z++)
                for (int x = 0; x < nw; x++)
                    cells[z * nw + x] = m_cells[(z + oz) * m_gw + (x + ox)];
            m_cells = cells;
            m_gw = nw;
            m_gh = nh;
        }

        /// <summary>True if there is visible ground under this point (always true when the map has no grid).</summary>
        public bool IsOnGround(Vector3 p)
        {
            if (!m_hasGrid) return true;
            int x = Mathf.FloorToInt((p.x - m_gridMin.x) / CellSize);
            int z = Mathf.FloorToInt((p.z - m_gridMin.y) / CellSize);
            if (x < 0 || z < 0 || x >= m_gw || z >= m_gh) return false;
            return m_cells[z * m_gw + x];
        }

        void HideOffGroundEdibles()
        {
            if (!m_hasGrid) return;
            int hidden = 0;
            for (int i = Edibles.Count - 1; i >= 0; i--)
            {
                var e = Edibles[i];
                var c = e.WorldBounds().center;
                // The edge walls of generated maps stand on the shore on purpose, half over the sea, and boats run on
                // the water channels (2026-12-03).
                if (IsOnGround(c) || e.name.StartsWith("wall_") || e.GetComponent<RouteRider>()) continue;
                if (hidden < 10) Debug.Log($"[MapRuntime] off the ground: {e.name} at {c}");
                e.gameObject.SetActive(false);
                Edibles.RemoveAt(i);
                ByBody.Remove(e.Body);
                TotalPoints -= e.Points; TotalScore -= e.Score;
                hidden++;
            }
            if (hidden > 0) Debug.Log($"[MapRuntime] hid {hidden} objects floating outside the ground");
        }

        /// <summary>
        /// Free roam: on maps with a sea, the play area grows over the water, the dimmed out-of-bounds overlay is
        /// switched off and the sea joins the Ground layer so holes cut through it too. Maps without water keep
        /// their play area (past it there is only void).
        /// </summary>
        public void EnableFreeRoam()
        {
            if (!Arena) return;
            Bounds? water = null;
            foreach (var root in Arena.gameObject.scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.sharedMaterial || r.sharedMaterial.shader.name != "Hole/Water") continue;
                    r.gameObject.layer = GameLayers.Ground;
                    if (water.HasValue) { var w = water.Value; w.Encapsulate(r.bounds); water = w; }
                    else water = r.bounds;
                }

            if (!water.HasValue)
            {
                Debug.Log("[MapRuntime] free roam: no sea on this map, play area unchanged");
                return;
            }
            var mapBounds = Arena.Find("MapBounds");
            if (mapBounds)
                foreach (var r in mapBounds.GetComponentsInChildren<Renderer>(true))
                    // The sea plane lives under MapBounds too: only the dimming overlay goes.
                    if (!r.sharedMaterial || r.sharedMaterial.shader.name != "Hole/Water") r.enabled = false;

            var b = PlayBounds;
            {
                // Huge sea planes would let a hole sail off for minutes: keep it within 80 m of the land.
                var w = water.Value;
                var min = Vector3.Max(w.min, b.min - new Vector3(80f, 0f, 80f));
                var max = Vector3.Min(w.max, b.max + new Vector3(80f, 0f, 80f));
                // Never smaller than before (a pond inside the map must not shrink the play area).
                b.SetMinMax(Vector3.Min(b.min, new Vector3(min.x + 3f, b.min.y, min.z + 3f)), Vector3.Max(b.max, new Vector3(max.x - 3f, b.max.y, max.z - 3f)));
            }
            PlayBounds = b;
            Debug.Log($"[MapRuntime] free roam: play area {PlayBounds.size}");
        }

        public Vector3 Clamp(Vector3 p, float margin)
        {
            var b = PlayBounds;
            p.x = Mathf.Clamp(p.x, b.min.x + margin, b.max.x - margin);
            p.z = Mathf.Clamp(p.z, b.min.z + margin, b.max.z - margin);
            p.y = GroundY;
            return p;
        }
    }
}
