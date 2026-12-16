using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Hand layout of the 5 level maps (asked 2026-12-16): "Dọn trống map" takes every item off the map into a tray
    /// (HandLayoutKit: one template per kind with the count the map had), then the items go back by hand with a brush
    /// in the Scene view (drag: scatter the selected kind, Shift+drag: take items off again), piles one click a pile.
    /// The window shows per kind how many are placed against the count the map had. Fences can stay where they are.
    /// Everything is one Undo step per stroke; the scene is saved with Ctrl+S as usual.
    /// </summary>
    public class MapHandLayoutWindow : EditorWindow
    {
        static readonly string[] Scenes = { "L_Map10_A", "L_Map9_A", "L_Map2_A", "L_Map5_A", "L_Map8_A" };
        static readonly string[] SceneLabels = { "1. Công viên (Map10)", "2. Lâu đài (Map9)", "3. Bãi biển (Map2)", "4. Sở thú (Map5)", "5. Tuyết (Map8)" };
        const string KitRoot = "Assets/_Game/Editor/HandLayoutKits";

        int m_map;
        HandLayoutKit m_kit;
        int m_sel = -1;
        bool m_paint;
        bool m_keepFences = true;
        float m_radius = 6f;
        int m_perDab = 3;
        float m_tight = 0.9f;
        bool m_randomTurn = true;
        bool m_eraseOnlySelected = true;
        Vector2 m_scroll;

        // Counts placed per entry, what stands on the map (for spacing) and the land mask: rebuilt when the hierarchy changes.
        int[] m_placed;
        readonly List<(Vector2 p, float r, Transform t)> m_occ = new List<(Vector2, float, Transform)>();
        readonly List<Rect> m_land = new List<Rect>();
        bool m_dirty = true;
        Vector3 m_lastDab;
        int m_undoGroup;

        // Its own menu on the main bar (user 2026-12-16: "thanh tool khác cho dễ chọn"): the window, or straight into one map.
        [MenuItem("Xếp Map/Mở cửa sổ xếp tay map %#m", false, 0)]
        static void Open() => GetWindow<MapHandLayoutWindow>("Xếp tay map");
        [MenuItem("Xếp Map/1. Công viên (Map10)", false, 20)] static void Open0() => OpenMap(0);
        [MenuItem("Xếp Map/2. Lâu đài (Map9)", false, 21)] static void Open1() => OpenMap(1);
        [MenuItem("Xếp Map/3. Bãi biển (Map2)", false, 22)] static void Open2() => OpenMap(2);
        [MenuItem("Xếp Map/4. Sở thú (Map5)", false, 23)] static void Open3() => OpenMap(3);
        [MenuItem("Xếp Map/5. Tuyết (Map8)", false, 24)] static void Open4() => OpenMap(4);

        /// <summary>The window on that map, the map's scene opened (asking to save the scene open now if it changed).</summary>
        static void OpenMap(int map)
        {
            var w = GetWindow<MapHandLayoutWindow>("Xếp tay map");
            w.m_map = map;
            w.m_paint = false;
            w.LoadKit();
            if (!w.MapScene().IsValid() && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(w.ScenePath, OpenSceneMode.Single);
            w.Repaint();
        }

        void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.hierarchyChanged += MarkDirty;
            Undo.undoRedoPerformed += MarkDirty;
            LoadKit();
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            EditorApplication.hierarchyChanged -= MarkDirty;
            Undo.undoRedoPerformed -= MarkDirty;
        }

        void MarkDirty() { m_dirty = true; Repaint(); }

        string SceneName => Scenes[m_map];
        string ScenePath => $"Assets/_Game/Levels/Generated/{SceneName}.unity";
        string KitDir => $"{KitRoot}/{SceneName}";

        void LoadKit()
        {
            m_kit = AssetDatabase.LoadAssetAtPath<HandLayoutKit>($"{KitDir}/kit.asset");
            m_sel = -1;
            m_dirty = true;
        }

        Scene MapScene()
        {
            var s = SceneManager.GetSceneByPath(ScenePath);
            return s.IsValid() && s.isLoaded ? s : default;
        }

        static Transform Container(Scene s)
        {
            if (!s.IsValid()) return null;
            foreach (var r in s.GetRootGameObjects())
            {
                var f = r.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "FallingObjects");
                if (f) return f.childCount == 1 ? f.GetChild(0) : f;
            }
            return null;
        }

        static string BaseName(string n) => Regex.Replace(n, @"\s*\(\d+\)$", "");

        // ------------------------------------------------------------------------------------------------ window

        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            m_map = EditorGUILayout.Popup("Map", m_map, SceneLabels);
            if (EditorGUI.EndChangeCheck()) { m_paint = false; LoadKit(); }

            var scene = MapScene();
            if (!scene.IsValid())
            {
                EditorGUILayout.HelpBox("Map này chưa mở.", MessageType.Info);
                if (GUILayout.Button("Mở map", GUILayout.Height(28)) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (m_dirty) Rebuild(scene);

            if (!m_kit)
            {
                EditorGUILayout.HelpBox("Chưa có khay cho map này. \"Dọn trống map\" gom hết món trên map vào khay (ghi lại số lượng từng loại), map trống để xếp tay lại. Scene chỉ đổi khi anh lưu (Ctrl+S); muốn quay lại thì không lưu, hoặc lấy lại scene từ git.", MessageType.Info);
                m_keepFences = EditorGUILayout.ToggleLeft("Giữ nguyên hàng rào (không dọn)", m_keepFences);
                if (GUILayout.Button("Dọn trống map → khay", GUILayout.Height(32)))
                    if (EditorUtility.DisplayDialog("Dọn trống map", $"Gom hết món của {SceneLabels[m_map]} vào khay và xoá khỏi map?\n\nChưa lưu scene thì vẫn quay lại được (không lưu, hoặc Ctrl+Z).", "Dọn", "Thôi"))
                        Clear(scene);
                return;
            }

            int total = m_kit.Entries.Sum(e => e.Target * Mathf.Max(1, e.PileSize));
            int placedItems = m_kit.Entries.Select((e, i) => Mathf.Min(m_placed[i], e.Target) * Mathf.Max(1, e.PileSize)).Sum();
            EditorGUILayout.LabelField($"Đã đặt {placedItems} / {total} món  (khay tạo {m_kit.Created})", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                var c = GUI.backgroundColor;
                GUI.backgroundColor = m_paint ? new Color(0.5f, 1f, 0.5f) : c;
                if (GUILayout.Button(m_paint ? "CỌ ĐANG BẬT (bấm để tắt)" : "Bật cọ", GUILayout.Height(30))) { m_paint = !m_paint; SceneView.RepaintAll(); }
                GUI.backgroundColor = c;
            }
            m_radius = EditorGUILayout.Slider("Cỡ cọ (m)", m_radius, 0.5f, 60f);
            m_perDab = EditorGUILayout.IntSlider("Số món mỗi lần chấm", m_perDab, 1, 40);
            m_tight = EditorGUILayout.Slider("Khoảng cách (1 = sát nhau)", m_tight, 0.5f, 2f);
            m_randomTurn = EditorGUILayout.ToggleLeft("Xoay ngẫu nhiên", m_randomTurn);
            m_eraseOnlySelected = EditorGUILayout.ToggleLeft("Shift+kéo chỉ xoá loại đang chọn", m_eraseOnlySelected);
            EditorGUILayout.HelpBox("Chọn một loại bên dưới, bật cọ, kéo chuột trên Scene để rải. Đống: mỗi lần bấm đặt một đống. Shift+kéo: xoá (trả về khay). Alt+kéo: xoay camera như thường. Đặt xong vẫn kéo/xoay từng món bằng tay được.", MessageType.None);

            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            for (int i = 0; i < m_kit.Entries.Count; i++)
            {
                var e = m_kit.Entries[i];
                using (new EditorGUILayout.HorizontalScope(i == m_sel ? "SelectionRect" : "box"))
                {
                    var tex = e.Prefab ? AssetPreview.GetAssetPreview(e.Prefab) ?? AssetPreview.GetMiniThumbnail(e.Prefab) : null;
                    GUILayout.Label(tex, GUILayout.Width(48), GUILayout.Height(48));
                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Label(e.PileSize > 0 ? $"{e.Key}  · đống {e.PileSize} món" : e.Key, EditorStyles.boldLabel);
                        int left = e.Target - m_placed[i];
                        var st = new GUIStyle(EditorStyles.label);
                        st.normal.textColor = left == 0 ? new Color(0.2f, 0.7f, 0.2f) : left < 0 ? new Color(0.9f, 0.3f, 0.2f) : st.normal.textColor;
                        string unit = e.PileSize > 0 ? "đống" : "món";
                        GUILayout.Label($"Level {e.Level}   đã đặt {m_placed[i]} / {e.Target} {unit}" + (left > 0 ? $"   (còn {left})" : left < 0 ? $"   (thừa {-left})" : "   ✓ đủ") + (e.OnLand ? "" : "   [trên nước]"), st);
                    }
                    if (GUILayout.Button(i == m_sel ? "Đang chọn" : "Chọn", GUILayout.Width(80), GUILayout.Height(40))) { m_sel = i; m_paint = true; SceneView.RepaintAll(); }
                }
            }
            EditorGUILayout.EndScrollView();
            if (AssetPreview.IsLoadingAssetPreviews()) Repaint();
        }

        // ------------------------------------------------------------------------------------------------ clear

        void Clear(Scene scene)
        {
            var container = Container(scene);
            if (!container) { EditorUtility.DisplayDialog("Dọn trống map", "Không tìm thấy FallingObjects trong scene.", "OK"); return; }
            Rebuild(scene);
            if (!Directory.Exists(KitDir)) Directory.CreateDirectory(KitDir);
            AssetDatabase.Refresh();

            var kit = CreateInstance<HandLayoutKit>();
            kit.Scene = SceneName;
            kit.Created = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            var groups = new Dictionary<string, (HandLayoutKit.Entry e, Transform sample, List<Transform> all, int land)>();
            foreach (Transform folder in container)
            {
                if (m_keepFences && folder.name.StartsWith("Items_wall_")) continue;
                foreach (Transform t in folder)
                {
                    bool pile = t.name.StartsWith("Pile_");
                    var tags = pile ? t.GetComponentsInChildren<ItemLevelTag>(true) : t.GetComponents<ItemLevelTag>();
                    if (tags.Length == 0) continue;
                    var key = BaseName(tags[0].name);
                    int level = tags[0].Level, size = pile ? tags.Length : 0;
                    var id = $"{key}|{level}|{size}";
                    if (!groups.TryGetValue(id, out var g))
                    {
                        var b = Bounds(t);
                        g = (new HandLayoutKit.Entry
                        {
                            Key = key, Level = level, PileSize = size, Folder = folder.name,
                            Radius = Mathf.Max(0.3f, Mathf.Max(b.extents.x, b.extents.z)), Y = t.position.y,
                        }, t, new List<Transform>(), 0);
                    }
                    g.all.Add(t);
                    if (OnLand(new Vector2(t.position.x, t.position.z))) g.land++;
                    groups[id] = g;
                }
            }

            var log = new StringBuilder($"Dọn {SceneName} {kit.Created}\n");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            foreach (var g in groups.Values.OrderBy(g => g.e.Level).ThenBy(g => g.e.Key).ThenBy(g => g.e.PileSize))
            {
                var e = g.e;
                e.Target = g.all.Count;
                e.OnLand = g.land * 2 >= g.all.Count;
                e.Prefab = SaveTemplate(g.sample, $"{KitDir}/{e.Key}_L{e.Level}{(e.PileSize > 0 ? "_pile" + e.PileSize : "")}.prefab");
                var seen = new HashSet<string>();
                foreach (var t in g.all)
                    foreach (var rr in t.GetComponentsInChildren<RouteRider>(true))
                        if (rr.Points.Count >= 2 && seen.Add($"{rr.Points.Count}|{rr.Points[0]:F1}|{rr.Points[rr.Points.Count / 2]:F1}"))
                            e.Routes.Add(new HandLayoutKit.Route { Points = new List<Vector3>(rr.Points), Loop = rr.Loop });
                kit.Entries.Add(e);
                log.AppendLine($"  {e.Key} L{e.Level}{(e.PileSize > 0 ? " pile " + e.PileSize : "")} x{e.Target} r={e.Radius:F1} {(e.OnLand ? "land" : "water")} ({g.land} of {g.all.Count} on land){(e.Routes.Count > 0 ? $" routes {e.Routes.Count}" : "")}");
                foreach (var t in g.all) if (t) Undo.DestroyObjectImmediate(t.gameObject);
            }
            Undo.CollapseUndoOperations(group);
            AssetDatabase.CreateAsset(kit, $"{KitDir}/kit.asset");
            AssetDatabase.SaveAssets();
            File.WriteAllText($"Temp/hand_layout_{SceneName}.txt", log.ToString());
            EditorSceneManager.MarkSceneDirty(scene);
            m_kit = kit;
            m_dirty = true;
        }

        /// <summary>A copy of the item or pile with its root at the origin and no turn, saved as a prefab (a vehicle's route is set when placed).</summary>
        static GameObject SaveTemplate(Transform src, string path)
        {
            var copy = Instantiate(src.gameObject);
            copy.name = src.name;
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.transform.localScale = src.lossyScale;
            var prefab = PrefabUtility.SaveAsPrefabAsset(copy, path);
            DestroyImmediate(copy);
            return prefab;
        }

        // ------------------------------------------------------------------------------------------------ state

        void Rebuild(Scene scene)
        {
            m_dirty = false;
            m_occ.Clear();
            m_land.Clear();
            foreach (var r in scene.GetRootGameObjects())
                foreach (var mr in r.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr.name == "GroundStrip")
                    {
                        var b = mr.bounds;
                        m_land.Add(new Rect(b.min.x, b.min.z, b.size.x, b.size.z));
                    }
            var container = Container(scene);
            m_placed = new int[m_kit ? m_kit.Entries.Count : 0];
            if (!container) return;
            var index = new Dictionary<string, int>();
            if (m_kit) for (int i = 0; i < m_kit.Entries.Count; i++) index[$"{m_kit.Entries[i].Key}|{m_kit.Entries[i].Level}|{m_kit.Entries[i].PileSize}"] = i;
            foreach (Transform folder in container)
                foreach (Transform t in folder)
                {
                    bool pile = t.name.StartsWith("Pile_");
                    var tags = pile ? t.GetComponentsInChildren<ItemLevelTag>(true) : t.GetComponents<ItemLevelTag>();
                    if (tags.Length == 0) continue;
                    var b = Bounds(t);
                    m_occ.Add((new Vector2(t.position.x, t.position.z), Mathf.Max(0.3f, Mathf.Max(b.extents.x, b.extents.z)), t));
                    if (index.TryGetValue($"{BaseName(tags[0].name)}|{tags[0].Level}|{(pile ? tags.Length : 0)}", out int i)) m_placed[i]++;
                }
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        bool OnLand(Vector2 p)
        {
            if (m_land.Count == 0) return true;
            foreach (var r in m_land) if (r.Contains(p)) return true;
            return false;
        }

        bool Free(Vector2 p, float r)
        {
            foreach (var o in m_occ)
                if (o.t && (o.p - p).sqrMagnitude < Sq((o.r + r) * m_tight)) return false;
            return true;
        }

        static float Sq(float x) => x * x;

        // ------------------------------------------------------------------------------------------------ scene view

        void OnSceneGUI(SceneView view)
        {
            if (!m_paint || !m_kit || m_sel < 0 || m_sel >= m_kit.Entries.Count) return;
            var scene = MapScene();
            if (!scene.IsValid()) return;
            var ev = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (ev.type == EventType.Layout) HandleUtility.AddDefaultControl(id);
            if (ev.alt) return;
            var ray = HandleUtility.GUIPointToWorldRay(ev.mousePosition);
            var e = m_kit.Entries[m_sel];
            if (!new Plane(Vector3.up, new Vector3(0f, e.Y, 0f)).Raycast(ray, out float d)) return;
            var hit = ray.GetPoint(d);
            bool erase = ev.shift;
            bool pile = e.PileSize > 0;
            float radius = pile && !erase ? e.Radius : m_radius;

            Handles.color = erase ? new Color(1f, 0.3f, 0.2f) : new Color(0.3f, 1f, 0.4f);
            Handles.DrawWireDisc(hit, Vector3.up, radius);
            if (!erase && pile) Handles.DrawWireDisc(hit, Vector3.up, radius * 0.5f);
            Handles.Label(hit + Vector3.up * 2f, erase ? "xoá" : $"{e.Key} L{e.Level}  còn {e.Target - m_placed[m_sel]}");

            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                if (m_dirty) Rebuild(scene);
                Undo.IncrementCurrentGroup();
                m_undoGroup = Undo.GetCurrentGroup();
                Dab(scene, e, hit, erase);
                m_lastDab = hit;
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && ev.button == 0)
            {
                // Piles: one per click (dragging would string them along).
                if (!pile || erase)
                    if (Vector3.Distance(hit, m_lastDab) > Mathf.Max(0.5f, radius * 0.5f)) { Dab(scene, e, hit, erase); m_lastDab = hit; }
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && ev.button == 0)
            {
                Undo.CollapseUndoOperations(m_undoGroup);
                Repaint();
                ev.Use();
            }
            else if (ev.type == EventType.MouseMove) view.Repaint();
        }

        void Dab(Scene scene, HandLayoutKit.Entry e, Vector3 center, bool erase)
        {
            var c = new Vector2(center.x, center.z);
            if (erase)
            {
                bool any = false;
                foreach (var o in m_occ.ToList())
                {
                    if (!o.t || (o.p - c).sqrMagnitude > m_radius * m_radius) continue;
                    if (m_eraseOnlySelected && !IsKind(o.t, e)) continue;
                    if (!m_keepFences || !o.t.parent || !o.t.parent.name.StartsWith("Items_wall_") || IsKind(o.t, e))
                    {
                        Undo.DestroyObjectImmediate(o.t.gameObject);
                        any = true;
                    }
                }
                if (any) Rebuild(scene);
                return;
            }
            int idx = m_kit.Entries.IndexOf(e);
            int want = e.PileSize > 0 ? 1 : m_perDab;
            for (int tries = 0, placed = 0; placed < want && tries < want * 25; tries++)
            {
                if (m_placed[idx] >= e.Target) { ShowNotification(new GUIContent($"{e.Key} L{e.Level}: đủ {e.Target} rồi")); break; }
                var p = e.PileSize > 0 || want == 1 && tries == 0 ? c : c + Random.insideUnitCircle * m_radius;
                if (e.Routes.Count > 0) p = OnRoute(e, p);
                if (!Free(p, e.Radius)) continue;
                if (OnLand(p) != e.OnLand) continue;
                var t = Place(scene, e, new Vector3(p.x, e.Y, p.y), m_randomTurn ? Random.Range(0f, 360f) : 0f);
                if (!t) break;
                m_occ.Add((new Vector2(t.position.x, t.position.z), e.Radius, t));
                m_placed[idx]++;
                placed++;
            }
            Repaint();
        }

        /// <summary>The nearest point of the kind's routes (ground plane).</summary>
        static Vector2 OnRoute(HandLayoutKit.Entry e, Vector2 p)
        {
            var best = p; float bd = float.MaxValue;
            foreach (var r in e.Routes)
                foreach (var q in r.Points)
                {
                    float dd = Sq(q.x - p.x) + Sq(q.z - p.y);
                    if (dd < bd) { bd = dd; best = new Vector2(q.x, q.z); }
                }
            return best;
        }

        static bool IsKind(Transform t, HandLayoutKit.Entry e)
        {
            bool pile = t.name.StartsWith("Pile_");
            var tags = pile ? t.GetComponentsInChildren<ItemLevelTag>(true) : t.GetComponents<ItemLevelTag>();
            return tags.Length > 0 && BaseName(tags[0].name) == e.Key && tags[0].Level == e.Level && (pile ? tags.Length : 0) == e.PileSize;
        }

        Transform Place(Scene scene, HandLayoutKit.Entry e, Vector3 pos, float yaw)
        {
            var container = Container(scene);
            if (!container || !e.Prefab) return null;
            var folder = container.Find(e.Folder);
            if (!folder)
            {
                folder = new GameObject(e.Folder).transform;
                Undo.RegisterCreatedObjectUndo(folder.gameObject, "Folder");
                folder.SetParent(container, false);
            }
            var go = (GameObject)Instantiate(e.Prefab);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            go.transform.SetParent(folder, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.name = e.PileSize > 0 ? $"Pile_{NextPile(folder)}_{e.Key}" : e.Key;
            // A vehicle drives a road of the map: onto the nearest point of the routes its kind drove, facing along it
            // (the game starts it there, so what is placed is what is seen).
            var rider = go.GetComponent<RouteRider>();
            if (rider && e.Routes.Count > 0)
            {
                HandLayoutKit.Route best = null; int bi = 0; float bd = float.MaxValue;
                foreach (var r in e.Routes)
                    for (int i = 0; i < r.Points.Count; i++)
                    {
                        float dd = Sq(r.Points[i].x - pos.x) + Sq(r.Points[i].z - pos.z);
                        if (dd < bd) { bd = dd; best = r; bi = i; }
                    }
                rider.Points = new List<Vector3>(best.Points);
                rider.Loop = best.Loop;
                rider.StartIndex = bi;
                var at = best.Points[bi];
                var next = best.Points[(bi + 1) % best.Points.Count];
                if (!best.Loop && bi == best.Points.Count - 1) next = at + (at - best.Points[bi - 1]);
                var dir = next - at; dir.y = 0f;
                go.transform.position = new Vector3(at.x, pos.y, at.z);
                if (dir.sqrMagnitude > 1e-4f) go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, rider.YawOffset, 0f);
            }
            Undo.RegisterCreatedObjectUndo(go, "Đặt món");
            EditorSceneManager.MarkSceneDirty(scene);
            return go.transform;
        }

        static int NextPile(Transform folder)
        {
            int max = 0;
            foreach (Transform t in folder)
            {
                var m = Regex.Match(t.name, @"^Pile_(\d+)");
                if (m.Success) max = Mathf.Max(max, int.Parse(m.Groups[1].Value));
            }
            return max + 1;
        }
    }
}
