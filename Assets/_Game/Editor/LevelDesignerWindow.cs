using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Build your own map: create a level scene, paint ground tiles and objects from the ripped prefab library,
    /// add it to the level list and play it straight away.
    /// </summary>
    public class LevelDesignerWindow : EditorWindow
    {
        const string LevelsFolder = "Assets/_Game/Levels";
        const string PrefabFolder = "Assets/GameObject";
        const string LevelsAsset = "Assets/_Game/Data/Levels.asset";
        const string GameScene = "Assets/_Game/Scenes/Game.unity";
        public const string DevPlaySceneKey = "hole.dev.playScene";
        const float TileSize = 5f;

        enum Template { EmptyGround, KeepMapGround, CopyWholeMap }

        static readonly (string Label, Func<string, bool> Match, bool IsGround)[] Categories =
        {
            ("Ground", n => n.StartsWith("GridPainter_City_Ground") || n.StartsWith("City_Road") || n.StartsWith("City_Ground_"), true),
            ("Blocks", n => n.StartsWith("BLK_"), false),
            ("Buildings", n => n.StartsWith("City_Building") || n.StartsWith("city_appartments") || n.StartsWith("NYC_Buildings")
                               || n.StartsWith("City_Buildings") || n.StartsWith("Beach_Building"), false),
            ("Vehicles", n => n.StartsWith("City_Vehicles"), false),
            ("People", n => n.StartsWith("Character_") && n.EndsWith("_01") , false),
            ("Props", n => n.StartsWith("City_Props") || n.StartsWith("Park_Props") || n.StartsWith("Beach_Props")
                           || n.StartsWith("City_SmallAssets") || n.StartsWith("City_Asset"), false),
            ("Nature", n => n.StartsWith("Park_Vegetation") || n.StartsWith("City_Vegetation") || n.StartsWith("Beach_Vegetation")
                            || n.StartsWith("City_Park"), false),
        };

        // New level
        string m_newName = NextFreeName("MyLevel");
        Template m_template = Template.EmptyGround;
        int m_tilesX = 12, m_tilesZ = 12;
        int m_templateLevel;

        // Palette
        int m_category = 2;
        string m_search = "";
        GameObject m_selected;
        bool m_paint = true;
        float m_rotation;          // yaw applied to the next placed object
        GameObject m_ghost;        // preview that follows the mouse
        GameObject m_ghostSource;
        int m_placedCount;

        // Routes
        RouteSettings.RouteKind m_routeKind = RouteSettings.RouteKind.Cars;
        bool m_routeLoop = true, m_routeBrake = true;
        float m_routeSpeed = 5.5f;
        int m_routeCount = 3;
        List<GameObject> m_routePrefabs = new List<GameObject>();
        bool m_routeMode;
        Transform m_route;

        // People behaviour
        CharacterStyle m_style = CharacterStyle.Random;
        bool m_panic = true;
        bool m_autoBehaviour;
        bool m_preview;
        readonly Dictionary<Animator, AnimationClip> m_previewClips = new Dictionary<Animator, AnimationClip>();
        double m_previewRefresh;

        // Drag painting
        float m_gap = 0.5f;            // free space between objects in a stroke
        bool m_faceDrag;               // turn objects to the stroke direction
        bool m_stroking;
        bool m_pendingFirst;           // face-drag: the first object waits until the stroke has a direction
        Vector3 m_strokeLast;
        readonly HashSet<Vector2Int> m_strokeCells = new HashSet<Vector2Int>();

        // Expand ground
        int m_expandTiles = 4;
        int m_expandTile;
        static readonly (string Label, string Prefab)[] FillTiles =
        {
            ("Concrete", "GridPainter_City_Ground_Blank"),
            ("Grass", "GridPainter_City_Ground_Park_01"),
            ("Sand", "GridPainter_City_Ground_Beach_Sand_01"),
            ("Sidewalk", "GridPainter_City_Ground_Sidewalk_01_Grid"),
        };
        Vector2 m_scroll;
        readonly Dictionary<int, List<GameObject>> m_prefabs = new Dictionary<int, List<GameObject>>();

        // Level settings
        string m_displayName = "My Level";
        int m_goal = 150, m_bots = 3, m_botStartLevel = 1, m_coins = 60, m_position = -1;
        float m_time = 200f, m_botSkill = 0.4f;

        [MenuItem("Tools/Hole Game/Level Designer", priority = 1)]
        static void Open() => GetWindow<LevelDesignerWindow>("Level Designer").Show();

        void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.update += PreviewTick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            m_prefabs.Clear();
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            EditorApplication.update -= PreviewTick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            StopPreview();
            DestroyGhost();
        }

        void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) { StopPreview(); m_routeMode = false; }
        }

        void DestroyGhost()
        {
            if (m_ghost) DestroyImmediate(m_ghost);
            m_ghost = null;
            m_ghostSource = null;
        }

        /// <summary>Preview copy (no colliders, never saved) that follows the cursor with the current rotation.</summary>
        void UpdateGhost(Vector3 pos, bool ground)
        {
            if (m_ghostSource != m_selected || !m_ghost)
            {
                DestroyGhost();
                m_ghost = Instantiate(m_selected);
                m_ghost.name = "__LevelDesignerPreview";
                foreach (var t in m_ghost.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
                foreach (var c in m_ghost.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var rb in m_ghost.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;
                m_ghostSource = m_selected;
            }
            m_ghost.transform.rotation = Quaternion.Euler(0, m_rotation, 0) * m_selected.transform.rotation;
            m_ghost.transform.position = pos;
            AlignToCursor(m_ghost, pos, ground);
        }

        /// <summary>
        /// Put the object's visual centre on the cursor and its bottom on the ground. Many ripped prefabs have the pivot
        /// far from the model, so rotating around the pivot would swing them away.
        /// </summary>
        static void AlignToCursor(GameObject go, Vector3 target, bool ground)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var d = target - b.center;
            d.y = ground ? 0f : 0f - b.min.y;
            go.transform.position += d;
        }

        static float BottomOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return go.transform.position.y;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.min.y;
        }

        // ------------------------------------------------------------------ GUI

        void OnGUI()
        {
            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            DrawNewLevel();
            EditorGUILayout.Space(8);
            DrawExpand();
            EditorGUILayout.Space(8);
            DrawPalette();
            EditorGUILayout.Space(8);
            DrawRoutes();
            EditorGUILayout.Space(8);
            DrawPeople();
            EditorGUILayout.Space(8);
            DrawLevelSettings();
            EditorGUILayout.EndScrollView();
            if (AssetPreview.IsLoadingAssetPreviews()) Repaint();
        }

        void DrawNewLevel()
        {
            EditorGUILayout.LabelField("1. New level", EditorStyles.boldLabel);
            m_newName = EditorGUILayout.TextField("Scene name", m_newName);
            m_template = (Template)EditorGUILayout.EnumPopup(new GUIContent("Start from",
                "EmptyGround: flat tiles, lighting and sea from a map.\nKeepMapGround: a map's roads and ground, no objects.\nCopyWholeMap: an editable copy of a map."), m_template);
            if (m_template == Template.EmptyGround)
            {
                m_tilesX = EditorGUILayout.IntSlider("Width (x5 m)", m_tilesX, 4, 40);
                m_tilesZ = EditorGUILayout.IntSlider("Length (x5 m)", m_tilesZ, 4, 40);
            }
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var names = db ? db.Levels.Select((l, i) => $"{i + 1}. {l.DisplayName} ({l.SceneName})").ToArray() : new string[0];
            if (names.Length > 0)
                m_templateLevel = EditorGUILayout.Popup(m_template == Template.EmptyGround ? "Lighting/sea from" : "Map", Mathf.Clamp(m_templateLevel, 0, names.Length - 1), names);
            if (GUILayout.Button("Create Level Scene", GUILayout.Height(28)) && db && db.Levels.Count > 0)
                CreateLevel(db.Levels[Mathf.Clamp(m_templateLevel, 0, db.Levels.Count - 1)].SceneName);
        }

        void DrawExpand()
        {
            EditorGUILayout.LabelField("Make the map bigger", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Holes can go anywhere there is ground. Add a ring of ground tiles around the current map " +
                                    "(press again to grow more), or paint single tiles from the Ground tab.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                m_expandTiles = EditorGUILayout.IntSlider("Tiles per side (x5 m)", m_expandTiles, 1, 20);
                m_expandTile = EditorGUILayout.Popup(m_expandTile, FillTiles.Select(t => t.Label).ToArray(), GUILayout.Width(90));
            }
            GUI.enabled = !EditorApplication.isPlaying;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Expand ground")) ExpandGround(m_expandTiles, FillTiles[m_expandTile].Prefab);
                if (GUILayout.Button("Snap painted tiles to grid")) Debug.Log($"[LevelDesigner] snapped {SnapPaintedTiles()} tiles to the map grid (offset {s_gridOffset})");
            }
            GUI.enabled = true;
        }

        void ExpandGround(int tiles, string tilePrefab)
        {
            var arena = FindArena();
            if (!arena) { EditorUtility.DisplayDialog("Level Designer", "Open a level scene first.", "OK"); return; }
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{tilePrefab}.prefab");
            if (!tile) { Debug.LogError($"[LevelDesigner] missing {tilePrefab}"); return; }
            var groundRoot = Child(arena, "Ground");
            var existing = groundRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => !(r is SpriteRenderer)).Select(r => r.bounds)
                .Where(b => b.size.x < 300f && b.size.z < 300f && b.size.x * b.size.z > 0.5f && b.max.y > -1.5f).ToList();
            if (existing.Count == 0) { Debug.LogWarning("[LevelDesigner] no ground to expand from"); return; }
            float minX = existing.Min(b => b.min.x), maxX = existing.Max(b => b.max.x);
            float minZ = existing.Min(b => b.min.z), maxZ = existing.Max(b => b.max.z);
            float grow = tiles * TileSize;
            var parent = Child(groundRoot, "Tiles");
            int added = 0;
            Undo.SetCurrentGroupName("Expand ground");
            var start = Snap(new Vector3(minX - grow + TileSize * 0.5f, 0f, minZ - grow + TileSize * 0.5f), true);
            for (float z = start.z; z < maxZ + grow; z += TileSize)
                for (float x = start.x; x < maxX + grow; x += TileSize)
                {
                    // Skip cells that already have ground under their centre.
                    bool covered = existing.Any(b => x > b.min.x + 0.2f && x < b.max.x - 0.2f && z > b.min.z + 0.2f && z < b.max.z - 0.2f);
                    if (covered) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(tile, arena.gameObject.scene);
                    Undo.RegisterCreatedObjectUndo(go, "Expand ground");
                    go.transform.SetParent(parent, true);
                    go.transform.position = new Vector3(x, 0f, z);
                    AlignToCursor(go, new Vector3(x, 0f, z), true);
                    added++;
                }
            EditorSceneManager.MarkSceneDirty(arena.gameObject.scene);
            Debug.Log($"[LevelDesigner] added {added} ground tiles; map is now about {(maxX - minX + grow * 2):0} x {(maxZ - minZ + grow * 2):0} m");
        }

        void DrawPalette()
        {
            EditorGUILayout.LabelField("2. Place objects", EditorStyles.boldLabel);
            if (EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("Play mode is on: anything placed now disappears when you stop. Stop Play mode to design.", MessageType.Warning);
            EditorGUILayout.HelpBox("Pick an object, then left-click in the Scene view to place it, or hold and drag to place a row (Paint on). " +
                                    "Ground tiles snap to a 5 m grid. Move/rotate/delete placed objects with the normal Unity tools. Ctrl+Z undoes.", MessageType.None);
            m_category = GUILayout.Toolbar(m_category, Categories.Select(c => c.Label).ToArray());
            m_search = EditorGUILayout.TextField("Search", m_search);
            using (new EditorGUILayout.HorizontalScope())
            {
                bool paint = GUILayout.Toggle(m_paint, "Paint in Scene view", "Button");
                if (paint != m_paint) { m_paint = paint; if (!paint) DestroyGhost(); }
                m_faceDrag = GUILayout.Toggle(m_faceDrag, "Face drag direction", "Button");
            }
            m_gap = EditorGUILayout.Slider(new GUIContent("Gap when dragging (m)", "Hold the mouse and drag to place a row. Objects are spaced by their own size plus this gap."), m_gap, 0f, 10f);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Rotation {Mathf.Repeat(m_rotation, 360f):0} deg  (Q/E or [ ] in Scene view, Shift = 15)", GUILayout.MinWidth(200));
                if (GUILayout.Button("-90", GUILayout.Width(44))) m_rotation -= 90f;
                if (GUILayout.Button("+90", GUILayout.Width(44))) m_rotation += 90f;
                if (GUILayout.Button("0", GUILayout.Width(30))) m_rotation = 0f;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = Selection.gameObjects.Length > 0;
                if (GUILayout.Button("Rotate selected -90")) RotateSelection(-90f);
                if (GUILayout.Button("Rotate selected +90")) RotateSelection(90f);
                GUI.enabled = true;
            }
            if (m_selected) EditorGUILayout.LabelField($"Selected: {m_selected.name}   placed this session: {m_placedCount}", EditorStyles.miniLabel);
            if (GUILayout.Button("Add spawn point at Scene view centre")) AddSpawnPoint();

            var list = PrefabsFor(m_category).Where(p => string.IsNullOrEmpty(m_search) || p.name.IndexOf(m_search, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            const float cell = 84f;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((position.width - 30f) / cell));
            for (int i = 0; i < list.Count; i += perRow)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int k = i; k < Mathf.Min(i + perRow, list.Count); k++)
                    {
                        var p = list[k];
                        var tex = AssetPreview.GetAssetPreview(p) ?? AssetPreview.GetMiniThumbnail(p);
                        var style = new GUIStyle(GUI.skin.button) { imagePosition = ImagePosition.ImageAbove, fontSize = 8, wordWrap = true };
                        var old = GUI.backgroundColor;
                        if (p == m_selected) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.4f);
                        if (GUILayout.Button(new GUIContent(Short(p.name), tex, p.name), style, GUILayout.Width(cell - 4), GUILayout.Height(cell + 14)))
                        {
                            m_selected = p;
                            m_paint = true;
                        }
                        GUI.backgroundColor = old;
                    }
                }
            }
            if (list.Count == 0) EditorGUILayout.LabelField("No prefab matches.");
        }

        void DrawRoutes()
        {
            EditorGUILayout.LabelField("4. Routes (cars and people that move)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Draw a route: click points in the Scene view in the order they travel. Arrows on the line show the direction " +
                                    "(green dot = start, red = end). Select a route to change it in the Inspector.", MessageType.None);
            var kind = (RouteSettings.RouteKind)EditorGUILayout.EnumPopup("Who travels", m_routeKind);
            if (kind != m_routeKind) { m_routeKind = kind; m_routeSpeed = kind == RouteSettings.RouteKind.Cars ? 5.5f : 1.4f; }
            m_routeLoop = EditorGUILayout.Toggle(new GUIContent("Loop", "On: last point joins the first. Off: go to the end and come back."), m_routeLoop);
            m_routeSpeed = EditorGUILayout.Slider("Speed (m/s)", m_routeSpeed, 0.5f, 15f);
            m_routeCount = EditorGUILayout.IntSlider("How many", m_routeCount, 1, 20);
            if (m_routeKind == RouteSettings.RouteKind.Cars) m_routeBrake = EditorGUILayout.Toggle("Brake for holes", m_routeBrake);
            EditorGUILayout.LabelField(m_routePrefabs.Count == 0 ? "Uses: random cars/people from the map" : "Uses:", EditorStyles.miniLabel);
            for (int i = 0; i < m_routePrefabs.Count; i++)
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("   " + (m_routePrefabs[i] ? m_routePrefabs[i].name : "(missing)"), EditorStyles.miniLabel);
                    if (GUILayout.Button("x", GUILayout.Width(22))) { m_routePrefabs.RemoveAt(i); break; }
                }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = m_selected;
                if (GUILayout.Button("Add picked object to route list")) if (!m_routePrefabs.Contains(m_selected)) m_routePrefabs.Add(m_selected);
                GUI.enabled = m_routePrefabs.Count > 0;
                if (GUILayout.Button("Clear list", GUILayout.Width(80))) m_routePrefabs.Clear();
                GUI.enabled = true;
            }
            GUI.enabled = !EditorApplication.isPlaying;
            if (!m_routeMode)
            {
                if (GUILayout.Button("Draw new route", GUILayout.Height(26))) StartRoute(null);
            }
            else if (GUILayout.Button("Finish route", GUILayout.Height(26))) FinishRoute();

            var selected = SelectedRoute();
            if (selected)
            {
                EditorGUILayout.LabelField($"Selected: {selected.name} ({selected.Points().Count} points)", EditorStyles.miniBoldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Reverse direction")) ReverseRoute(selected);
                    if (GUILayout.Button("Add points")) StartRoute(selected);
                    if (GUILayout.Button("Apply settings above")) ApplyRouteSettings(selected);
                    if (GUILayout.Button("Delete")) { Undo.DestroyObjectImmediate(selected.gameObject); }
                }
            }
            GUI.enabled = true;
        }

        void DrawPeople()
        {
            EditorGUILayout.LabelField("5. People: what they do", EditorStyles.boldLabel);
            m_style = (CharacterStyle)EditorGUILayout.EnumPopup("Behaviour", m_style);
            m_panic = EditorGUILayout.Toggle(new GUIContent("Run from holes", "Run away when a hole that can eat them comes close."), m_panic);
            m_autoBehaviour = EditorGUILayout.Toggle(new GUIContent("Use for people I place", "New people from the palette get this behaviour."), m_autoBehaviour);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = Selection.gameObjects.Length > 0 && !EditorApplication.isPlaying;
                if (GUILayout.Button("Apply to selected people")) Debug.Log($"[LevelDesigner] behaviour {m_style} set on {ApplyBehaviour(Selection.gameObjects)} people");
                GUI.enabled = !EditorApplication.isPlaying;
                if (GUILayout.Button("Select all people")) Selection.objects = PeopleInScene().ToArray();
                GUI.enabled = true;
            }
            EditorGUILayout.HelpBox("The label above each person shows what they do (? Random, ♪ dance, ☺ happy ...; ⚡ = runs from holes). " +
                                    "People without a label pick a random idle or dance.", MessageType.None);
            bool preview = GUILayout.Toggle(m_preview, m_preview ? "Stop animation preview" : "Preview animations in Scene view", "Button");
            if (preview != m_preview)
            {
                m_preview = preview;
                if (!m_preview) StopPreview();
            }
        }

        void DrawLevelSettings()
        {
            EditorGUILayout.LabelField("3. Level settings", EditorStyles.boldLabel);
            var scene = SceneManager.GetActiveScene();
            EditorGUILayout.LabelField("Scene", string.IsNullOrEmpty(scene.path) ? "(unsaved)" : scene.path);
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            var existing = db ? db.Levels.FindIndex(l => l.SceneName == scene.name) : -1;
            if (existing >= 0 && GUILayout.Button("Load settings from level list")) LoadSettings(db.Levels[existing], existing);
            m_displayName = EditorGUILayout.TextField("Display name", m_displayName);
            m_goal = EditorGUILayout.IntField("Goal (points)", m_goal);
            m_time = EditorGUILayout.FloatField("Time (s)", m_time);
            m_bots = EditorGUILayout.IntSlider("Bots", m_bots, 0, 8);
            m_botSkill = EditorGUILayout.Slider("Bot skill", m_botSkill, 0f, 1f);
            m_botStartLevel = EditorGUILayout.IntSlider("Bot start size", m_botStartLevel, 1, 5);
            m_coins = EditorGUILayout.IntField("Coin reward", m_coins);
            int count = db ? db.Levels.Count : 0;
            int maxPos = existing >= 0 ? count : count + 1;
            if (m_position < 1 || m_position > maxPos) m_position = existing >= 0 ? existing + 1 : maxPos;
            m_position = EditorGUILayout.IntSlider("Level number", m_position, 1, Mathf.Max(1, maxPos));
            EditorGUILayout.HelpBox(existing >= 0 ? $"This scene is level {existing + 1}. Saving updates it (and moves it if the number changed)."
                                                  : "This scene is not in the level list yet.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save & Add to Level List", GUILayout.Height(30))) SaveToLevelList();
                if (GUILayout.Button("Play This Level", GUILayout.Height(30))) PlayThisLevel();
            }
        }

        static string Short(string n)
        {
            foreach (var pre in new[] { "GridPainter_City_Ground_", "City_Building_", "City_Vehicles_", "City_Props_", "Park_Vegetation_", "City_Vegetation_", "Character_", "BLK_" })
                if (n.StartsWith(pre)) return n.Substring(pre.Length);
            return n;
        }

        List<GameObject> PrefabsFor(int category)
        {
            if (m_prefabs.TryGetValue(category, out var list)) return list;
            var match = Categories[category].Match;
            list = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => match(Path.GetFileNameWithoutExtension(p)))
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(g => g && g.GetComponentInChildren<Renderer>(true))
                .Where(g => Categories[category].IsGround || category <= 2 || PivotOffset(g) < 3f)
                .OrderBy(g => g.name).ToList();
            m_prefabs[category] = list;
            return list;
        }

        /// <summary>Horizontal distance between a prefab's pivot and the centre of its meshes (prefab asset space).</summary>
        static float PivotOffset(GameObject prefab)
        {
            bool any = false;
            var b = new Bounds();
            var root = prefab.transform.worldToLocalMatrix;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var m = root * mf.transform.localToWorldMatrix;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
            }
            return any ? new Vector2(b.center.x, b.center.z).magnitude : 0f;
        }

        // ------------------------------------------------------------------ scene painting

        void OnSceneGUI(SceneView view)
        {
            if (m_routeMode && !EditorApplication.isPlaying) { RouteSceneGUI(view); return; }
            if (!m_paint || !m_selected || EditorApplication.isPlaying) { if (m_ghost) DestroyGhost(); return; }
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(id);

            // On-screen controls (always work, even if Unity's own shortcuts take Q / E).
            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(10, 10, 260, 64), EditorStyles.helpBox);
            GUILayout.Label($"{m_selected.name}   rotation {Mathf.Repeat(m_rotation, 360f):0}°", EditorStyles.miniBoldLabel);
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("⟲ -90")) { m_rotation -= 90f; Repaint(); }
                if (GUILayout.Button("⟳ +90")) { m_rotation += 90f; Repaint(); }
                if (GUILayout.Button("Stop")) { m_paint = false; DestroyGhost(); Repaint(); }
            }
            GUILayout.EndArea();
            Handles.EndGUI();
            if (!m_paint) return;

            // Keys: Q / E or [ / ] rotate the next object (Shift = 15 degrees). Escape stops painting.
            if (e.type == EventType.KeyDown)
            {
                float step = e.shift ? 15f : 90f;
                if (e.keyCode == KeyCode.Q || e.keyCode == KeyCode.LeftBracket) { m_rotation -= step; e.Use(); Repaint(); }
                else if (e.keyCode == KeyCode.E || e.keyCode == KeyCode.RightBracket) { m_rotation += step; e.Use(); Repaint(); }
                else if (e.keyCode == KeyCode.Escape) { m_paint = false; DestroyGhost(); e.Use(); Repaint(); return; }
            }

            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var dist)) return;
            bool ground = Categories.Any(c => c.IsGround && c.Match(m_selected.name));
            var p = Snap(ray.GetPoint(dist), ground);

            UpdateGhost(p, ground);
            Handles.color = new Color(0.3f, 1f, 0.4f, 0.9f);
            if (ground) Handles.DrawWireCube(p + Vector3.up * 0.05f, new Vector3(TileSize, 0.1f, TileSize));
            else Handles.DrawWireDisc(p, Vector3.up, 1f);
            Handles.Label(p + Vector3.up * 2f, m_selected.name + "  " + Mathf.Repeat(m_rotation, 360f).ToString("0") + " deg\nclick / drag = place, Q/E = rotate, Esc = stop");
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag) view.Repaint();

            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                GUIUtility.hotControl = id;
                m_stroking = true;
                m_strokeCells.Clear();
                Undo.IncrementCurrentGroup();
                Undo.SetCurrentGroupName("Paint " + m_selected.name);
                m_strokeLast = ground ? p : ray.GetPoint(dist);
                m_pendingFirst = !ground && m_faceDrag;
                if (ground) PlaceTileOnce(p);
                else if (!m_pendingFirst) Place(m_selected, p, false);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && m_stroking && GUIUtility.hotControl == id)
            {
                if (ground) PlaceTileOnce(p);
                else StrokeObjects(ray.GetPoint(dist));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && GUIUtility.hotControl == id)
            {
                // A plain click with "Face drag direction" on: place it where clicked, current rotation.
                if (m_pendingFirst) Place(m_selected, new Vector3(m_strokeLast.x, 0f, m_strokeLast.z), false);
                m_pendingFirst = false;
                GUIUtility.hotControl = 0;
                m_stroking = false;
                Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
                e.Use();
            }
        }

        /// <summary>One tile per 5 m cell per stroke, never on a cell that already has a painted tile.</summary>
        void PlaceTileOnce(Vector3 cellCentre)
        {
            var key = new Vector2Int(Mathf.RoundToInt(cellCentre.x * 2f), Mathf.RoundToInt(cellCentre.z * 2f));
            if (!m_strokeCells.Add(key)) return;
            var arena = FindArena();
            var tiles = arena ? arena.Find("Ground/Tiles") : null;
            if (tiles)
                foreach (Transform t in tiles)
                {
                    var rs = t.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    var c = rs[0].bounds.center;
                    if (Mathf.Abs(c.x - cellCentre.x) < 1f && Mathf.Abs(c.z - cellCentre.z) < 1f) return;
                }
            Place(m_selected, cellCentre, true);
        }

        /// <summary>Evenly spaced row along the drag: one object every (its size + gap) metres.</summary>
        void StrokeObjects(Vector3 cursor)
        {
            var delta = cursor - m_strokeLast;
            delta.y = 0f;
            float spacing = Footprint() + m_gap;
            if (m_pendingFirst)
            {
                if (delta.magnitude < 0.75f) return;
                var d0 = delta.normalized;
                m_rotation = Mathf.Round(Mathf.Atan2(d0.x, d0.z) * Mathf.Rad2Deg / 15f) * 15f;
                Place(m_selected, new Vector3(m_strokeLast.x, 0f, m_strokeLast.z), false);
                m_pendingFirst = false;
            }
            int guard = 0;
            while (delta.magnitude >= spacing && guard++ < 50)
            {
                var dir = delta.normalized;
                if (m_faceDrag) m_rotation = Mathf.Round(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg / 15f) * 15f;
                var next = m_strokeLast + dir * spacing;
                Place(m_selected, new Vector3(next.x, 0f, next.z), false);
                m_strokeLast = next;
                delta = cursor - m_strokeLast;
                delta.y = 0f;
            }
        }

        /// <summary>Size of the selected object along the stroke (largest horizontal side of the preview).</summary>
        float Footprint()
        {
            var go = m_ghost ? m_ghost : null;
            if (!go) return 2f;
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return 2f;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return Mathf.Max(0.5f, Mathf.Max(b.size.x, b.size.z));
        }

        static void RotateSelection(float degrees)
        {
            foreach (var go in Selection.gameObjects)
            {
                Undo.RecordObject(go.transform, "Rotate");
                go.transform.Rotate(0f, degrees, 0f, Space.World);
                EditorSceneManager.MarkSceneDirty(go.scene);
            }
        }

        static Vector2 s_gridOffset = new Vector2(TileSize * 0.5f, TileSize * 0.5f);
        static string s_gridScene;
        static int s_gridTileCount = -1;

        /// <summary>
        /// Where 5 m tile centres sit in this map. Ripped maps are not all on the same lattice (Downtown: x = 2.5 + 5k,
        /// z = 5k), so read it from the tiles already there: the most common centre position modulo 5 on each axis.
        /// </summary>
        static void RefreshGridOffset()
        {
            var arena = FindArena();
            var ground = arena ? arena.Find("Ground") : null;
            var scene = SceneManager.GetActiveScene().path;
            int count = ground ? ground.GetComponentsInChildren<Renderer>(true).Length : 0;
            if (scene == s_gridScene && count == s_gridTileCount) return;
            s_gridScene = scene;
            s_gridTileCount = count;
            s_gridOffset = new Vector2(TileSize * 0.5f, TileSize * 0.5f);
            if (!ground) return;
            var tiles = ground.GetComponentsInChildren<Renderer>(true)
                .Select(r => r.bounds)
                .Where(b => Mathf.Abs(b.size.x - TileSize) < 0.1f && Mathf.Abs(b.size.z - TileSize) < 0.1f)
                .ToList();
            if (tiles.Count == 0) return;
            float Mode(IEnumerable<float> values) => values
                .Select(v => Mathf.Round(Mathf.Repeat(v, TileSize) * 4f) / 4f % TileSize)
                .GroupBy(v => v).OrderByDescending(g => g.Count()).First().Key;
            s_gridOffset = new Vector2(Mode(tiles.Select(b => b.center.x)), Mode(tiles.Select(b => b.center.z)));
        }

        static Vector3 Snap(Vector3 p, bool ground)
        {
            if (!ground) return new Vector3(Mathf.Round(p.x * 2f) / 2f, 0f, Mathf.Round(p.z * 2f) / 2f);
            RefreshGridOffset();
            float ox = s_gridOffset.x, oz = s_gridOffset.y;
            return new Vector3(Mathf.Round((p.x - ox) / TileSize) * TileSize + ox, 0f, Mathf.Round((p.z - oz) / TileSize) * TileSize + oz);
        }

        /// <summary>Move painted tiles (Ground/Tiles) onto the map's own tile grid.</summary>
        static int SnapPaintedTiles()
        {
            var arena = FindArena();
            var tiles = arena ? arena.Find("Ground/Tiles") : null;
            if (!tiles) return 0;
            s_gridTileCount = -1;
            int moved = 0;
            foreach (Transform t in tiles)
            {
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var c = rs[0].bounds.center;
                var target = Snap(c, true);
                var d = new Vector3(target.x - c.x, 0f, target.z - c.z);
                if (d.sqrMagnitude < 0.0001f) continue;
                Undo.RecordObject(t, "Snap tiles");
                t.position += d;
                moved++;
            }
            if (moved > 0) EditorSceneManager.MarkSceneDirty(arena.gameObject.scene);
            return moved;
        }

        void Place(GameObject prefab, Vector3 pos, bool ground)
        {
            var arena = FindArena();
            if (!arena) { EditorUtility.DisplayDialog("Level Designer", "This scene has no Arena. Create a level scene first (step 1).", "OK"); return; }
            var parent = Child(Child(arena, ground ? "Ground" : "FallingObjects"), ground ? "Tiles" : "Placed");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, arena.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(go, "Place " + prefab.name);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            float yaw = m_rotation;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0) * prefab.transform.rotation;
            AlignToCursor(go, pos, ground);
            if (m_autoBehaviour && !ground) ApplyBehaviour(new[] { go });
            EditorSceneManager.MarkSceneDirty(go.scene);
            m_placedCount++;
            Repaint();
        }

        // ---------------------------------------------------------------- routes

        RouteSettings SelectedRoute()
        {
            var go = Selection.activeGameObject;
            return go ? go.GetComponentInParent<RouteSettings>() : null;
        }

        void StartRoute(RouteSettings existing)
        {
            var arena = FindArena();
            if (!arena) { EditorUtility.DisplayDialog("Level Designer", "Open a level scene first.", "OK"); return; }
            if (existing) m_route = existing.transform;
            else
            {
                var folder = Child(Child(arena, "Movables"), m_routeKind == RouteSettings.RouteKind.Cars ? "CarPaths" : "CharacterPaths");
                int n = 1;
                while (folder.Find($"Route_{n}")) n++;
                var go = new GameObject($"Route_{n}");
                Undo.RegisterCreatedObjectUndo(go, "New route");
                go.transform.SetParent(folder, false);
                ApplyRouteSettings(go.AddComponent<RouteSettings>());
                m_route = go.transform;
            }
            m_routeMode = true;
            m_paint = false;
            DestroyGhost();
            Selection.activeGameObject = m_route.gameObject;
            SceneView.lastActiveSceneView?.Focus();
        }

        void FinishRoute()
        {
            m_routeMode = false;
            if (m_route)
            {
                var r = m_route.GetComponent<RouteSettings>();
                if (r && r.Points().Count < 2) { Debug.LogWarning("[LevelDesigner] a route needs at least 2 points: removed"); Undo.DestroyObjectImmediate(m_route.gameObject); }
                else if (m_route) Selection.activeGameObject = m_route.gameObject;
            }
            m_route = null;
            Repaint();
        }

        void ApplyRouteSettings(RouteSettings r)
        {
            Undo.RecordObject(r, "Route settings");
            r.Kind = m_routeKind; r.Loop = m_routeLoop; r.Speed = m_routeSpeed; r.Count = m_routeCount; r.BrakeForHoles = m_routeBrake;
            r.Prefabs = new List<GameObject>(m_routePrefabs);
            EditorUtility.SetDirty(r);
            EditorSceneManager.MarkSceneDirty(r.gameObject.scene);
        }

        static void ReverseRoute(RouteSettings r)
        {
            var cps = r.transform.Cast<Transform>().Where(c => c.name.StartsWith("CP")).OrderBy(c => c.name).ToList();
            Undo.RecordObjects(cps.Select(c => (Object)c.gameObject).ToArray(), "Reverse route");
            for (int i = 0; i < cps.Count; i++) cps[i].name = $"CP_tmp_{i}";
            for (int i = 0; i < cps.Count; i++) cps[i].name = $"CP_{cps.Count - 1 - i:000}";
            EditorSceneManager.MarkSceneDirty(r.gameObject.scene);
        }

        void RouteSceneGUI(SceneView view)
        {
            if (!m_route) { m_routeMode = false; return; }
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(id);
            var route = m_route.GetComponent<RouteSettings>();
            var pts = route.Points();

            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(10, 10, 300, 64), EditorStyles.helpBox);
            GUILayout.Label($"Drawing {m_route.name}: {pts.Count} points", EditorStyles.miniBoldLabel);
            GUILayout.Label("click = add point · Backspace = undo point · Enter/Esc = finish", EditorStyles.miniLabel);
            if (GUILayout.Button("Finish route")) { FinishRoute(); e.Use(); }
            GUILayout.EndArea();
            Handles.EndGUI();
            if (!m_routeMode) return;

            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Backspace && pts.Count > 0)
                {
                    var last = m_route.Cast<Transform>().Where(c => c.name.StartsWith("CP")).OrderBy(c => c.name).Last();
                    Undo.DestroyObjectImmediate(last.gameObject);
                    e.Use();
                    return;
                }
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape) { FinishRoute(); e.Use(); return; }
            }

            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var dist)) return;
            var p = ray.GetPoint(dist);
            p = new Vector3(Mathf.Round(p.x * 2f) / 2f, 0f, Mathf.Round(p.z * 2f) / 2f);
            Handles.color = Color.yellow;
            Handles.DrawWireDisc(p, Vector3.up, 0.6f);
            if (pts.Count > 0) Handles.DrawDottedLine(pts[pts.Count - 1] + Vector3.up * 0.15f, p + Vector3.up * 0.15f, 4f);
            if (e.type == EventType.MouseMove) view.Repaint();

            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                var cp = new GameObject($"CP_{pts.Count:000}");
                Undo.RegisterCreatedObjectUndo(cp, "Route point");
                cp.transform.SetParent(m_route, false);
                cp.transform.position = p;
                EditorSceneManager.MarkSceneDirty(cp.scene);
                e.Use();
            }
        }

        // ---------------------------------------------------------------- people

        static IEnumerable<GameObject> PeopleInScene()
        {
            var arena = FindArena();
            if (!arena) yield break;
            var seen = new HashSet<GameObject>();
            foreach (var a in arena.GetComponentsInChildren<Animator>(true))
            {
                if (!a.GetComponentInChildren<SkinnedMeshRenderer>(true)) continue;
                var root = PrefabUtility.GetOutermostPrefabInstanceRoot(a.gameObject) ?? a.gameObject;
                if (seen.Add(root)) yield return root;
            }
        }

        int ApplyBehaviour(IEnumerable<GameObject> targets)
        {
            int n = 0;
            foreach (var go in targets)
            {
                if (!go || !go.GetComponentInChildren<SkinnedMeshRenderer>(true) || !go.GetComponentInChildren<Animator>(true)) continue;
                var cb = go.GetComponent<CharacterBehaviour>() ?? Undo.AddComponent<CharacterBehaviour>(go);
                Undo.RecordObject(cb, "Behaviour");
                cb.Style = m_style;
                cb.PanicWhenHoleNear = m_panic;
                EditorUtility.SetDirty(cb);
                EditorSceneManager.MarkSceneDirty(go.scene);
                m_previewClips.Clear();
                n++;
            }
            return n;
        }

        void PreviewTick()
        {
            if (!m_preview || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var set = CharacterAnimationSet.Current;
            if (!set) return;
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            if (EditorApplication.timeSinceStartup > m_previewRefresh)
            {
                m_previewRefresh = EditorApplication.timeSinceStartup + 2.0;
                var arena = FindArena();
                var live = arena ? arena.GetComponentsInChildren<Animator>(true).Where(a => a.isHuman && a.GetComponentInChildren<SkinnedMeshRenderer>(true)).Take(300).ToList() : new List<Animator>();
                foreach (var dead in m_previewClips.Keys.Where(k => !live.Contains(k)).ToList()) m_previewClips.Remove(dead);
                foreach (var a in live)
                {
                    if (m_previewClips.ContainsKey(a)) continue;
                    var cb = a.GetComponentInParent<CharacterBehaviour>();
                    var c = cb && cb.Style != CharacterStyle.Random ? set.ForStyle(cb.Style)
                        : CharacterAnimationSet.Pick(UnityEngine.Random.value < set.IdleDanceChance ? set.Dance : set.Idle);
                    var clip = c ? c.animationClips.FirstOrDefault() : null;
                    if (clip) m_previewClips[a] = clip;
                }
            }
            AnimationMode.BeginSampling();
            foreach (var kv in m_previewClips)
            {
                if (!kv.Key || !kv.Value) continue;
                float offset = (kv.Key.GetInstanceID() & 1023) * 0.013f;
                AnimationMode.SampleAnimationClip(kv.Key.gameObject, kv.Value, (float)((EditorApplication.timeSinceStartup + offset) % kv.Value.length));
            }
            AnimationMode.EndSampling();
            SceneView.RepaintAll();
        }

        void StopPreview()
        {
            m_preview = false;
            m_previewClips.Clear();
            if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
        }

        void AddSpawnPoint()
        {
            var arena = FindArena();
            if (!arena) return;
            var root = Child(arena, "SpawnPoints");
            var view = SceneView.lastActiveSceneView;
            var p = view ? view.pivot : Vector3.zero;
            var go = new GameObject("SpawnPoint");
            Undo.RegisterCreatedObjectUndo(go, "Add spawn point");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(p.x, 0f, p.z);
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        static Transform FindArena()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var r in scene.GetRootGameObjects())
            {
                if (r.name == "Arena") return r.transform;
                var a = r.transform.Find("Arena");
                if (a) return a;
            }
            return null;
        }

        static Transform Child(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t) return t;
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ------------------------------------------------------------------ create level

        void CreateLevel(string templateScene)
        {
            var name = string.Concat(m_newName.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'));
            if (string.IsNullOrEmpty(name)) { EditorUtility.DisplayDialog("Level Designer", "Enter a scene name.", "OK"); return; }
            var templatePath = GameSetup.FindScenePath(templateScene);
            if (templatePath == null) { EditorUtility.DisplayDialog("Level Designer", $"Template scene {templateScene} not found.", "OK"); return; }
            if (!Directory.Exists(LevelsFolder)) AssetDatabase.CreateFolder("Assets/_Game", "Levels");
            var path = $"{LevelsFolder}/{name}.unity";
            if (File.Exists(path) && !EditorUtility.DisplayDialog("Level Designer", $"{path} exists. Overwrite?", "Overwrite", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // CopyAsset refuses to overwrite: free the target first (and leave it if it is open).
            if (File.Exists(path))
            {
                if (SceneManager.GetActiveScene().path == path) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(path);
            }
            if (!AssetDatabase.CopyAsset(templatePath, path))
            {
                EditorUtility.DisplayDialog("Level Designer", $"Could not create {path}.", "OK");
                return;
            }
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var arena = FindArena();
            if (!arena) { Debug.LogError("[LevelDesigner] template has no Arena"); return; }

            if (m_template != Template.CopyWholeMap)
            {
                var keep = m_template == Template.EmptyGround
                    ? new HashSet<string> { "MapBounds", "Ground" }
                    : new HashSet<string> { "MapBounds", "Ground", "SpawnPoints" };
                foreach (Transform c in arena.Cast<Transform>().ToList())
                    if (!keep.Contains(c.name)) Object.DestroyImmediate(c.gameObject);
                // Other root objects: keep only lighting / volumes.
                foreach (var r in scene.GetRootGameObjects())
                {
                    if (arena.IsChildOf(r.transform)) continue;
                    bool lighting = r.GetComponentInChildren<Light>(true) || r.GetComponentInChildren<UnityEngine.Rendering.Volume>(true) || r.GetComponentInChildren<ReflectionProbe>(true);
                    if (!lighting) Object.DestroyImmediate(r);
                }
                // Siblings of Arena under the same root (old managers, towers...) go too.
                if (arena.parent)
                    foreach (Transform s in arena.parent.Cast<Transform>().ToList())
                        if (s != arena && !s.GetComponentInChildren<Light>(true)) Object.DestroyImmediate(s.gameObject);
                Child(arena, "FallingObjects");
            }

            if (m_template == Template.EmptyGround) BuildFlatGround(arena);
            Child(arena, "SpawnPoints");

            EditorSceneManager.SaveScene(scene);
            m_displayName = ObjectNames.NicifyVariableName(name);
            m_newName = NextFreeName(name);
            m_position = -1;
            Debug.Log($"[LevelDesigner] created {path} from {templateScene} ({m_template})");
        }

        static string NextFreeName(string name)
        {
            var stem = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            for (int i = 2; i < 1000; i++)
                if (!File.Exists($"{LevelsFolder}/{stem}{i}.unity")) return stem + i;
            return name + "_new";
        }

        void BuildFlatGround(Transform arena)
        {
            var ground = Child(arena, "Ground");
            foreach (Transform c in ground.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
            // The play area comes from the ground: drop the template's own area markers.
            var bounds = arena.Find("MapBounds");
            if (bounds)
            {
                foreach (var m in bounds.GetComponentsInChildren<SpriteMask>(true)) Object.DestroyImmediate(m.gameObject);
                foreach (var c in bounds.GetComponentsInChildren<Collider>(true).ToList())
                    if (c) Object.DestroyImmediate(c.gameObject);
            }
            foreach (var c in arena.GetComponentsInChildren<Collider>(true).Where(c => c.name == "GroundCollider").ToList()) Object.DestroyImmediate(c.gameObject);

            var tile = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/GridPainter_City_Ground_Blank.prefab");
            var tiles = Child(ground, "Tiles");
            float w = m_tilesX * TileSize, l = m_tilesZ * TileSize;
            if (tile)
                for (int z = 0; z < m_tilesZ; z++)
                    for (int x = 0; x < m_tilesX; x++)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(tile, arena.gameObject.scene);
                        go.transform.SetParent(tiles, false);
                        go.transform.position = new Vector3(-w * 0.5f + (x + 0.5f) * TileSize, 0f, -l * 0.5f + (z + 0.5f) * TileSize);
                    }
            var col = new GameObject("GroundCollider");
            col.transform.SetParent(ground, false);
            var box = col.AddComponent<BoxCollider>();
            box.center = new Vector3(0, -0.5f, 0);
            box.size = new Vector3(w, 1f, l);
        }

        /// <summary>Dev check of the whole flow: empty level, a few objects, add to list, play.</summary>
        [MenuItem("Tools/Hole Dev/Level Designer Self Test")]
        static void SelfTest()
        {
            var w = CreateInstance<LevelDesignerWindow>();
            w.m_newName = "DesignerTest";
            w.m_template = Template.EmptyGround;
            w.m_tilesX = 10; w.m_tilesZ = 10;
            w.m_templateLevel = 0;
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            w.CreateLevel(db.Levels[0].SceneName);
            string[] objects = { "City_Building_M_Pink_3F_001", "City_Building_M_Blue_2F_001", "City_Vehicles_Car_01", "Character_Male_Police_01", "Character_BusinessWoman_01" };
            int placed = 0;
            for (int i = 0; i < objects.Length; i++)
            {
                var guid = AssetDatabase.FindAssets(objects[i] + " t:Prefab", new[] { PrefabFolder }).FirstOrDefault();
                var prefab = guid != null ? AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)) : null;
                if (!prefab) continue;
                for (int k = 0; k < 4; k++) { w.Place(prefab, new Vector3(-15f + i * 7f, 0f, -12f + k * 6f), false); placed++; }
            }
            Debug.Log($"[LevelDesigner] self test placed {placed} objects");
            w.m_displayName = "Designer Test"; w.m_goal = 30; w.m_time = 120; w.m_bots = 1; w.m_position = db.Levels.Count + 1;
            w.PlayThisLevel();
            DestroyImmediate(w);
        }

        [MenuItem("Tools/Hole Dev/Level Designer Expand Test")]
        static void ExpandTest()
        {
            // Throwaway level next to whatever is open: 4x4 tiles with an old small collider + area marker,
            // expand by 3 tiles per side, then convert it like the game does and report the play area.
            var active = SceneManager.GetActiveScene();
            var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            var arena = new GameObject("Arena").transform;
            var ground = new GameObject("Ground").transform; ground.SetParent(arena);
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/GridPainter_City_Ground_Blank.prefab");
            for (int z = 0; z < 4; z++) for (int x = 0; x < 4; x++)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(tile, temp);
                t.transform.SetParent(ground); t.transform.position = new Vector3(-7.5f + x * 5f, 0, -7.5f + z * 5f);
            }
            var old = new GameObject("GroundCollider").AddComponent<BoxCollider>(); old.transform.SetParent(ground); old.size = new Vector3(20, 1, 20); old.center = new Vector3(0, -0.5f, 0);
            var bounds = new GameObject("MapBounds").transform; bounds.SetParent(arena);
            var warn = new GameObject("WarningTrigger").AddComponent<BoxCollider>(); warn.transform.SetParent(bounds); warn.size = new Vector3(21, 5, 21);
            new GameObject("FallingObjects").transform.SetParent(arena);
            var w = CreateInstance<LevelDesignerWindow>();
            w.ExpandGround(3, FillTiles[1].Prefab);
            DestroyImmediate(w);
            var path = $"{LevelsFolder}/DesignerExpandTest.unity";
            EditorSceneManager.SaveScene(temp, path);
            var map = MapRuntime.Build(temp);
            File.WriteAllText("Temp/dev_expand.txt", $"tiles={ground.GetComponentsInChildren<Renderer>().Length} playBounds={map.PlayBounds.center}/{map.PlayBounds.size} onGroundAt(20,20)={map.IsOnGround(new Vector3(20, 0, 20))} onGroundAt(30,0)={map.IsOnGround(new Vector3(30, 0, 0))} custom={map.IsCustomLevel}");
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(temp, true);
            AssetDatabase.DeleteAsset(path);
        }

        [MenuItem("Tools/Hole Dev/Level Designer Drag Test")]
        static void DragTest()
        {
            var active = SceneManager.GetActiveScene();
            var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            new GameObject("Arena");
            var w = CreateInstance<LevelDesignerWindow>();
            var sb = new System.Text.StringBuilder();
            // Objects: a 20 m drag with a car (about 3.7 m long) and a 0.5 m gap.
            w.m_selected = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/City_Vehicles_S_Car_Black_0.prefab");
            w.m_faceDrag = true;
            w.UpdateGhost(Vector3.zero, false);
            w.m_strokeLast = Vector3.zero;
            w.m_pendingFirst = true;
            for (float x = 1f; x <= 20f; x += 1f) w.StrokeObjects(new Vector3(x, 0f, 0f));
            var cars = FindArena().Find("FallingObjects/Placed").Cast<Transform>().ToList();
            sb.AppendLine($"cars={cars.Count} footprint={w.Footprint():F2} xs={string.Join(",", cars.Select(c => c.GetComponentInChildren<Renderer>().bounds.center.x.ToString("F1")))} yaws={string.Join(",", cars.Select(c => c.eulerAngles.y.ToString("F0")))}");
            // Tiles: drag across 3 cells, passing each several times.
            w.DestroyGhost();
            w.m_selected = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/GridPainter_City_Ground_Blank.prefab");
            w.m_strokeCells.Clear();
            foreach (var x in new[] { 0f, 1f, 2f, 5f, 6f, 10f, 11f, 5f, 0f }) w.PlaceTileOnce(Snap(new Vector3(x, 0, 0), true));
            w.m_strokeCells.Clear();
            w.PlaceTileOnce(Snap(new Vector3(0, 0, 0), true)); // second stroke over an existing tile
            sb.AppendLine($"tiles={FindArena().Find("Ground/Tiles").childCount} (expected 3)");
            w.DestroyGhost();
            DestroyImmediate(w);
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(temp, true);
            File.WriteAllText("Temp/dev_drag.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Level Designer Tile Test")]
        static void TileTest()
        {
            var sb = new System.Text.StringBuilder();
            s_gridTileCount = -1;
            RefreshGridOffset();
            sb.AppendLine($"grid offset={s_gridOffset}");
            var w = CreateInstance<LevelDesignerWindow>();
            w.m_selected = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/GridPainter_City_Ground_Blank.prefab");
            foreach (var q in new[] { new Vector3(-31f, 0, 1.2f), new Vector3(-33.9f, 0, 4.1f), new Vector3(-36.2f, 0, -2.4f) })
            {
                var cell = Snap(q, true);
                w.Place(w.m_selected, cell, true);
                var t = FindArena().Find("Ground/Tiles").Cast<Transform>().Last();
                var b = t.GetComponentInChildren<Renderer>().bounds;
                sb.AppendLine($"click {q.x},{q.z} -> tile centre ({b.center.x:F2},{b.center.z:F2}) size {b.size.x:F2}");
                Undo.DestroyObjectImmediate(t.gameObject);
            }
            DestroyImmediate(w);
            sb.AppendLine($"snapped user tiles: {SnapPaintedTiles()}");
            File.WriteAllText("Temp/dev_tile.txt", sb.ToString());
        }

        const string RouteTestScene = "DesignerRouteTest";

        [MenuItem("Tools/Hole Dev/Level Designer Routes Test")]
        static void RoutesTest()
        {
            var userScene = SceneManager.GetActiveScene();
            var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            var light = new GameObject("Light").AddComponent<Light>(); light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(50, -30, 0);
            var arena = new GameObject("Arena").transform;
            arena.position = new Vector3(1000, 0, 0);
            var ground = new GameObject("Ground").transform; ground.SetParent(arena, false);
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/GridPainter_City_Ground_Blank.prefab");
            for (int z = 0; z < 8; z++) for (int x = 0; x < 8; x++)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(tile, temp);
                t.transform.SetParent(ground); t.transform.position = new Vector3(1000 - 17.5f + x * 5f, 0, -17.5f + z * 5f);
            }
            new GameObject("FallingObjects").transform.SetParent(arena, false);
            var w = CreateInstance<LevelDesignerWindow>();
            GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{n}.prefab");
            // Car loop.
            w.m_routeKind = RouteSettings.RouteKind.Cars; w.m_routeLoop = true; w.m_routeSpeed = 5.5f; w.m_routeCount = 3;
            w.m_routePrefabs = new List<GameObject> { P("City_Vehicles_S_Car_Black_0"), P("City_Vehicles_S_Taxi") };
            w.StartRoute(null);
            foreach (var q in new[] { new Vector3(-12, 0, -12), new Vector3(12, 0, -12), new Vector3(12, 0, 12), new Vector3(-12, 0, 12) })
            { var cp = new GameObject($"CP_{w.m_route.childCount:000}"); cp.transform.SetParent(w.m_route); cp.transform.position = q + new Vector3(1000, 0, 0); }
            w.FinishRoute();
            // People walking back and forth.
            w.m_routeKind = RouteSettings.RouteKind.People; w.m_routeLoop = false; w.m_routeSpeed = 1.4f; w.m_routeCount = 2;
            w.m_routePrefabs = new List<GameObject> { P("Character_Male_Police_01") };
            w.StartRoute(null);
            foreach (var q in new[] { new Vector3(-8, 0, 0), new Vector3(8, 0, 0) })
            { var cp = new GameObject($"CP_{w.m_route.childCount:000}"); cp.transform.SetParent(w.m_route); cp.transform.position = q + new Vector3(1000, 0, 0); }
            w.FinishRoute();
            // A building standing on the right edge of the car loop: cars must queue in front of it.
            w.m_rotation = 0f;
            w.Place(P("City_Building_M_Blue_2F_001"), new Vector3(1012, 0, 0), false);
            // People with behaviours.
            var styles = new[] { CharacterStyle.Samba, CharacterStyle.Cry, CharacterStyle.Meditate, CharacterStyle.Random };
            for (int i = 0; i < styles.Length; i++)
            {
                w.Place(P("Character_BusinessWoman_01"), new Vector3(1000 - 6 + i * 4, 0, 6), false);
                var go = FindArena().Find("FallingObjects/Placed").Cast<Transform>().Last().gameObject;
                w.m_style = styles[i]; w.m_panic = i != 3;
                w.ApplyBehaviour(new[] { go });
            }
            DestroyImmediate(w);
            var path = $"{LevelsFolder}/{RouteTestScene}.unity";
            EditorSceneManager.SaveScene(temp, path);
            EditorSceneManager.CloseScene(temp, true);
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            db.Levels.RemoveAll(l => l.SceneName == RouteTestScene);
            db.Levels.Add(new LevelDef { SceneName = RouteTestScene, DisplayName = "Route Test", Goal = 999, TimeLimit = 300, Bots = 0 });
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            // Play it next to the user's open scene (nothing of theirs is touched or saved).
            var game = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(game);
            PlayerPrefs.SetString(DevPlaySceneKey, RouteTestScene);
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Hole Dev/Level Designer Routes Test (Clean Up)")]
        static void RoutesTestCleanup()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            var game = SceneManager.GetSceneByPath(GameScene);
            if (game.IsValid() && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(game, true);
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            db.Levels.RemoveAll(l => l.SceneName == RouteTestScene);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.DeleteAsset($"{LevelsFolder}/{RouteTestScene}.unity");
            GameSetup.SyncBuildSettings(db);
            Debug.Log("[LevelDesigner] routes test removed");
        }

        [MenuItem("Tools/Hole Dev/Level Designer Rotation Test")]
        static void RotationTest()
        {
            var active = SceneManager.GetActiveScene();
            var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            new GameObject("Arena");
            var w = CreateInstance<LevelDesignerWindow>();
            var sb = new System.Text.StringBuilder();
            foreach (var name in new[] { "City_Vehicles_S_Car_Black", "City_Vehicles_S_Car_Black_0", "City_Vehicles_S_Bus_0" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");
                if (!prefab) continue;
                foreach (var rot in new[] { 0f, 90f })
                {
                    w.m_rotation = rot;
                    w.Place(prefab, new Vector3(10f, 0f, 10f), false);
                    var go = FindArena().Find("FallingObjects/Placed").Cast<Transform>().Last().gameObject;
                    var rs = go.GetComponentsInChildren<Renderer>();
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    sb.AppendLine($"{name} rot={rot}: centre=({b.center.x:F1},{b.center.z:F1}) size=({b.size.x:F1},{b.size.z:F1}) minY={b.min.y:F2} palette={(PivotOffset(prefab) < 3f)}");
                }
            }
            DestroyImmediate(w);
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(temp, true);
            File.WriteAllText("Temp/dev_rotation.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Level Designer Self Test (Clean Up)")]
        static void SelfTestCleanup()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            db.Levels.RemoveAll(l => l.SceneName == "DesignerTest");
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.DeleteAsset($"{LevelsFolder}/DesignerTest.unity");
            GameSetup.SyncBuildSettings(db);
            Debug.Log($"[LevelDesigner] self test removed, {db.Levels.Count} levels");
        }

        // ------------------------------------------------------------------ level list / play

        void LoadSettings(LevelDef d, int index)
        {
            m_displayName = d.DisplayName; m_goal = d.Goal; m_time = d.TimeLimit; m_bots = d.Bots;
            m_botSkill = d.BotSkill; m_botStartLevel = d.BotStartLevel; m_coins = d.CoinReward; m_position = index + 1;
        }

        bool SaveToLevelList()
        {
            var scene = SceneManager.GetActiveScene();
            if (!FindArena()) { EditorUtility.DisplayDialog("Level Designer", "Open a level scene (with an Arena) first.", "OK"); return false; }
            if (string.IsNullOrEmpty(scene.path)) { EditorUtility.DisplayDialog("Level Designer", "Save the scene first.", "OK"); return false; }
            EditorSceneManager.SaveScene(scene);
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(LevelsAsset);
            int existing = db.Levels.FindIndex(x => x.SceneName == scene.name);
            var def = existing >= 0 ? db.Levels[existing] : new LevelDef();
            def.SceneName = scene.name; def.DisplayName = m_displayName; def.Goal = m_goal; def.TimeLimit = m_time;
            def.Bots = m_bots; def.BotSkill = m_botSkill; def.BotStartLevel = m_botStartLevel; def.CoinReward = m_coins;
            if (existing >= 0) db.Levels.RemoveAt(existing);
            db.Levels.Insert(Mathf.Clamp(m_position - 1, 0, db.Levels.Count), def);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            GameSetup.SyncBuildSettings(db);
            Debug.Log($"[LevelDesigner] {scene.name} is now level {db.Levels.IndexOf(def) + 1} of {db.Levels.Count}");
            return true;
        }

        void PlayThisLevel()
        {
            if (!SaveToLevelList()) return;
            PlayerPrefs.SetString(DevPlaySceneKey, SceneManager.GetActiveScene().name);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
    }
}
