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
            m_prefabs.Clear();
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            DestroyGhost();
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
            DrawPalette();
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

        void DrawPalette()
        {
            EditorGUILayout.LabelField("2. Place objects", EditorStyles.boldLabel);
            if (EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("Play mode is on: anything placed now disappears when you stop. Stop Play mode to design.", MessageType.Warning);
            EditorGUILayout.HelpBox("Pick an object, then left-click in the Scene view to place it (Paint on). " +
                                    "Ground tiles snap to a 5 m grid. Move/rotate/delete placed objects with the normal Unity tools. Ctrl+Z undoes.", MessageType.None);
            m_category = GUILayout.Toolbar(m_category, Categories.Select(c => c.Label).ToArray());
            m_search = EditorGUILayout.TextField("Search", m_search);
            using (new EditorGUILayout.HorizontalScope())
            {
                bool paint = GUILayout.Toggle(m_paint, "Paint in Scene view", "Button");
                if (paint != m_paint) { m_paint = paint; if (!paint) DestroyGhost(); }
            }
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
            Handles.Label(p + Vector3.up * 2f, m_selected.name + "  " + Mathf.Repeat(m_rotation, 360f).ToString("0") + " deg\nclick = place, Q/E = rotate, Esc = stop");
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag) view.Repaint();

            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                GUIUtility.hotControl = id;
                Place(m_selected, p, ground);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                e.Use();
            }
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

        static Vector3 Snap(Vector3 p, bool ground)
        {
            float s = ground ? TileSize : 0.5f;
            float off = ground ? TileSize * 0.5f : 0f;
            return new Vector3(Mathf.Round((p.x - off) / s) * s + off, 0f, Mathf.Round((p.z - off) / s) * s + off);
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
            EditorSceneManager.MarkSceneDirty(go.scene);
            m_placedCount++;
            Repaint();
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
