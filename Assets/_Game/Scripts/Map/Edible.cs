using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// An object a hole can swallow. Starts kinematic (cheap, static); wakes into physics when a hole
    /// grabs it or when something under it was eaten.
    /// </summary>
    public class Edible : MonoBehaviour
    {
        public enum State { Idle, Loose, Falling, Eaten }

        public Rigidbody Body { get; private set; }
        public State Current { get; private set; } = State.Idle;
        /// <summary>Footprint size used to decide which hole sizes can swallow it.</summary>
        public float Metric { get; private set; }
        /// <summary>Diagonal of its collider footprint: the opening this object needs to drop through lying flat.</summary>
        public float FitSize { get; private set; }
        /// <summary>Item level (1-8) on generated levels, 0 elsewhere. A hole of size k eats levels 1..k there.</summary>
        public int ItemLevel { get; private set; }
        /// <summary>True for building pieces (floors, roofs, towers): they need one hole size more than their footprint.</summary>
        public bool IsBuilding { get; private set; }
        /// <summary>What the hole's capacity is compared with to decide if it can swallow this.</summary>
        public float SwallowSize => IsBuilding ? Metric + BuildingExtraSize : IsTree ? Mathf.Min(Metric, TreeSwallowSize) : Metric;

        /// <summary>True for trees: their wide canopy would otherwise keep them out of reach until size ~9.</summary>
        public bool IsTree { get; private set; }
        /// <summary>Largest swallow size a tree counts as: the capacity of a size 4 hole (2 × 1.83 radius × 0.95 = 3.48).</summary>
        public static float TreeSwallowSize = 3.4f;
        static readonly string[] s_trees = { "Neon_oak_tree", "Neon_pine_tree" };

        /// <summary>Extra capacity a building needs: one hole size step (2 × 0.31 radius / 0.95 capacity factor).</summary>
        public static float BuildingExtraSize = 0.65f;
        static readonly string[] s_buildingWords =
            { "building", "appartment", "apartment", "house", "tower", "skyscraper", "store", "shop", "office", "hotel", "hospital", "school", "church", "station" };
        /// <summary>Growth XP: bigger objects make the hole grow faster.</summary>
        public int Points { get; private set; }
        /// <summary>Score shown as "+N" and counted towards the level goal (reference video: almost everything is +1).</summary>
        public int Score { get; private set; }
        public Hole Owner { get; private set; }
        public float FallStartTime { get; private set; }
        public EdibleGroup Group { get; set; }
        /// <summary>Parts hanging on this one (Ferris wheel cabins): they drop off when it starts to fall.</summary>
        public List<Edible> DropOnFall { get; set; }
        /// <summary>Held up by something that moves it (a ferris wheel's cabin, FerrisSpin): never dropped for having
        /// nothing under it (2026-12-04, a cabin fell off a turning wheel at its side).</summary>
        public bool Carried { get; set; }
        /// <summary>A part that hangs on another and drops off with it (cabin, carousel horse): small, but at its ride's level.</summary>
        public bool DropsOff { get; set; }
        /// <summary>Name and spawn position, set when the map is built: finds this item again in a match save.</summary>
        public string SaveKey { get; set; }

        public static event System.Action<Edible> FallingStarted;

        /// <summary>Footprint below which an object scores +1, and below which it scores +2 (otherwise +3).</summary>
        public static float SmallScoreMetric = 4f, LargeScoreMetric = 9f;
        /// <summary>Item level -> points, for a level with a fixed points table (LevelDef.PointLevels); null: points from size.</summary>
        public static System.Collections.Generic.Dictionary<int, int> FixedItemPoints;

        Collider[] m_colliders;
        /// <summary>This object's own colliders (for collision exceptions with a hole's rim).</summary>
        public Collider[] Colliders => m_colliders;
        /// <summary>The hole whose rim this object passes through while it drops straight in (see HoleManager).</summary>
        public Hole PassesRimOf { get; set; }
        /// <summary>Seconds it has sat on the hole's edge, its middle over the opening, without dropping (HoleManager).</summary>
        [System.NonSerialized] public float RimStall;
        /// <summary>Seconds it has sat on one side of the edge, its middle over the opening, not dropping (HoleManager).</summary>
        [System.NonSerialized] public float EdgeStall;
        /// <summary>HoleManager: which hole walls this was last set to touch or ignore while falling (0: not set yet).</summary>
        [System.NonSerialized] public int WallKey;
        Bounds m_cachedBounds;
        bool m_boundsValid;

        public void Init(Rigidbody rb)
        {
            Body = rb;
            // Some map pieces come with a damping of 100: they would sink through the air at a tenth of a metre a second.
            rb.linearDamping = Mathf.Min(rb.linearDamping, MaxLinearDamping);
            m_colliders = System.Array.FindAll(GetComponentsInChildren<Collider>(true), c => c.attachedRigidbody == rb || c.GetComponentInParent<Rigidbody>() == rb);
            if (m_colliders.Length == 0)
            {
                var b = RendererBoundsLocal();
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = Vector3.Max(b.size, Vector3.one * 0.2f);
                m_colliders = new Collider[] { box };
            }
            foreach (var c in m_colliders) c.isTrigger = false;

            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.maxDepenetrationVelocity = 3f;
            GameLayers.SetLayerRecursive(gameObject, GameLayers.OnGround);

            var wb = WorldBounds();
            float a = wb.size.x, c2 = wb.size.z;
            Metric = (Mathf.Max(a, c2) + Mathf.Min(a, c2)) * 0.5f;
            // Generated levels (size k eats item level k): the object's own footprint, whatever way it is turned.
            var levelTag = GetComponent<ItemLevelTag>();
            ItemLevel = levelTag ? levelTag.Level : 0;
            if (levelTag) Metric = LocalFootprintMetric(Metric);
            FitSize = ColliderFootprintDiagonal(wb);
            IsBuilding = LooksLikeBuilding(transform);
            IsTree = !IsBuilding && System.Array.IndexOf(s_trees, NeonModel) >= 0;
            // Fixed table: the edge wall is not in the design data; it gives 1 point (asked 2026-11-30).
            Points = levelTag && FixedItemPoints != null && levelTag.Points > 0 ? levelTag.Points
                : levelTag && FixedItemPoints != null && name.StartsWith("wall_") ? 1
                : levelTag && FixedItemPoints != null && FixedItemPoints.TryGetValue(ItemLevel, out var fixedPoints) ? fixedPoints
                : Mathf.Max(1, Mathf.RoundToInt(Mathf.Pow(Metric, 1.6f) * 0.8f));
            Score = Metric < SmallScoreMetric ? 1 : Metric < LargeScoreMetric ? 2 : 3;
            m_cachedBounds = wb;
            m_boundsValid = true;
        }

        /// <summary>The Neon models that are buildings (a tree or bench filed under the map's "Buildings" section is not).</summary>
        static readonly string[] s_neonBuildings = { "Neon_apartment", "Neon_office", "Neon_house", "Neon_cafe", "Neon_shop", "Neon_gas_station", "Neon_apartment_floor", "Neon_office_floor" };

        static readonly string[] s_singleBuildings = { "Neon_house", "Neon_cafe", "Neon_shop", "Neon_gas_station" };

        static readonly string[] s_vehicles = { "Neon_sedan", "Neon_taxi", "Neon_van", "Neon_bus", "Neon_police", "Neon_fire_truck" };

        /// <summary>Which drop this object gets (GameplayVFXProfile).</summary>
        public SwallowClass SwallowKind
        {
            get
            {
                if (IsBuilding) return SwallowClass.Building;
                if (System.Array.IndexOf(s_vehicles, NeonModel) >= 0) return SwallowClass.Vehicle;
                return Metric < SmallSwallowMetric ? SwallowClass.Small : SwallowClass.Medium;
            }
        }

        /// <summary>Under this size an object counts as small: people, hydrants, flowers.</summary>
        const float SmallSwallowMetric = 1.2f;

        /// <summary>A whole one-piece building (towers are swallowed floor by floor and do not count).</summary>
        public bool IsSingleBuilding => IsBuilding && System.Array.IndexOf(s_singleBuildings, NeonModel) >= 0;

        /// <summary>The swapped-in Neon model under this edible, if any (its name says what the object is).</summary>
        public string NeonModel
        {
            get
            {
                foreach (Transform c in transform)
                    if (c.name.StartsWith("Neon_")) return c.name;
                return null;
            }
        }

        static bool LooksLikeBuilding(Transform t)
        {
            var e = t.GetComponent<Edible>();
            var model = e ? e.NeonModel : null;
            // A floor stack (Neon_*_floor, e.g. the modular warehouse) is always a building.
            if (model != null) return System.Array.IndexOf(s_neonBuildings, model) >= 0 || model.EndsWith("_floor");
            for (int depth = 0; t && depth < 6; depth++, t = t.parent)
            {
                var n = t.name.ToLowerInvariant();
                foreach (var w in s_buildingWords) if (n.Contains(w)) return true;
            }
            return false;
        }

        /// <summary>Golden bonus item: worth GoldenMultiplier times the score, tinted gold.</summary>
        public bool IsGolden { get; private set; }
        /// <summary>False for pieces of a run that must stay one colour (sea wall segments).</summary>
        public bool CanBeGolden { get; set; } = true;
        public const int GoldenMultiplier = 5;
        public static readonly Color GoldColor = new Color(1f, 0.78f, 0.15f);

        public void MakeGolden()
        {
            if (IsGolden) return;
            IsGolden = true;
            Score *= GoldenMultiplier;
            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_Color", new Color(1.25f, 0.95f, 0.3f));
                block.SetColor("_BaseColor", new Color(1.25f, 0.95f, 0.3f));
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>Overrides the footprint size (floors of one building share the smallest, so whoever eats the first eats the rest).</summary>
        public void SetMetric(float metric) => Metric = metric;

        /// <summary>Overrides the size-based rewards (one floor of a sliced building: +1, its share of the growth).</summary>
        public void SetRewards(int points, int score)
        {
            Points = Mathf.Max(1, points);
            Score = Mathf.Max(1, score);
        }

        /// <summary>Call after moving an idle edible by script (e.g. traffic).</summary>
        public void InvalidateBounds() => m_boundsValid = false;

        public Bounds WorldBounds()
        {
            if (Current == State.Idle && m_boundsValid) return m_cachedBounds;
            Bounds b = default;
            bool init = false;
            foreach (var c in m_colliders)
            {
                if (!c || !c.enabled) continue;
                if (!init) { b = c.bounds; init = true; }
                else b.Encapsulate(c.bounds);
            }
            if (!init) b = new Bounds(transform.position, Vector3.one * 0.5f);
            if (Current == State.Idle) { m_cachedBounds = b; m_boundsValid = true; }
            return b;
        }

        /// <summary>Footprint measure from the active meshes in this object's own axes (no growth from a turned world box).</summary>
        /// <summary>Footprint diagonal of the colliders, measured in the object's own axes (the way it stands).</summary>
        float ColliderFootprintDiagonal(Bounds fallback)
        {
            var toLocal = transform.worldToLocalMatrix;
            Bounds b = default;
            bool any = false;
            foreach (var c in m_colliders)
            {
                if (!c) continue;
                Vector3 center, size;
                switch (c)
                {
                    case BoxCollider bc: center = bc.center; size = bc.size; break;
                    case MeshCollider mc when mc.sharedMesh: center = mc.sharedMesh.bounds.center; size = mc.sharedMesh.bounds.size; break;
                    case SphereCollider sc: center = sc.center; size = Vector3.one * sc.radius * 2f; break;
                    case CapsuleCollider cc: center = cc.center; size = Vector3.one * cc.radius * 2f; size[cc.direction] = Mathf.Max(cc.height, cc.radius * 2f); break;
                    default: continue;
                }
                var m = toLocal * c.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(center + Vector3.Scale(size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            if (!any) return new Vector2(fallback.size.x, fallback.size.z).magnitude;
            var s = transform.lossyScale;
            return new Vector2(b.size.x * Mathf.Abs(s.x), b.size.z * Mathf.Abs(s.z)).magnitude;
        }

        float LocalFootprintMetric(float fallback)
        {
            var toLocal = transform.worldToLocalMatrix;
            Bounds b = default;
            bool any = false;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(false))
            {
                if (!mf.sharedMesh) continue;
                var m = toLocal * mf.transform.localToWorldMatrix;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            if (!any) return fallback;
            var s = transform.lossyScale;
            float x = b.size.x * Mathf.Abs(s.x), z = b.size.z * Mathf.Abs(s.z);
            return (Mathf.Max(x, z) + Mathf.Min(x, z)) * 0.5f;
        }

        Bounds RendererBoundsLocal()
        {
            var rends = GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.5f);
            Bounds wb = rends[0].bounds;
            foreach (var r in rends) wb.Encapsulate(r.bounds);
            var center = transform.InverseTransformPoint(wb.center);
            var s = transform.lossyScale;
            var size = new Vector3(wb.size.x / Mathf.Max(0.0001f, Mathf.Abs(s.x)), wb.size.y / Mathf.Max(0.0001f, Mathf.Abs(s.y)), wb.size.z / Mathf.Max(0.0001f, Mathf.Abs(s.z)));
            return new Bounds(center, size);
        }

        /// <param name="shakeOff">The ride it rides on is going down (DropOnFall). A carried piece (a cabin on the turning
        /// wheel) ignores every other release: 2026-12-16 (user) cabins dropped off the wheel on their own when things
        /// falling into a hole nearby knocked them, or a stack release reached them.</param>
        public void MakeLoose(bool shakeOff = false)
        {
            if (Current != State.Idle) return;
            if (Carried && !shakeOff) return;
            Current = State.Loose;
            Carried = false;
            Body.isKinematic = false;
            Body.WakeUp();
            m_restTime = 0f;
            enabled = true;
        }

        float m_restTime;

        void Awake() => enabled = false;

        void FixedUpdate()
        {
            // Once a loose piece has landed and stopped, freeze it again: holes too small to eat it
            // (and things falling past it) must not push it around.
            if (Current != State.Loose) { enabled = false; return; }
            // Off the land and into nowhere: nothing can reach it any more and it would fall for ever.
            if (Body.position.y < LostBelow)
            {
                MarkEaten();
                return;
            }
            bool still = Body.linearVelocity.sqrMagnitude < 0.04f && Body.angularVelocity.sqrMagnitude < 0.04f;
            m_restTime = still ? m_restTime + Time.fixedDeltaTime : 0f;
            if (m_restTime > 0.5f)
            {
                // What held it up may have just been swallowed: it only looks still because physics put it to sleep
                // while it was resting, and a body asleep does not notice its support going.
                if (!HasSupport())
                {
                    m_restTime = 0f;
                    Body.WakeUp();
                    Group?.ReleaseAbove(this);
                    SupportLost?.Invoke(this);
                    return;
                }
                Body.isKinematic = true;
                Current = State.Idle;
                m_boundsValid = false;
                enabled = false;
            }
        }

        const float LostBelow = -50f;
        const float MaxLinearDamping = 1f;

        /// <summary>
        /// A piece found itself unsupported. What stands on it has to go too: a frozen piece resting on top pins it in
        /// the air, while that one still counts this one as its support.
        /// </summary>
        public static event System.Action<Edible> SupportLost;

        static readonly Collider[] s_supportHits = new Collider[16];

        /// <summary>Anything other than this object right under its bottom face.</summary>
        public bool HasSupport()
        {
            if (Carried) return true;
            var b = WorldBounds();
            var probe = new Vector3(b.center.x, b.min.y - 0.3f, b.center.z);
            var half = new Vector3(b.extents.x * 0.6f, 0.3f, b.extents.z * 0.6f);
            int mask = ~((1 << GameLayers.InHole) | (1 << GameLayers.WideDrop));
            int n = Physics.OverlapBoxNonAlloc(probe, half, s_supportHits, Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (s_supportHits[i].attachedRigidbody != Body) return true;
            return false;
        }

        public void StartFalling(Hole hole)
        {
            if (Current == State.Falling || Current == State.Eaten) return;
            bool wasIdle = Current == State.Idle;
            Current = State.Falling;
            Carried = false;
            Owner = hole;
            FallStartTime = Time.time;
            RimStall = EdgeStall = 0f;
            WallKey = 0;
            m_sinkSpeed = 0f;
            m_sinking = false;
            GameLayers.SetLayerRecursive(gameObject, GameLayers.InHole);
            SetSlippery(true);
            Body.isKinematic = false;
            // Physics steps at 50 Hz, the screen at 60: interpolate the drop or it stutters right where the player looks.
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.WakeUp();
            // The floors above: over the opening they drop with this one (a stack fully over the hole goes down
            // straight, as in the reference video); the rest just loses its support and comes down by physics.
            if (Group != null) Group.FallWith(this, hole);
            if (DropOnFall != null)
                foreach (var d in DropOnFall)
                {
                    if (!d || d.Current != State.Idle) continue;
                    d.MakeLoose(true);
                    // Shaken off the turning wheel: a little sideways push and spin.
                    d.Body.linearVelocity = new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 2f), Random.Range(-3f, 3f));
                    d.Body.angularVelocity = Random.insideUnitSphere * 3f;
                }
            // People flail while they drop.
            var set = CharacterAnimationSet.Current;
            if (set)
                foreach (var a in GetComponentsInChildren<Animator>())
                    if (a.runtimeAnimatorController && a.isHuman) CharacterAnimationSet.Apply(a, CharacterAnimationSet.Pick(set.Fall));
            FallingStarted?.Invoke(this);
            SwallowEventDispatcher.RaiseStarted(this, hole);
        }

        /// <summary>
        /// Knocked: something dropping into a hole hits a neighbour that hole could eat too, and the neighbour is no
        /// longer pinned in place (it can be shoved, tip over and follow it in). What the hole cannot eat stays put.
        /// </summary>
        void OnCollisionEnter(Collision c) => Knock(c);
        // Also while they keep touching: a neighbour that came to rest against it froze again (Idle) after the first hit.
        void OnCollisionStay(Collision c) => Knock(c);

        void Knock(Collision c)
        {
            if (Current != State.Falling || !Owner || !c.rigidbody) return;
            if (!c.rigidbody.TryGetComponent<Edible>(out var other)) return; // GetComponent: an allocation per contact in the editor
            if (other && other.Current == State.Idle && Owner.CanSwallow(other)) other.MakeLoose();
        }

        static PhysicsMaterial s_slippery;
        PhysicsMaterial[] m_ownMaterials;

        /// <summary>
        /// While it drops it knocks against what stands round the hole but slides along it: with friction a piece that
        /// fits the opening wedged against the next building and hung there.
        /// </summary>
        void SetSlippery(bool on)
        {
            if (m_colliders == null) return;
            if (!s_slippery)
                s_slippery = new PhysicsMaterial("Falling") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            if (on)
            {
                if (m_ownMaterials == null)
                {
                    m_ownMaterials = new PhysicsMaterial[m_colliders.Length];
                    for (int i = 0; i < m_colliders.Length; i++) if (m_colliders[i]) m_ownMaterials[i] = m_colliders[i].sharedMaterial;
                }
                foreach (var c in m_colliders) if (c) c.sharedMaterial = s_slippery;
            }
            else if (m_ownMaterials != null)
                for (int i = 0; i < m_colliders.Length; i++) if (m_colliders[i]) m_colliders[i].sharedMaterial = m_ownMaterials[i];
        }

        public void StopFalling()
        {
            if (Current != State.Falling) return;
            Current = State.Loose;
            Owner = null;
            m_sinking = false;
            Body.isKinematic = false;
            GameLayers.SetLayerRecursive(gameObject, GameLayers.OnGround);
            SetSlippery(false);
            m_restTime = 0f;
            enabled = true;
        }

        public void TransferOwner(Hole hole) => Owner = hole;

        float m_sinkSpeed;
        bool m_sinking;

        /// <summary>True once the object is being dragged straight down the hole (no more physics).</summary>
        public bool Sinking => m_sinking;

        /// <summary>
        /// Scripted drop: slides to the hole centre, tips over and accelerates downward so it is swallowed whole
        /// instead of wedging against the rim or the hole walls.
        /// </summary>
        public void SinkStep(Vector3 holeCenter, float dt)
        {
            if (!m_sinking)
            {
                m_sinking = true;
                Body.isKinematic = true;
            }
            var profile = GameplayVFXProfile.I.Swallow.For(SwallowKind);
            m_sinkSpeed += profile.Acceleration * dt;
            var pos = Body.position;
            var b = WorldBounds();
            var toCenter = holeCenter - b.center;
            toCenter.y = 0f;
            pos += toCenter * Mathf.Min(1f, profile.Centering * dt);
            pos.y -= m_sinkSpeed * dt;
            Body.MovePosition(pos);

            // Tip over towards the middle of the hole like it fell off the rim.
            if (toCenter.sqrMagnitude > 0.01f && Vector3.Angle(transform.up, Vector3.up) < profile.MaxTipAngle)
            {
                var axis = Vector3.Cross(Vector3.up, toCenter.normalized);
                Body.MoveRotation(Quaternion.AngleAxis(profile.TipSpeed * dt, axis) * Body.rotation);
            }
        }

        public void MarkEaten()
        {
            Current = State.Eaten;
            Owner = null;
            Body.isKinematic = true;
            gameObject.SetActive(false);
        }
    }

    /// <summary>Pieces of one building/stack: when one starts falling, the rest gets physics so it collapses.</summary>
    public class EdibleGroup
    {
        public readonly List<Edible> Members = new List<Edible>();
        bool m_woken;

        /// <summary>The first wake only happens once and settled floors freeze again: each floor taken out frees those above it.</summary>
        public void ReleaseAbove(Edible below)
        {
            float y = below.WorldBounds().center.y;
            foreach (var e in Members)
                if (e && e != below && e.Current == Edible.State.Idle && e.WorldBounds().center.y > y) e.MakeLoose();
        }

        /// <summary>
        /// A piece started falling into <paramref name="hole"/>: the pieces above it whose middle is over the opening
        /// fall too (same moment, so a stack stays aligned); the others are woken to come down on their own.
        /// </summary>
        public void FallWith(Edible below, Hole hole)
        {
            float y = below.WorldBounds().center.y;
            foreach (var e in Members)
            {
                if (!e || e == below || e.Current == Edible.State.Falling || e.Current == Edible.State.Eaten) continue;
                var b = e.WorldBounds();
                if (b.center.y <= y) continue;
                var d = new Vector2(b.center.x - hole.Position.x, b.center.z - hole.Position.z);
                if (hole.CanSwallow(e) && d.magnitude < hole.Radius) e.StartFalling(hole);
                else e.MakeLoose();
            }
        }

        public void WakeAll()
        {
            if (m_woken) return;
            m_woken = true;
            foreach (var e in Members)
            {
                bool idle = e && e.Current == Edible.State.Idle;
                if (e) e.MakeLoose();
                // Building floors crumble instead of dropping as a neat stack.
                if (idle && e.IsBuilding)
                {
                    e.Body.angularVelocity = Random.insideUnitSphere * 1.2f;
                    e.Body.linearVelocity = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
                }
            }
        }
    }
}
