using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Dev-only helpers driven through files in Temp/ so automation can steer a play session:
    ///   Temp/dev_level.txt  -> level index for "Play Level From File"
    ///   Temp/dev_input.txt  -> "x y" joystick override (empty file clears it)
    /// "Dump Play State" writes Temp/dev_state.txt.
    /// </summary>
    public static class DevPlayTools
    {
        [MenuItem("Tools/Hole Dev/Finale Train/Arm")]
        static void ArmTrain() { if (GameManager.Instance) GameManager.Instance.DebugFinale(false); }

        [MenuItem("Tools/Hole Dev/Finale Train/Run Now")]
        static void RunTrain() { if (GameManager.Instance) GameManager.Instance.DebugFinale(true); }

        [MenuItem("Tools/Hole Dev/Play Level From File")]
        static void PlayLevel()
        {
            var gm = GameManager.Instance;
            if (!gm) { Debug.LogError("[Dev] not playing"); return; }
            int idx = File.Exists("Temp/dev_level.txt") ? int.Parse(File.ReadAllText("Temp/dev_level.txt").Trim()) : 0;
            gm.DebugPlay(idx);
        }

        [MenuItem("Tools/Hole Dev/Apply Input From File")]
        static void ApplyInput()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            var s = File.Exists("Temp/dev_input.txt") ? File.ReadAllText("Temp/dev_input.txt").Trim() : "";
            if (string.IsNullOrEmpty(s)) { gm.DebugInputOverride = null; return; }
            var p = s.Split(' ');
            gm.DebugInputOverride = new Vector2(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Temp/dev_click.txt -> name (or path suffix) of an active UI Button to press, e.g. "Claim" or "Shop/Panel/TabUpgrades".</summary>
        [MenuItem("Tools/Hole Dev/Click Button From File")]
        static void ClickButton()
        {
            var name = File.Exists("Temp/dev_click.txt") ? File.ReadAllText("Temp/dev_click.txt").Trim() : "";
            var btn = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.isActiveAndEnabled && (b.name == name || PathOf(b.transform).EndsWith("/" + name)));
            if (!btn) { Debug.LogWarning("[Dev] no active button " + name); return; }
            btn.onClick.Invoke();
            Debug.Log("[Dev] clicked " + PathOf(btn.transform));
        }

        static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;

        [MenuItem("Tools/Hole Dev/Autopilot On")]
        static void AutoOn() { if (GameManager.Instance) GameManager.Instance.DebugSetAutopilot(true); }

        [MenuItem("Tools/Hole Dev/Autopilot Off")]
        static void AutoOff() { if (GameManager.Instance) GameManager.Instance.DebugSetAutopilot(false); }

        [MenuItem("Tools/Hole Dev/Give Player 100 Points")]
        static void Give() { var p = GameManager.Instance ? GameManager.Instance.DebugHoles.Player : null; if (p) p.AddPoints(100); }

        /// <summary>Scripted joystick test of the player hole, results in Temp/movement_probe.txt / .csv.</summary>
        [MenuItem("Tools/Hole Dev/Movement Probe")]
        static void Probe() { if (GameManager.Instance) MovementProbe.Run(); }

        [MenuItem("Tools/Hole Dev/Add 5000 Coins")]
        static void AddCoins() => Meta.Coins += 5000;

        [MenuItem("Tools/Hole Dev/Teleport Under Big Object")]
        static void Teleport()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            var big = hm.Map.Edibles.Where(e => e.Current == Edible.State.Idle && e.Metric > p.Capacity * 1.5f && e.WorldBounds().size.y > 4f)
                .OrderBy(e => (e.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!big) return;
            var c = big.WorldBounds().center;
            p.transform.position = new Vector3(c.x, p.Position.y, c.z);
            p.GetComponent<Rigidbody>().position = p.transform.position;
            Debug.Log("[Dev] teleported under " + big.name);
        }

        /// <summary>
        /// Occlusion test: puts the hole on the camera's line through the nearest big object (too big to eat, over 4 m
        /// tall). Temp/dev_behind.txt = metres from the object's far edge along the view: negative = in front of or under
        /// it, positive = past it (behind it on screen). Reports the object to Temp/dev_behind_out.txt.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Place Hole Behind Big Object")]
        static void PlaceBehind()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            var cam = Camera.main;
            if (!p || !cam) return;
            var big = hm.Map.Edibles.Where(e => e && e.Current == Edible.State.Idle && !p.CanSwallow(e) && e.WorldBounds().size.y > 4f)
                .OrderBy(e => (e.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!big) { File.WriteAllText("Temp/dev_behind_out.txt", "none"); return; }
            float d = File.Exists("Temp/dev_behind.txt") ? float.Parse(File.ReadAllText("Temp/dev_behind.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture) : 1f;
            var b = big.WorldBounds();
            var fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            float edge = Mathf.Abs(fwd.x) * b.extents.x + Mathf.Abs(fwd.z) * b.extents.z;
            var at = new Vector3(b.center.x, p.Position.y, b.center.z) + fwd * (edge + d);
            p.transform.position = at;
            p.GetComponent<Rigidbody>().position = at;
            File.WriteAllText("Temp/dev_behind_out.txt", $"{big.name} size {b.size:F1}, hole radius {p.Radius:F2}, hole {d:F1} m past its far edge");
        }

        /// <summary>
        /// Puts the player hole under the nearest idle item of exactly its size's level that is wider than the hole (an item
        /// made bigger than its size's hole), and writes it to Temp/dev_wide_item.txt; "none" if there is none.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Go Under Wide Item Of My Size")]
        static void GoUnderWideItem()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            var e = hm.Map.Edibles.Where(x => x && x.Current == Edible.State.Idle && x.ItemLevel == p.SizeLevel && x.FitSize > p.Radius * 2f)
                .OrderBy(x => (x.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!e) { File.WriteAllText("Temp/dev_wide_item.txt", "none"); return; }
            var c = e.WorldBounds().center;
            var at = new Vector3(c.x, p.Position.y, c.z);
            p.transform.position = at;
            p.GetComponent<Rigidbody>().position = at;
            File.WriteAllText("Temp/dev_wide_item.txt", $"{e.name} id {e.GetInstanceID()} level {e.ItemLevel} fit {e.FitSize:F1} m, hole {p.Radius * 2f:F1} m, can swallow {p.CanSwallow(e)}");
        }

        /// <summary>
        /// Eat test: puts the player hole under the nearest idle item it can swallow, then after 3 s writes that item's
        /// state, the hole's score and why nearby ones stay (Temp/dev_eat_test.txt).
        /// </summary>
        [MenuItem("Tools/Hole Dev/Eat Test Nearest")]
        static void EatTest()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            // Temp/dev_eat_name.txt: part of an item name to test that item (even if not swallowable yet); empty = nearest swallowable.
            string want = File.Exists("Temp/dev_eat_name.txt") ? File.ReadAllText("Temp/dev_eat_name.txt").Trim() : "";
            var e = hm.Map.Edibles.Where(x => x && x.Current == Edible.State.Idle && (want.Length > 0 ? x.name.Contains(want) : p.CanSwallow(x)))
                .OrderBy(x => (x.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!e) { File.WriteAllText("Temp/dev_eat_test.txt", "nothing swallowable"); return; }
            var b0 = e.WorldBounds();
            var at = new Vector3(b0.center.x, p.Position.y, b0.center.z);
            p.transform.position = at;
            p.GetComponent<Rigidbody>().position = at;
            int score0 = p.Score;
            GameManager.Instance.StartCoroutine(Later());
            System.Collections.IEnumerator Later()
            {
                yield return new WaitForSeconds(6f);
                var sb = new StringBuilder();
                var b = e ? e.WorldBounds() : default;
                sb.AppendLine($"hole size {p.SizeLevel} can swallow {p.CanSwallow(e)}");
                sb.AppendLine($"{e.name} level {e.ItemLevel} fit {e.FitSize:F2} hole {p.Radius * 2f:F2} at {b0.center} min.y {b0.min.y:F2} size {b0.size:F1} kin {e.Body.isKinematic} layer {LayerMask.LayerToName(e.gameObject.layer)}");
                sb.AppendLine($"after 6 s: state {(e ? e.Current.ToString() : "destroyed")} centre now {(e ? b.center.ToString() : "-")} hole at {p.Position} score {score0} -> {p.Score}");
                var hits = Physics.RaycastAll(at + Vector3.up * 30f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits.OrderBy(h => h.distance))
                    sb.AppendLine($"  down ray hits {h.collider.name} ({h.collider.GetType().Name}) layer {LayerMask.LayerToName(h.collider.gameObject.layer)} y {h.point.y:F2} body {(h.collider.attachedRigidbody ? h.collider.attachedRigidbody.name : "-")}");
                File.WriteAllText("Temp/dev_eat_test.txt", sb.ToString());
            }
        }

        /// <summary>
        /// Eat test of every item type of the map: for each model name, the player hole is set to that item's level, put
        /// under the nearest idle one (ground-level pieces first) and given 6 s. Result per type: eaten or still there,
        /// to Temp/dev_eat_all.txt (written as it goes).
        /// </summary>
        [MenuItem("Tools/Hole Dev/Eat Test Every Type")]
        static void EatTestAll()
        {
            var gm = GameManager.Instance;
            var hm = gm ? gm.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            string Base(string n) { int i = n.IndexOf(" ("); return i > 0 ? n.Substring(0, i) : n; }
            var types = hm.Map.Edibles.Where(x => x && x.ItemLevel > 0).GroupBy(x => Base(x.name))
                .Select(g => (name: g.Key, level: g.Max(x => x.ItemLevel))).OrderBy(t => t.level).ToList();
            gm.StartCoroutine(Run());
            System.Collections.IEnumerator Run()
            {
                var sb = new StringBuilder($"{types.Count} types" + System.Environment.NewLine);
                foreach (var t in types)
                {
                    var e = hm.Map.Edibles.Where(x => x && x.Current == Edible.State.Idle && Base(x.name) == t.name)
                        .OrderBy(x => x.WorldBounds().min.y > hm.Map.GroundY + 0.5f ? 1 : 0)
                        .ThenBy(x => (x.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
                    if (!e) { sb.AppendLine($"{t.name} L{t.level}: none idle left"); continue; }
                    if (p.SizeLevel != e.ItemLevel) p.ForceLevel(e.ItemLevel);
                    yield return new WaitForSeconds(0.5f);
                    var b0 = e.WorldBounds();
                    var at = new Vector3(b0.center.x, p.Position.y, b0.center.z);
                    p.transform.position = at;
                    p.GetComponent<Rigidbody>().position = at;
                    bool can = p.CanSwallow(e);
                    float t0 = Time.time;
                    while (Time.time - t0 < 6f && e && e.Current != Edible.State.Eaten) yield return null;
                    string state = e ? e.Current.ToString() : "destroyed";
                    sb.AppendLine($"{(e && e.Current != Edible.State.Eaten ? "NOT EATEN" : "ok")} {t.name} L{e?.ItemLevel} hole size {p.SizeLevel} ({p.Radius * 2f:F1} m) can {can} fit {(e ? e.FitSize : 0):F1} m size {b0.size:F1} min.y {b0.min.y:F2} at ({b0.center.x:F0}, {b0.center.z:F0}) state {state} in {Time.time - t0:F1} s layer {(e ? LayerMask.LayerToName(e.gameObject.layer) : "-")} kin {(e ? e.Body.isKinematic.ToString() : "-")}");
                    File.WriteAllText("Temp/dev_eat_all.txt", sb.ToString());
                }
                sb.AppendLine("done");
                File.WriteAllText("Temp/dev_eat_all.txt", sb.ToString());
            }
        }

        /// <summary>
        /// Everything at the player hole (6 m around): colliders with layer, body and edible state, and renderers with no
        /// edible at all, to find a model that cannot be eaten (Temp/dev_at_hole.txt).
        /// </summary>
        [MenuItem("Tools/Hole Dev/Dump Everything At Hole")]
        static void DumpAtHole()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            var c = p.Position;
            var sb = new StringBuilder($"hole {c} size {p.SizeLevel} r {p.Radius:F2}" + System.Environment.NewLine + "COLLIDERS" + System.Environment.NewLine);
            foreach (var col in Physics.OverlapSphere(c, 6f, ~0, QueryTriggerInteraction.Collide).OrderBy(x => (x.bounds.center - c).sqrMagnitude))
            {
                var rb = col.attachedRigidbody;
                var ed = col.GetComponentInParent<Edible>();
                string reg = rb && hm.Map.ByBody.TryGetValue(rb, out var re) ? $"registered {re.name} {re.Current} L{re.ItemLevel} can {p.CanSwallow(re)}" : "NOT registered";
                sb.AppendLine($"  {PathOf(col.transform)} [{col.GetType().Name}{(col.isTrigger ? " trigger" : "")} {(col.enabled ? "" : "DISABLED ")}] layer {LayerMask.LayerToName(col.gameObject.layer)} body {(rb ? rb.name + (rb.isKinematic ? " kin" : "") : "-")} edible {(ed ? ed.name + " " + ed.Current + " L" + ed.ItemLevel + (ed.enabled ? "" : " DISABLED") : "-")} {reg} bottom {col.bounds.min.y:F2}");
            }
            sb.AppendLine("RENDERERS over the hole");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (c.x < b.min.x - 1f || c.x > b.max.x + 1f || c.z < b.min.z - 1f || c.z > b.max.z + 1f || b.size.x > 60f) continue;
                var ed = r.GetComponentInParent<Edible>();
                sb.AppendLine($"  {PathOf(r.transform)} layer {LayerMask.LayerToName(r.gameObject.layer)} edible {(ed ? ed.name + " " + ed.Current + " L" + ed.ItemLevel : "NONE")} colliders {r.GetComponentsInParent<Collider>(true).Length + r.GetComponentsInChildren<Collider>(true).Length} bounds {b.center:F1} {b.size:F1}");
            }
            File.WriteAllText("Temp/dev_at_hole.txt", sb.ToString());
        }

        /// <summary>
        /// Edible components that are active in the scene but missing from the map's list (holes cannot eat them), by
        /// parent folder, to Temp/dev_unregistered.txt.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Dump Unregistered Edibles")]
        static void DumpUnregistered()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (!hm) return;
            var known = new HashSet<Edible>(hm.Map.Edibles);
            var sb = new StringBuilder();
            int n = 0;
            foreach (var e in Object.FindObjectsByType<Edible>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (known.Contains(e)) continue;
                n++;
                if (n <= 300) sb.AppendLine($"{PathOf(e.transform)} state {e.Current} L{e.ItemLevel} at {e.transform.position:F1} body {(e.Body ? "yes" : "none")} inByBody {(e.Body && hm.Map.ByBody.ContainsKey(e.Body))} scene {e.gameObject.scene.name}");
            }
            sb.Insert(0, $"{n} active edibles not in the map list (map list {hm.Map.Edibles.Count}, map arena {(hm.Map.Arena ? PathOf(hm.Map.Arena) + " scene " + hm.Map.Arena.gameObject.scene.name : "-")})" + System.Environment.NewLine);
            File.WriteAllText("Temp/dev_unregistered.txt", sb.ToString());
        }

        /// <summary>
        /// Items whose model is drawn away from their colliders (the hole eats by collider, so it misses them), worst
        /// first, with the count per model, to Temp/dev_offsets.txt.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Dump Collider Offsets")]
        static void DumpOffsets()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (!hm) return;
            var rows = new List<(float d, string line, string model)>();
            int all = 0;
            foreach (var e in hm.Map.Edibles.Where(x => x && x.Current == Edible.State.Idle))
            {
                var rends = e.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
                if (rends.Length == 0) continue;
                all++;
                var rb = rends[0].bounds; foreach (var r in rends) rb.Encapsulate(r.bounds);
                var cb = e.WorldBounds();
                var d = new Vector2(rb.center.x - cb.center.x, rb.center.z - cb.center.z).magnitude;
                string model = e.name; int k = model.IndexOf(" ("); if (k > 0) model = model.Substring(0, k);
                rows.Add((d, $"{d:F2} m {PathOf(e.transform)} model {rb.center:F1} size {rb.size:F1} collider {cb.center:F1} size {cb.size:F1}", model));
            }
            var sb = new StringBuilder($"{rows.Count(r => r.d > 0.5f)} of {all} idle items drawn over 0.5 m from their colliders" + System.Environment.NewLine);
            foreach (var g in rows.Where(r => r.d > 0.5f).GroupBy(r => r.model).OrderByDescending(g => g.Count()))
                sb.AppendLine($"  {g.Key}: {g.Count()} (of {rows.Count(r => r.model == g.Key)}), offset {g.Min(r => r.d):F1}-{g.Max(r => r.d):F1} m");
            foreach (var r in rows.OrderByDescending(r => r.d).Take(60)) sb.AppendLine(r.line);
            File.WriteAllText("Temp/dev_offsets.txt", sb.ToString());
        }

        /// <summary>Edibles whose name contains Temp/dev_find.txt: model bounds and every collider (type, bounds), to Temp/dev_find_out.txt.</summary>
        [MenuItem("Tools/Hole Dev/Find Edibles From File")]
        static void FindEdibles()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (!hm) return;
            var key = File.ReadAllText("Temp/dev_find.txt").Trim();
            var sb = new StringBuilder();
            foreach (var e in hm.Map.Edibles.Where(x => x && x.name.Contains(key)))
            {
                var rends = e.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
                var rb = rends.Length > 0 ? rends[0].bounds : new Bounds(e.transform.position, Vector3.zero);
                foreach (var r in rends) rb.Encapsulate(r.bounds);
                sb.AppendLine($"{PathOf(e.transform)} {e.Current} L{e.ItemLevel} fit {e.FitSize:F1} model {rb.center:F1} size {rb.size:F1}");
                foreach (var c in e.GetComponentsInChildren<Collider>(true))
                    sb.AppendLine($"    {c.GetType().Name}{(c is MeshCollider mc ? (mc.convex ? " convex" : " concave") : "")} {c.name} en {c.enabled} layer {LayerMask.LayerToName(c.gameObject.layer)} bounds {c.bounds.center:F1} size {c.bounds.size:F1}");
            }
            File.WriteAllText("Temp/dev_find_out.txt", sb.ToString());
        }

        /// <summary>Every idle edible whose bottom is off the ground (over 0.3 m) or under it, to Temp/dev_raised.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Raised Edibles")]
        static void DumpRaised()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (!hm) return;
            float g = hm.Map.GroundY;
            var sb = new StringBuilder($"ground y {g:F2}" + System.Environment.NewLine);
            int all = 0, off = 0;
            foreach (var e in hm.Map.Edibles.Where(x => x && x.Current == Edible.State.Idle))
            {
                all++;
                var b = e.WorldBounds();
                if (Mathf.Abs(b.min.y - g) < 0.3f) continue;
                off++;
                sb.AppendLine($"{e.name} level {e.ItemLevel} at ({b.center.x:F1}, {b.center.z:F1}) min.y {b.min.y:F2} size {b.size:F1} group {(e.Group != null ? e.Group.Members.Count : 0)}");
            }
            sb.Insert(0, $"{off} of {all} idle edibles off the ground" + System.Environment.NewLine);
            File.WriteAllText("Temp/dev_raised.txt", sb.ToString());
        }

        /// <summary>HoleSizes count of every level in Levels.asset (and of the level being played) to Temp/dev_levels.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Level Hole Sizes")]
        static void DumpLevelHoleSizes()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:LevelDatabase")[0]));
            var sb = new StringBuilder($"{AssetDatabase.GetAssetPath(db)} dirty={EditorUtility.IsDirty(db)}\n");
            foreach (var l in db.Levels) sb.AppendLine($"{l.SceneName} {l.DisplayName}: HoleSizes {l.HoleSizes?.Count ?? -1} first {(l.HoleSizes != null && l.HoleSizes.Count > 0 ? l.HoleSizes[0] : 0f):F2}");
            var def = GameManager.Instance ? GameManager.Instance.DebugDef : null;
            if (def != null) sb.AppendLine($"playing {def.SceneName}: HoleSizes {def.HoleSizes?.Count ?? -1}, LevelGrowth.WidthsByHand {LevelGrowth.WidthsByHand}");
            File.WriteAllText("Temp/dev_levels.txt", sb.ToString());
        }

        /// <summary>State of an item by instance id from Temp/dev_wide_item.txt ("id N"), appended to the same file.</summary>
        [MenuItem("Tools/Hole Dev/Wide Item State")]
        static void WideItemState()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var t = File.ReadAllText("Temp/dev_wide_item.txt");
            var m = System.Text.RegularExpressions.Regex.Match(t, @"id (-?\d+)");
            if (!hm || !m.Success) return;
            int id = int.Parse(m.Groups[1].Value);
            var e = hm.Map.Edibles.FirstOrDefault(x => x && x.GetInstanceID() == id);
            File.AppendAllText("Temp/dev_wide_item.txt", $"\nstate {(e ? e.Current.ToString() : "gone")} y {(e ? e.WorldBounds().center.y : 0f):F1}");
        }

        /// <summary>Ray hits of the hole's occlusion check (OccluderFader) to Temp/dev_occluders.txt; the first call turns logging on.</summary>
        [MenuItem("Tools/Hole Dev/Dump Occluders")]
        static void DumpOccluders()
        {
            if (OccluderFader.DebugLog == null) OccluderFader.DebugLog = new StringBuilder();
            File.WriteAllText("Temp/dev_occluders.txt", OccluderFader.DebugLog.ToString());
        }

        /// <summary>Grows the player hole just enough for the nearest floor stack (building) and puts it under it.
        /// Temp/dev_stack_offset.txt (0..1, default 0) shifts the hole towards the stack's edge: 0 = fully under it.</summary>
        [MenuItem("Tools/Hole Dev/Go Under Nearest Floor Stack")]
        static void GoUnderStack()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            var bottom = hm.Map.Edibles.Where(e => e && e.Current == Edible.State.Idle && e.IsBuilding && e.Group != null && e.Group.Members.Count >= 3)
                .GroupBy(e => e.Group).Select(g => g.OrderBy(e => e.WorldBounds().min.y).First())
                .OrderBy(e => (e.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!bottom) { Debug.LogWarning("[Dev] no floor stack"); return; }
            // The radius grows over a moment after a level-up: go by the item level, not CanSwallow (which needs the room).
            for (int lvl = p.SizeLevel; lvl < 30 && (bottom.ItemLevel > 0 ? p.SizeLevel < bottom.ItemLevel : !p.CanSwallow(bottom)); lvl++) p.ForceLevel(lvl + 1);
            float off = File.Exists("Temp/dev_stack_offset.txt") ? float.Parse(File.ReadAllText("Temp/dev_stack_offset.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture) : 0f;
            var c = bottom.WorldBounds().center;
            var at = new Vector3(c.x + off * p.Radius, p.Position.y, c.z);
            p.transform.position = at;
            p.GetComponent<Rigidbody>().position = at;
            Debug.Log($"[Dev] size {p.SizeLevel} under {bottom.name} ({bottom.Group.Members.Count} pieces), offset {off}");
        }

        /// <summary>Time.timeScale from Temp/dev_timescale.txt (e.g. 0.2 to film a swallow).</summary>
        /// <summary>Every edible falling into a hole right now, with its physics state, in Temp/falling.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Falling")]
        static void DumpFalling()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (!hm) return;
            var sb = new StringBuilder();
            foreach (var e in hm.Map.Edibles.Where(e => e && e.Current == Edible.State.Falling))
            {
                var b = e.WorldBounds();
                var rb = e.Body;
                sb.AppendLine($"{e.name} age {Time.time - e.FallStartTime:F2} kin {rb.isKinematic} grav {rb.useGravity} vel {rb.linearVelocity:F1} cons {rb.constraints} drag {rb.linearDamping} mass {rb.mass} layer {LayerMask.LayerToName(e.gameObject.layer)} min.y {b.min.y:F2} size {b.size:F2} rim {(e.PassesRimOf ? "pass" : "touch")} sinking {e.Sinking} cols {e.Colliders?.Length} hole {(e.Owner ? (e.Owner.Position - b.center).magnitude.ToString("F2") + "/" + e.Owner.Radius.ToString("F2") : "-")} comps {string.Join(",", e.GetComponents<MonoBehaviour>().Select(c => c.GetType().Name))}");
            }
            File.WriteAllText("Temp/falling.txt", sb.ToString());
        }

        /// <summary>Every edible round the player's hole (state, level, distance / radius), in Temp/near.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Near Hole")]
        static void DumpNear()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            var sb = new StringBuilder($"hole size {p.SizeLevel} radius {p.Radius:F2}" + System.Environment.NewLine);
            foreach (var e in hm.Map.Edibles.Where(e => e && e.Current != Edible.State.Eaten))
            {
                var b = e.WorldBounds();
                var d = b.center - p.Position; d.y = 0;
                if (d.magnitude > p.Radius + Mathf.Max(b.extents.x, b.extents.z)) continue;
                sb.AppendLine($"{e.name} state {e.Current} level {e.ItemLevel} can {p.CanSwallow(e)} centre {d.magnitude:F2}/{p.Radius:F2} min.y {b.min.y:F2} size {b.size:F1} kin {e.Body.isKinematic} layer {LayerMask.LayerToName(e.gameObject.layer)} group {(e.Group != null ? e.Group.Members.Count : 0)}");
            }
            File.WriteAllText("Temp/near.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Log Fast Objects")]
        static void LogFast() => HoleManager.LogFast = !HoleManager.LogFast;

        [MenuItem("Tools/Hole Dev/Log Swallow Times")]
        static void LogSwallows() => HoleManager.LogSwallows = !HoleManager.LogSwallows;

        [MenuItem("Tools/Hole Dev/Time Scale From File")]
        static void TimeScaleFromFile() => Time.timeScale = float.Parse(File.ReadAllText("Temp/dev_timescale.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);

        [MenuItem("Tools/Hole Dev/Dump Around Player")]
        static void DumpAround()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            var sb = new StringBuilder();
            var pos = p.Position;
            float range = 6f;
            if (File.Exists("Temp/dev_point.txt"))
            {
                var v = File.ReadAllText("Temp/dev_point.txt").Trim().Split(' ');
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                pos = new Vector3(float.Parse(v[0], ci), 0, float.Parse(v[1], ci));
                range = v.Length > 2 ? float.Parse(v[2], ci) : 1.5f;
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var b = r.bounds;
                var d = new Vector2(Mathf.Max(0, Mathf.Abs(b.center.x - pos.x) - b.extents.x), Mathf.Max(0, Mathf.Abs(b.center.z - pos.z) - b.extents.z)).magnitude;
                if (d > range) continue;
                var t = r.transform; var full = t.name; for (int i = 0; i < 5 && t.parent; i++) { t = t.parent; full = t.name + "/" + full; }
                var e = r.GetComponentInParent<Edible>(true);
                sb.AppendLine($"{full} active={r.gameObject.activeInHierarchy} en={r.enabled} L={LayerMask.LayerToName(r.gameObject.layer)} b={b.center}/{b.size} edible={(e ? e.Current.ToString() + " m=" + e.Metric.ToString("F1") : "-")}");
            }
            File.WriteAllText("Temp/dev_around.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Flat Edibles")]
        static void DumpFlat()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (hm == null || hm.Map == null) return;
            var sb = new StringBuilder();
            foreach (var e in hm.Map.Edibles)
            {
                foreach (var r in e.GetComponentsInChildren<Renderer>(true))
                {
                    var b = r.bounds;
                    if (b.size.y > 0.6f || b.size.x * b.size.z < 3f) continue;
                    var t = r.transform; var full = t.name; for (int i = 0; i < 4 && t.parent; i++) { t = t.parent; full = t.name + "/" + full; }
                    sb.AppendLine($"{full} size={b.size} top={b.max.y:F2} edible={e.name} rb={(e.GetComponent<Rigidbody>() ? "orig/added" : "?")}");
                }
            }
            File.WriteAllText("Temp/dev_flat.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Hidden Large")]
        static void DumpHidden()
        {
            var sb = new StringBuilder();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var b = r.bounds;
                var mf = r.GetComponent<MeshFilter>();
                var size = mf && mf.sharedMesh ? Vector3.Scale(mf.sharedMesh.bounds.size, r.transform.lossyScale) : b.size;
                if (Mathf.Abs(size.x * size.z) < 30f) continue;
                if (r.gameObject.activeInHierarchy && r.enabled) continue;
                var t = r.transform; var full = t.name; while (t.parent) { t = t.parent; full = t.name + "/" + full; }
                var e = r.GetComponentInParent<Edible>(true);
                sb.AppendLine($"{full} size={size} active={r.gameObject.activeInHierarchy} en={r.enabled} L={LayerMask.LayerToName(r.gameObject.layer)} edible={(e ? e.name + ":" + e.Current : "-")}");
            }
            File.WriteAllText("Temp/dev_hidden.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Grass")]
        static void DumpGrass()
        {
            var sb = new StringBuilder();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var m = r.sharedMaterial;
                if (!m) continue;
                var b = r.bounds;
                bool green = m.name.ToLower().Contains("grass") || (b.size.x * b.size.z > 200f && b.size.y < 0.5f);
                if (!green) continue;
                var t = r.transform; var full = t.name; while (t.parent) { t = t.parent; full = t.name + "/" + full; }
                sb.AppendLine($"{full} mat={m.name}/{m.shader.name} q={m.renderQueue} b={b.center}/{b.size} active={r.gameObject.activeInHierarchy} en={r.enabled} L={LayerMask.LayerToName(r.gameObject.layer)}");
            }
            File.WriteAllText("Temp/dev_grass.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Calibration Goal On")]
        static void CalibOn() => GameManager.DebugGoalOverride = 99999;
        [MenuItem("Tools/Hole Dev/Calibration Goal Off")]
        static void CalibOff() => GameManager.DebugGoalOverride = null;

        /// <summary>Imports DOTween from the local Asset Store cache without the import dialog.</summary>
        [MenuItem("Tools/Hole Dev/Import DOTween")]
        static void ImportDoTween()
        {
            var path = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
                "Unity/Asset Store-5.x/Demigiant/Editor ExtensionsAnimation/DOTween HOTween v2.unitypackage");
            AssetDatabase.ImportPackage(path, false);
        }

        /// <summary>Play as the build starts, from the Loading scene, whatever scene is open.</summary>
        [MenuItem("Tools/Hole Dev/Play From Loading")]
        static void PlayFromLoading()
        {
            UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Game/Scenes/Loading.unity");
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Hole Dev/Play From Open Scene")]
        static void PlayFromOpenScene() => UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null;

        /// <summary>Temp/dev_stick.txt: "down x y", "drag x y" or "up", in screen fractions. Sends the same events a finger does.</summary>
        [MenuItem("Tools/Hole Dev/Stick Event From File")]
        static void StickEvent()
        {
            var stick = Object.FindFirstObjectByType<MobileJoystick>(FindObjectsInactive.Exclude);
            if (!stick) { Debug.LogWarning("[Dev] no active joystick"); return; }
            var parts = File.ReadAllText("Temp/dev_stick.txt").Trim().Split(' ');
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 0 };
            if (parts.Length == 3)
                data.position = new Vector2(float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) * Screen.width, float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) * Screen.height);
            if (parts[0] == "down") stick.OnPointerDown(data);
            else if (parts[0] == "drag") stick.OnDrag(data);
            else stick.OnPointerUp(data);
        }

        /// <summary>Hole on screen, stick output and speed, to Temp/dev_view.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump View")]
        static void DumpView()
        {
            var gm = GameManager.Instance;
            var hole = gm.DebugHoles.Player;
            var stick = Object.FindFirstObjectByType<MobileJoystick>(FindObjectsInactive.Include);
            var v = Camera.main.WorldToViewportPoint(hole.Position);
            File.WriteAllText("Temp/dev_view.txt", $"view {v.x:F3} {v.y:F3} speed {hole.Velocity.magnitude:F2} vel {hole.Velocity:F2} stick {stick.Direction:F2} held {stick.Held} screenRight {HoleCameraController.ScreenRight:F2} screenUp {HoleCameraController.ScreenUp:F2}");
        }

        /// <summary>Measured fall times per object class, to Temp/fall_times.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Fall Times")]
        static void DumpFallTimes() => File.WriteAllText("Temp/fall_times.txt", GameplayVFXDebugPanel.FallReport());

        /// <summary>Saves the profile with its defaults as an asset, editable in the Inspector.</summary>
        [MenuItem("Tools/Hole Game/Create VFX Profile")]
        static void CreateVfxProfile()
        {
            const string path = "Assets/_Game/Resources/GameplayVFXProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<GameplayVFXProfile>(path)) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameplayVFXProfile>(), path);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Hole Dev/Time Scale 0.1x")]
        static void VerySlow() => Time.timeScale = 0.1f;

        /// <summary>How the open map's objects are classed for the swallow animation, to Temp/swallow_kinds.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Swallow Kinds")]
        static void DumpSwallowKinds()
        {
            var rows = Object.FindObjectsByType<Edible>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .GroupBy(e => (e.SwallowKind, e.NeonModel ?? e.name))
                .OrderBy(g => g.Key.SwallowKind).ThenByDescending(g => g.Count())
                .Select(g => $"{g.Key.SwallowKind}\t{g.Key.Item2}\t{g.Count()}\tmetric {g.Average(x => x.Metric):0.0}");
            File.WriteAllLines("Temp/swallow_kinds.txt", rows);
        }

        /// <summary>Temp/dev_size.txt: the player's size. Also reports trembling buildings to Temp/dev_shake.txt.</summary>
        [MenuItem("Tools/Hole Dev/Force Size From File")]
        static void ForceSize() => GameManager.Instance.DebugHoles.Player.ForceLevel(int.Parse(File.ReadAllText("Temp/dev_size.txt").Trim()));

        [MenuItem("Tools/Hole Dev/Dump Building Shake")]
        static void DumpShake()
        {
            var player = GameManager.Instance.DebugHoles.Player;
            var visual = player.transform.Find("Visual").localScale;
            File.WriteAllText("Temp/dev_shake.txt", $"1 size short: {BuildingShaker.Count(1)}, 2 sizes short: {BuildingShaker.Count(2)}, player size {player.SizeLevel}, mouth {visual.x / player.Radius:F3} x {visual.z / player.Radius:F3}");
        }

        /// <summary>Puts the hole right beside the nearest building 1 or 2 sizes out of reach, and reports that building.</summary>
        [MenuItem("Tools/Hole Dev/Teleport Beside Building")]
        static void TeleportBeside()
        {
            var hm = GameManager.Instance.DebugHoles;
            var p = hm.Player;
            var building = hm.Map.Edibles.Where(e => e && e.Current == Edible.State.Idle && e.IsBuilding && e.SwallowSize > p.Capacity && e.SwallowSize <= Hole.CapacityForLevel(p.SizeLevel + 2))
                .OrderBy(e => (e.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!building) { File.WriteAllText("Temp/dev_shake_target.txt", "none"); return; }
            var b = building.WorldBounds();
            var to = (p.Position - b.center); to.y = 0f;
            var dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.back;
            var at = b.center + dir * (Mathf.Max(b.extents.x, b.extents.z) + p.Radius + 0.5f);
            at.y = p.Position.y;
            p.transform.position = at;
            p.GetComponent<Rigidbody>().position = at;
            File.WriteAllText("Temp/dev_shake_target.txt", $"{building.NeonModel} needs {building.SwallowSize:F2}, hole holds {p.Capacity:F2}");
        }

        static EdibleGroup s_testTower;

        /// <summary>
        /// Swallows the lowest remaining floor of one tower, the way a hole under it would, and appends every floor's
        /// state and height to Temp/tower_test.txt. Run it again after the tower settles to take the next floor.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Tower Test Step")]
        static void TowerTestStep()
        {
            var hm = GameManager.Instance.DebugHoles;
            if (s_testTower == null)
            {
                s_testTower = hm.Map.Edibles.Where(e => e && e.IsBuilding && e.Group != null && e.Group.Members.Count >= 4 && e.Current == Edible.State.Idle)
                    .OrderBy(e => (e.WorldBounds().center - hm.Player.Position).sqrMagnitude).Select(e => e.Group).FirstOrDefault();
                File.WriteAllText("Temp/tower_test.txt", "");
            }
            if (s_testTower == null) { File.AppendAllText("Temp/tower_test.txt", "no tower\n"); return; }
            var left = s_testTower.Members.Where(m => m && m.Current != Edible.State.Eaten && m.Current != Edible.State.Falling).OrderBy(m => m.WorldBounds().min.y).ToList();
            if (left.Count > 0)
            {
                var c = left[0].WorldBounds().center;
                var at = new Vector3(c.x, hm.Player.Position.y, c.z);
                hm.Player.transform.position = at;
                hm.Player.GetComponent<Rigidbody>().position = at;
                left[0].StartFalling(hm.Player);
            }
            File.AppendAllText("Temp/tower_test.txt", "swallowed the lowest, floors left " + (left.Count - 1) + "\n");
        }

        [MenuItem("Tools/Hole Dev/Tower Test Report")]
        static void TowerTestReport()
        {
            var g = GameManager.Instance.DebugHoles.Map.GroundY;
            foreach (var m in s_testTower.Members.Where(x => x && x.Current != Edible.State.Eaten).OrderBy(x => x.WorldBounds().min.y))
            {
                var col = m.GetComponent<Collider>();
                var rend = m.GetComponentInChildren<Renderer>();
                var model = rend ? rend.transform : null;
                File.AppendAllText("Temp/tower_test.txt", $"  {m.Current} body bottom {(col ? col.bounds.min.y - g : 0f):F2}, picture bottom {(rend ? rend.bounds.min.y - g : 0f):F2}, model local {(m.transform.childCount > 0 ? m.transform.GetChild(0).localPosition : Vector3.zero):F2}\n");
            }
        }

        /// <summary>Puts the hole beside a tower at the size that makes it tremble, to run the swallow after a tremble.</summary>
        [MenuItem("Tools/Hole Dev/Tower Test Tremble")]
        static void TowerTestTremble()
        {
            var hm = GameManager.Instance.DebugHoles;
            var p = hm.Player;
            var e = hm.Map.Edibles.Where(x => x && x.IsBuilding && x.Group != null && x.Group.Members.Count >= 4 && x.Current == Edible.State.Idle && x.SwallowSize < 12f)
                .OrderBy(x => (x.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!e) { File.WriteAllText("Temp/tower_test.txt", "no tower\n"); return; }
            s_testTower = e.Group;
            int level = 1;
            while (Hole.CapacityForLevel(level) < e.SwallowSize) level++;
            s_testSwallowLevel = level;
            p.ForceLevel(level - 1);
            var b = e.WorldBounds();
            var at = new Vector3(b.center.x, p.Position.y, b.min.z - p.Radius - 0.5f);
            p.transform.position = at;
            p.GetComponent<Rigidbody>().position = at;
            File.WriteAllText("Temp/tower_test.txt", $"tower {e.NeonModel} needs {e.SwallowSize:F2}, trembling at size {level - 1}\n");
        }

        static int s_testSwallowLevel;

        /// <summary>Grows to the size that can swallow the tower, right where the hole stands.</summary>
        [MenuItem("Tools/Hole Dev/Tower Test Grow")]
        static void TowerTestGrow()
        {
            var p = GameManager.Instance.DebugHoles.Player;
            p.ForceLevel(s_testSwallowLevel);
            File.AppendAllText("Temp/tower_test.txt", $"grown to {s_testSwallowLevel}, trembling now: {BuildingShaker.Count(1)}\n");
        }

        [MenuItem("Tools/Hole Dev/Tower Test Reset")]
        static void TowerTestReset() => s_testTower = null;

        /// <summary>The open map's water, walls and ground heights, to Temp/dev_water.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Water And Walls")]
        static void DumpWater()
        {
            var map = GameManager.Instance.DebugHoles.Map;
            var sb = new StringBuilder($"{GameManager.Instance.DebugLevelName} ground {map.GroundY:F2}\n");
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!mr.sharedMaterial) continue;
                bool water = mr.sharedMaterial.shader.name == "Hole/Water";
                bool wall = mr.name.StartsWith("Quay") || mr.name.ToLowerInvariant().Contains("wall") && !mr.name.StartsWith("SeaWall_");
                if (!water && !wall) continue;
                var mf = mr.GetComponent<MeshFilter>();
                sb.AppendLine($"{(water ? "water" : "wall")} {mr.name} active {mr.gameObject.activeInHierarchy} enabled {mr.enabled} mesh {(mf && mf.sharedMesh ? mf.sharedMesh.name : "NONE")} y {mr.bounds.min.y:F2}..{mr.bounds.max.y:F2} size {mr.bounds.size:F0}");
            }
            sb.AppendLine("sea wall pieces " + map.Edibles.Count(e => e && e.name.StartsWith("SeaWall_")));
            File.WriteAllText("Temp/dev_water.txt", sb.ToString());
        }

        /// <summary>Temp/dev_audit.txt: first and last level index, or all levels without the file.</summary>
        /// <summary>While playing: the current hole widths (size 1 up to the last growth size) into LevelDef.HoleSizes of
        /// every level on this map, to adjust by hand in Levels.asset.</summary>
        [MenuItem("Tools/Hole Dev/Write Hole Sizes To Level")]
        static void WriteHoleSizes()
        {
            var def = GameManager.Instance ? GameManager.Instance.DebugDef : null;
            if (def == null || Hole.LevelRadii == null) { Debug.LogError("[HoleSizes] play a generated level first"); return; }
            int top = Hole.LevelRadii.Length - 1;
            if (def.GrowthPoints != null && def.GrowthPoints.Count > 0) top = Mathf.Min(top, def.GrowthPoints.Count);
            var widths = Enumerable.Range(1, top).Select(g => Mathf.Round(Hole.LevelRadii[g] * 200f) / 100f).ToList();
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:LevelDatabase")[0]));
            int n = 0;
            foreach (var l in db.Levels) if (l.SceneName == def.SceneName) { l.HoleSizes = new List<float>(widths); n++; }
            EditorUtility.SetDirty(db); AssetDatabase.SaveAssets();
            var text = $"{def.SceneName}: {n} levels\n" + string.Join("\n", widths.Select((w, i) => $"size {i + 1}\t{w:F2} m"));
            File.WriteAllText("Temp/hole_sizes.txt", text);
            Debug.Log("[HoleSizes] " + text);
        }

        [MenuItem("Tools/Hole Dev/Swallow Audit")]
        static void SwallowAudit()
        {
            int first = 0, last = int.MaxValue;
            if (File.Exists("Temp/dev_audit.txt"))
            {
                var parts = File.ReadAllText("Temp/dev_audit.txt").Trim().Split(' ');
                first = int.Parse(parts[0]);
                last = int.Parse(parts[1]);
            }
            LevelSwallowAudit.Run(first, last);
        }

        [MenuItem("Tools/Hole Dev/Slow Popups On")]
        static void SlowPopupsOn() => DG.Tweening.DOTween.unscaledTimeScale = 0.04f;

        [MenuItem("Tools/Hole Dev/Slow Popups Off")]
        static void SlowPopupsOff() => DG.Tweening.DOTween.unscaledTimeScale = 1f;

        /// <summary>Every popup's on-screen state to Temp/popup_state.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Popups")]
        static void DumpPopups()
        {
            var sb = new StringBuilder();
            sb.Append("timeScale=").Append(Time.timeScale).Append(' ').Append(GameManager.Instance ? GameManager.Instance.DebugState : "-").Append('\n');
            foreach (var fx in Resources.FindObjectsOfTypeAll<PopupFx>())
            {
                if (!fx.gameObject.scene.IsValid()) continue;
                var group = fx.GetComponent<CanvasGroup>();
                var content = fx.transform.Find("PopupContent");
                sb.Append(fx.name).Append(" active=").Append(fx.gameObject.activeInHierarchy).Append(" hiding=").Append(fx.Hiding)
                    .Append(" alpha=").Append(group ? group.alpha.ToString("F2") : "-")
                    .Append(" scale=").Append(content ? content.localScale.x.ToString("F2") : "-")
                    .Append(" raycasts=").Append(group && group.blocksRaycasts).Append('\n');
            }
            File.WriteAllText("Temp/popup_state.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Slow Wipe On")]
        static void SlowWipeOn() => HoleTransition.DebugSlow = 20f;

        [MenuItem("Tools/Hole Dev/Slow Wipe Off")]
        static void SlowWipeOff() => HoleTransition.DebugSlow = 1f;

        [MenuItem("Tools/Hole Dev/End Match Lose")]
        static void EndLose() => GameManager.Instance?.DebugEnd(false);

        [MenuItem("Tools/Hole Dev/End Match Win")]
        static void EndWin() => GameManager.Instance?.DebugEnd(true);

        [MenuItem("Tools/Hole Dev/Time Scale 3x")]
        static void Fast() => Time.timeScale = 3f;

        [MenuItem("Tools/Hole Dev/Time Scale 1x")]
        static void Normal() => Time.timeScale = 1f;

        [MenuItem("Tools/Hole Dev/Dump Characters")]
        static void DumpCharacters()
        {
            var sb = new StringBuilder();
            var skinned = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            sb.AppendLine($"skinned={skinned.Length}");
            foreach (var g in skinned.GroupBy(r =>
            {
                var an = r.GetComponentInParent<Animator>();
                var anim = r.GetComponentInParent<Animation>();
                return $"{(r.sharedMesh ? r.sharedMesh.name : "-")} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} animator={(an ? (an.runtimeAnimatorController ? an.runtimeAnimatorController.name : "NO_CONTROLLER") + " en=" + an.enabled + " avatar=" + (an.avatar ? an.avatar.name : "-") : "none")} legacy={(anim ? (anim.clip ? anim.clip.name : "noclip") : "none")}";
            }).OrderByDescending(g => g.Count()))
                sb.AppendLine($"{g.Count(),4}  {g.Key}  sample={GetPath(g.First().transform)}");
            File.WriteAllText("Temp/dev_chars.txt", sb.ToString());
        }

        static string GetPath(Transform t) { var s = t.name; for (int i = 0; i < 4 && t.parent; i++) { t = t.parent; s = t.name + "/" + s; } return s; }

        [MenuItem("Tools/Hole Dev/Dump Vehicle Axes")]
        static void DumpVehicleAxes()
        {
            var sb = new StringBuilder();
            foreach (var path in AssetDatabase.FindAssets("City_Vehicles t:Prefab", new[] { "Assets/GameObject" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = Vector3.zero;
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) { Object.DestroyImmediate(go); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // Where is the heavier/taller end? Wheels/cabin heuristics are unreliable; just report the long axis and root rotation.
                sb.AppendLine($"{prefab.name}: rootRot={prefab.transform.rotation.eulerAngles} size={b.size} center={b.center}");
                Object.DestroyImmediate(go);
            }
            File.WriteAllText("Temp/dev_vehicles.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Placed")]
        static void DumpPlaced()
        {
            var sb = new StringBuilder();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.parent == null || t.parent.name != "Placed") continue;
                    var rs = t.GetComponentsInChildren<Renderer>();
                    var b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.position, Vector3.zero);
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                    sb.AppendLine($"{t.name} prefab={(src ? src.name : "-")} pos={t.position} yaw={t.eulerAngles.y:F0} centre={b.center} size={b.size}");
                }
            File.WriteAllText("Temp/dev_placed.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Ground Tiles")]
        static void DumpGroundTiles()
        {
            var sb = new StringBuilder();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                var arena = root.name == "Arena" ? root.transform : root.transform.Find("Arena");
                var ground = arena ? arena.Find("Ground") : null;
                if (!ground) continue;
                foreach (var r in ground.GetComponentsInChildren<Renderer>(true))
                {
                    var b = r.bounds;
                    var t = r.transform; var path = t.name; for (int i = 0; i < 3 && t.parent && t.parent != ground; i++) { t = t.parent; path = t.name + "/" + path; }
                    sb.AppendLine($"{path} c=({b.center.x:F2},{b.center.y:F2},{b.center.z:F2}) s=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2})");
                }
            }
            File.WriteAllText("Temp/dev_tiles.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Floating")]
        static void DumpFloating()
        {
            var gm = GameManager.Instance;
            var sb = new StringBuilder();
            var m = gm ? gm.DebugHoles.Map : null;
            if (m == null) sb.AppendLine("no map");
            else
            {
                int count = 0;
                int mask = (1 << GameLayers.OnGround) | (1 << GameLayers.Ground);
                foreach (var e in m.Edibles)
                {
                    if (e.Current != Edible.State.Idle || !e.gameObject.activeInHierarchy) continue;
                    var b = e.WorldBounds();
                    if (b.min.y < m.GroundY + 1f) continue;
                    // Supported if anything (another piece or ground) is right under its bottom face.
                    var probe = new Vector3(b.center.x, b.min.y - 0.3f, b.center.z);
                    var hits = Physics.OverlapBox(probe, new Vector3(b.extents.x * 0.6f, 0.3f, b.extents.z * 0.6f), Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
                    if (hits.Any(c => c.attachedRigidbody != e.Body)) continue;
                    count++;
                    if (count <= 300) sb.AppendLine($"  {e.name} minY={b.min.y:F2} c={b.center}");
                }
                sb.Insert(0, $"floating={count}\n");
            }
            File.WriteAllText("Temp/dev_floating.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Play State")]
        static void Dump()
        {
            var gm = GameManager.Instance;
            var sb = new StringBuilder();
            if (!gm) sb.AppendLine("no GameManager");
            else
            {
                var hm = gm.DebugHoles;
                sb.AppendLine($"state={gm.DebugState} goal={gm.DebugGoal} time={gm.DebugTimeLeft:F1} fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0}");
                if (hm.Map != null)
                {
                    var m = hm.Map;
                    sb.AppendLine($"map edibles={m.Edibles.Count} eaten={m.Edibles.Count(e => e.Current == Edible.State.Eaten)} falling={m.Edibles.Count(e => e.Current == Edible.State.Falling)} loose={m.Edibles.Count(e => e.Current == Edible.State.Loose)} total={m.TotalPoints}");
                }
                foreach (var h in hm.Holes)
                    sb.AppendLine($"  {h.DisplayName} alive={h.Alive} pos={h.Position} size={h.SizeLevel} r={h.Radius:F2} score={h.Score} kills={h.Kills}");
            }
            File.WriteAllText("Temp/dev_state.txt", sb.ToString());
        }

        /// <summary>
        /// Level check appended to Temp/level_audit.txt: eat goals (and whether their icon rendered), Neon models
        /// placed far bigger than the other copies of the same model on the map, edible count, render stats.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Audit Current Level")]
        static void AuditLevel()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.DebugHoles.Map == null) return;
            var map = gm.DebugHoles.Map;
            var sb = new StringBuilder();
            sb.AppendLine($"=== {gm.DebugLevelName}: {map.Edibles.Count} edibles, tris {UnityStats.triangles / 1000}k, batches {UnityStats.batches}");
            var goals = gm.DebugEatGoals;
            if (goals != null)
                foreach (var g in goals)
                    sb.AppendLine($"  goal {g.Model ?? g.Kind.ToString()} x{g.Target} \"{g.Label}\" (on map {EatGoals.Remaining(map, g)}): icon {(g.Icon ? $"{IconCoverage(g.Icon, $"Temp/levels/icon_{gm.DebugLevelName.Split(' ')[0]}_{g.Model ?? g.Kind.ToString()}.png") * 100f:0}% drawn" : "MISSING")}");
            else sb.AppendLine($"  goal: {gm.DebugGoal} points");
            foreach (var grp in map.Edibles.Where(e => e && e.NeonModel != null).GroupBy(e => e.NeonModel))
            {
                var metrics = grp.Select(e => e.Metric).OrderBy(m => m).ToList();
                float median = metrics[metrics.Count / 2];
                var big = grp.Where(e => e.Metric > median * 2f && e.Metric > 1.5f).ToList();
                if (big.Count == 0) continue;
                sb.AppendLine($"  OVERSIZED {grp.Key}: {big.Count} of {metrics.Count} (median {median:0.0} m, max {metrics[metrics.Count - 1]:0.0} m) e.g. {PathOf(big[0].transform)}");
            }
            File.AppendAllText("Temp/level_audit.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Debug People Icon")]
        static void DebugPeopleIcon()
        {
            var e = EatGoals.Sample(EatKind.People);
            var sb = new StringBuilder();
            sb.AppendLine($"sample {(e ? PathOf(e.transform) : "null")} active={(e ? e.gameObject.activeInHierarchy : false)} bounds={(e ? e.WorldBounds().ToString() : "")}");
            if (e)
                foreach (var r in e.GetComponentsInChildren<Renderer>(true))
                {
                    var mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
                    sb.AppendLine($"  {r.GetType().Name} {r.name} enabled={r.enabled} active={r.gameObject.activeInHierarchy} layer={r.gameObject.layer} mesh={(mesh ? mesh.name + " v" + mesh.vertexCount : "null")} mat={(r.sharedMaterial ? r.sharedMaterial.name + " / " + r.sharedMaterial.shader.name : "null")} bounds={r.bounds.size} scale={r.transform.lossyScale}");
                }
            File.WriteAllText("Temp/people_icon.txt", sb.ToString());
        }

        /// <summary>Share of the icon's pixels that are not transparent; also saves it as a PNG.</summary>
        static float IconCoverage(Sprite icon, string path)
        {
            var src = icon.texture;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            int drawn = tex.GetPixels32().Count(c => c.a > 40);
            Object.DestroyImmediate(tex);
            return drawn / (float)(src.width * src.height);
        }

        /// <summary>Game view render stats of the last frame (triangles, batches, SetPass) appended to Temp/render_stats.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Render Stats")]
        static void DumpRenderStats()
        {
            var label = File.Exists("Temp/dev_label.txt") ? File.ReadAllText("Temp/dev_label.txt").Trim() : "";
            File.AppendAllText("Temp/render_stats.txt", $"{label}: tris {UnityStats.triangles / 1000}k  verts {UnityStats.vertices / 1000}k  batches {UnityStats.batches}  setpass {UnityStats.setPassCalls}  frame {UnityStats.frameTime * 1000f:0.0} ms  render {UnityStats.renderTime * 1000f:0.0} ms" + "\n");
        }

        [MenuItem("Tools/Hole Dev/Dump Rendering")]
        static void DumpRendering()
        {
            var sb = new StringBuilder();
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            sb.AppendLine($"pipeline={(rp ? rp.name : "null")} mainShadows={(rp ? rp.supportsMainLightShadows : false)} dist={(rp ? rp.shadowDistance : 0)} res={(rp ? rp.mainLightShadowmapResolution : 0)} cascades={(rp ? rp.shadowCascadeCount : 0)}");
            sb.AppendLine($"quality={QualitySettings.GetQualityLevel()} {QualitySettings.names[QualitySettings.GetQualityLevel()]} qShadows={QualitySettings.shadows} qRP={(QualitySettings.renderPipeline ? QualitySettings.renderPipeline.name : "null")}");
            sb.AppendLine($"sun={(RenderSettings.sun ? RenderSettings.sun.name : "null")} activeScene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine($"  light {l.name} type={l.type} enabled={l.isActiveAndEnabled} int={l.intensity} shadows={l.shadows} str={l.shadowStrength} bake={l.bakingOutput.lightmapBakeType} mask={l.cullingMask} scene={l.gameObject.scene.name}");
            var cam = Camera.main;
            if (cam) sb.AppendLine($"camera {cam.name} renderShadows={cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()?.renderShadows}");
            var mr = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.sharedMaterial && r.sharedMaterial.shader.name == "Hole/Master Shader");
            if (mr)
            {
                var sh = mr.sharedMaterial.shader;
                sb.AppendLine($"sample {mr.name} cast={mr.shadowCastingMode} recv={mr.receiveShadows} passes={mr.sharedMaterial.passCount} shader={AssetDatabase.GetAssetPath(sh)} supported={sh.isSupported} hasError={ShaderUtil.ShaderHasError(sh)} keywords={string.Join(",", mr.sharedMaterial.shaderKeywords)}");
                foreach (var msg in ShaderUtil.GetShaderMessages(sh)) sb.AppendLine($"  shader msg [{msg.severity}] {msg.message} line {msg.line} {msg.platform}");
            }
            var all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            sb.AppendLine($"renderers={all.Length} casting={all.Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)}");
            sb.AppendLine($"globalKeywords: {string.Join(",", Shader.enabledGlobalKeywords.Select(k => k.name).Where(n => n.Contains("SHADOW")))}");
            File.WriteAllText("Temp/dev_render.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Map Shaders")]
        static void DumpShaders()
        {
            var sb = new StringBuilder();
            var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var g in rends.Where(r => r.enabled).SelectMany(r => r.sharedMaterials.Where(m => m).Select(m => (r, m)))
                         .GroupBy(x => x.m.shader.name).OrderByDescending(g => g.Count()))
            {
                var sample = g.First();
                sb.AppendLine($"{g.Count(),5}  {g.Key}   e.g. {sample.r.name} mat={sample.m.name} size={sample.r.bounds.size} L={LayerMask.LayerToName(sample.r.gameObject.layer)} type={sample.r.GetType().Name}");
            }
            sb.AppendLine("\nMaster-shader renderers by material / vertex colour presence:");
            foreach (var g in rends.OfType<MeshRenderer>().Where(r => r.enabled && r.sharedMaterial && r.sharedMaterial.shader.name == "Hole/Master Shader")
                         .GroupBy(r =>
                         {
                             var mf = r.GetComponent<MeshFilter>();
                             var mesh = mf ? mf.sharedMesh : null;
                             bool hasCol = mesh && mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color);
                             var m = r.sharedMaterial;
                             return $"{m.name} colSrc={m.GetFloat("_ColorSource")} light={m.GetFloat("_LightingMode")} tex={(m.GetTexture("_MainTex") ? m.GetTexture("_MainTex").name : "none")} color={m.GetColor("_Color")} meshHasColors={hasCol}";
                         }).OrderByDescending(g => g.Count()))
                sb.AppendLine($"{g.Count(),5}  {g.Key}  e.g. {g.First().name}");
            File.WriteAllText("Temp/dev_shaders.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Non-Edibles")]
        static void DumpNonEdibles()
        {
            var gm = GameManager.Instance;
            var map = gm ? gm.DebugHoles.Map : null;
            if (map == null) return;
            var sb = new StringBuilder();
            var rends = map.Arena.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && r.gameObject.layer != GameLayers.Ground && !r.GetComponentInParent<Edible>())
                .ToList();
            sb.AppendLine($"non-edible renderers: {rends.Count}");
            if (rends.Count > 0) { var t = rends[0].transform; var full = t.name; while (t.parent) { t = t.parent; full = t.name + "/" + full; } sb.AppendLine("first: " + full + " rbInParent=" + (rends[0].GetComponentInParent<Rigidbody>(true) ? rends[0].GetComponentInParent<Rigidbody>(true).name : "none")); }
            foreach (var g in rends.GroupBy(r => { var t = r.transform; var path = ""; for (int i = 0; i < 4 && t; i++, t = t.parent) path = t.name + "/" + path; return path; }).OrderByDescending(g => g.Count()).Take(60))
                sb.AppendLine($"{g.Count(),4} {g.Key} size={g.First().bounds.size} col={(g.First().GetComponentInParent<Collider>() ? "y" : "n")}");
            sb.AppendLine("\nCharacter edibles:");
            foreach (var e in map.Edibles.Where(e => e.name.Contains("Character")).Take(15))
                sb.AppendLine($"  {e.name} metric={e.Metric:F2} pts={e.Points} state={e.Current} bounds={e.WorldBounds().size}");
            File.WriteAllText("Temp/dev_nonedible.txt", sb.ToString());
        }

        /// <summary>Temp/dev_scene.txt -> scene path. Lists what is rendered in it: root/section, prop base name, rigidbody or not, count, tris.</summary>
        [MenuItem("Tools/Hole Dev/Dump Scene Models")]
        static void DumpSceneModels()
        {
            var path = File.Exists("Temp/dev_scene.txt") ? File.ReadAllText("Temp/dev_scene.txt").Trim() : "Assets/Scenes/Maps/S_Diego_City001_Neon.unity";
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            var rows = new Dictionary<string, (int count, long tris)>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    var b = r.bounds;
                    bool flat = b.size.y < 0.35f;
                    var rb = r.GetComponentInParent<Rigidbody>(true);
                    // Section = child of Arena (or the root itself outside the arena); owner = the rigidbody or the section's direct child.
                    Transform section = r.transform, owner = r.transform;
                    while (section.parent && section.parent.name != "Arena" && section.parent.parent) { owner = section; section = section.parent; }
                    var o = rb ? rb.transform : owner;
                    string baseName = o.name.Split(new[] { " (" }, System.StringSplitOptions.None)[0];
                    long tris = 0;
                    var mf = r.GetComponent<MeshFilter>();
                    var mesh = mf ? mf.sharedMesh : (r as SkinnedMeshRenderer)?.sharedMesh;
                    if (mesh) for (int i = 0; i < mesh.subMeshCount; i++) tris += mesh.GetIndexCount(i) / 3;
                    string key = $"{root.name}/{section.name}	{(rb ? "RB" : "--")}	{(flat ? "flat" : "prop")}	{r.GetType().Name}	{baseName}";
                    rows.TryGetValue(key, out var v);
                    rows[key] = (v.count + 1, v.tris + tris);
                }
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            var sb = new StringBuilder();
            foreach (var kv in rows.OrderBy(k => k.Key)) sb.AppendLine($"{kv.Value.count}	{kv.Value.tris}	{kv.Key}");
            File.WriteAllText("Temp/dev_scene_models.txt", sb.ToString());
        }

        /// <summary>
        /// Survey of every level map (original scenes): one row per prop kind with count, levels, kind
        /// (RB = rigidbody, SC = scenery without one, OUT = outside the arena), skinned / VAT, footprint and height.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Survey All Level Models")]
        static void SurveyAllLevels()
        {
            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>("Assets/_Game/Data/Levels.asset");
            var rows = new Dictionary<string, (int count, HashSet<string> levels, float metric, float height, bool skinned, bool vat)>();
            foreach (var level in db.Levels)
            {
                string sceneName = level.SceneName.EndsWith("_Neon") ? level.SceneName.Substring(0, level.SceneName.Length - 5) : level.SceneName;
                var guid = AssetDatabase.FindAssets("t:Scene " + sceneName).FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == sceneName);
                if (guid == null) continue;
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), UnityEditor.SceneManagement.OpenSceneMode.Additive);
                var seen = new HashSet<Transform>();
                foreach (var root in scene.GetRootGameObjects())
                {
                    var arena = root.name == "Arena" ? root.transform : root.transform.Find("Arena");
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is SpriteRenderer) continue;
                        var rb = r.GetComponentInParent<Rigidbody>(true);
                        string kind;
                        Transform owner;
                        if (rb) { owner = rb.transform; kind = "RB"; }
                        else
                        {
                            if (r.bounds.size.y < 0.35f) continue;   // flat: ground
                            bool inArena = arena && r.transform.IsChildOf(arena);
                            if (inArena && (r.transform.IsChildOf(arena.Find("Ground") ?? arena) && arena.Find("Ground") != null)) continue;
                            owner = r.transform;
                            kind = inArena ? "SC" : "OUT";
                        }
                        if (!seen.Add(owner)) continue;
                        var rs = owner.GetComponentsInChildren<Renderer>(true).Where(x => !(x is ParticleSystemRenderer)).ToArray();
                        var bb = rs[0].bounds;
                        foreach (var x in rs) bb.Encapsulate(x.bounds);
                        float metric = (Mathf.Max(bb.size.x, bb.size.z) + Mathf.Min(bb.size.x, bb.size.z)) * 0.5f;
                        bool skinned = rs.Any(x => x is SkinnedMeshRenderer);
                        bool vat = rs.Any(x => x.sharedMaterial && x.sharedMaterial.IsKeywordEnabled("_MS_USE_VAT"));
                        string baseName = owner.name.Split(new[] { " (" }, System.StringSplitOptions.None)[0];
                        string key = kind + "	" + baseName;
                        rows.TryGetValue(key, out var v);
                        v.levels ??= new HashSet<string>();
                        v.levels.Add(sceneName);
                        rows[key] = (v.count + 1, v.levels, Mathf.Max(v.metric, metric), Mathf.Max(v.height, bb.size.y), v.skinned || skinned, v.vat || vat);
                    }
                }
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
            var sb = new StringBuilder();
            foreach (var kv in rows.OrderByDescending(k => k.Value.count))
                sb.AppendLine($"{kv.Value.count}	{kv.Key}	m={kv.Value.metric:F1}	h={kv.Value.height:F1}	{(kv.Value.skinned ? "SKIN" : "")}{(kv.Value.vat ? "VAT" : "")}	L={kv.Value.levels.Count}");
            File.WriteAllText("Temp/survey.txt", sb.ToString());
            Debug.Log($"[Dev] survey: {rows.Count} kinds -> Temp/survey.txt");
        }

        [MenuItem("Tools/Hole Dev/Dump Overlay")]
        static void DumpOverlay()
        {
            var sb = new StringBuilder();
            foreach (var o in Object.FindObjectsByType<WorldOverlay>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var img in o.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    var rt = img.rectTransform;
                    sb.AppendLine($"{PathOf(img.transform)} active={img.gameObject.activeInHierarchy} sprite={(img.sprite ? img.sprite.name : "null")} type={img.type} ppum={img.pixelsPerUnitMultiplier} color={img.color} size={rt.rect.size} scale={rt.lossyScale}");
                }
            File.WriteAllText("Temp/dev_overlay.txt", sb.ToString());
        }

        /// <summary>
        /// Temp/dev_view.txt -> "px py pz tx ty tz [fov]": renders the main camera from that spot (no UI) into
        /// Temp/view.png at 1080x1920, then puts the camera back. Works without the MCP bridge.
        /// </summary>
        [MenuItem("Tools/Hole Dev/Capture View From File")]
        static void CaptureView()
        {
            var cam = Camera.main;
            if (!cam || !File.Exists("Temp/dev_view.txt")) { Debug.LogWarning("[Dev] no camera or Temp/dev_view.txt"); return; }
            var v = File.ReadAllText("Temp/dev_view.txt").Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var t = cam.transform;
            var oldPos = t.position; var oldRot = t.rotation; float oldFov = cam.fieldOfView; float oldFar = cam.farClipPlane;
            t.position = new Vector3(v[0], v[1], v[2]);
            t.LookAt(new Vector3(v[3], v[4], v[5]));
            if (v.Length > 6) cam.fieldOfView = v[6];
            cam.farClipPlane = Mathf.Max(oldFar, 1500f);
            var rt = new RenderTexture(1080, 1920, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Temp/view.png", tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            t.SetPositionAndRotation(oldPos, oldRot);
            cam.fieldOfView = oldFov;
            cam.farClipPlane = oldFar;
        }

        /// <summary>Renderers larger than 40 m (ground planes, sea, backdrops): name, type, shader, layer, bounds -> Temp/dev_big.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Big Renderers")]
        static void DumpBig()
        {
            var sb = new StringBuilder();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (Mathf.Max(b.size.x, b.size.z) < 40f) continue;
                var mats = string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name : "null"));
                sb.AppendLine($"{PathOf(r.transform)} {r.GetType().Name} enabled={r.enabled} layer={LayerMask.LayerToName(r.gameObject.layer)} y={b.center.y:F2} size={b.size} mats={mats}");
            }
            File.WriteAllText("Temp/dev_big.txt", sb.ToString());
        }

        /// <summary>Switches the night look on/off on the running map (to compare the same view day / night).</summary>
        [MenuItem("Tools/Hole Dev/Toggle Night")]
        static void ToggleNight()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.DebugHoles.Map == null) return;
            if (NightMode.Active) NightMode.Clear();
            else NightMode.Apply(gm.DebugHoles.Map, Camera.main, true);
        }

        [MenuItem("Tools/Hole Dev/Capture Game")]
        static void CaptureGame()
        {
            // Game view capture includes the UI overlay.
            ScreenCapture.CaptureScreenshot("Temp/game.png");
        }
            // Repro for "small things get shoved to the rim and ride along outside it": grows the player to size 9,
        // drives it through the nearest bush/tree group and logs those edibles for 4 s into Temp/dev_push.txt.
        static readonly List<Edible> s_pushWatch = new List<Edible>();
        static readonly StringBuilder s_pushLog = new StringBuilder();
        static double s_pushStart;

        [MenuItem("Tools/Hole Dev/Test Push Small")]
        static void TestPush()
        {
            var gm = GameManager.Instance;
            var hm = gm ? gm.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            p.ForceLevel(9);
            if (File.Exists("Temp/dev_push_magnet.txt")) p.MagnetUntil = Time.time + 10f;
            // Phone conditions from the bug report: speed boost on, ~27 fps.
            if (File.Exists("Temp/dev_push_boost.txt")) { p.SpeedBoostUntil = Time.time + 10f; Application.targetFrameRate = 25; QualitySettings.vSyncCount = 0; }
            var key = File.Exists("Temp/dev_push_key.txt") ? File.ReadAllText("Temp/dev_push_key.txt").Trim() : "bush";
            // "edge": the candidate farthest from the middle of the map, driven through outwards.
            bool edge = File.Exists("Temp/dev_push_edge.txt");
            var mid = Vector3.zero;
            foreach (var e in hm.Map.Edibles) mid += e.WorldBounds().center;
            mid /= Mathf.Max(1, hm.Map.Edibles.Count);
            var target = hm.Map.Edibles.Where(e => e.Current == Edible.State.Idle && e.name.ToLowerInvariant().Contains(key))
                .OrderBy(e => edge ? -(e.WorldBounds().center - mid).sqrMagnitude : (e.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            if (!target) { Debug.LogWarning("[Dev] no " + key); return; }
            var c = target.WorldBounds().center;
            var dir = edge ? Vector3.ProjectOnPlane(c - mid, Vector3.up).normalized : Vector3.right;
            // "along": drive along the row instead of across it (start a bit outside, heading sideways).
            if (File.Exists("Temp/dev_push_along.txt")) dir = Vector3.Cross(Vector3.up, dir);
            var start = c - dir * 6f;
            p.transform.position = new Vector3(start.x, p.Position.y, start.z);
            p.GetComponent<Rigidbody>().position = p.transform.position;
            gm.DebugInputOverride = new Vector2(dir.x, dir.z);
            s_pushWatch.Clear();
            s_pushWatch.AddRange(hm.Map.Edibles.Where(e => e.Current != Edible.State.Eaten && (e.WorldBounds().center - c).sqrMagnitude < 100f));
            s_pushLog.Clear();
            s_pushLog.AppendLine($"target {target.name} at {c} metric={target.Metric:F2} cap={p.Capacity:F2} watch={s_pushWatch.Count}");
            s_pushDrive = File.Exists("Temp/dev_push_time.txt") ? double.Parse(File.ReadAllText("Temp/dev_push_time.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture) : 1.2;
            s_pushStart = EditorApplication.timeSinceStartup;
            EditorApplication.update -= PushTick;
            EditorApplication.update += PushTick;
        }

        static double s_pushNext, s_pushDrive = 1.2;
        static void PushTick()
        {
            var gm = GameManager.Instance;
            var p = gm && gm.DebugHoles ? gm.DebugHoles.Player : null;
            double t = EditorApplication.timeSinceStartup - s_pushStart;
            if (!p || t > s_pushDrive + 3.0)
            {
                EditorApplication.update -= PushTick;
                if (gm) gm.DebugInputOverride = null;
                File.WriteAllText("Temp/dev_push.txt", s_pushLog.ToString());
                return;
            }
            if (EditorApplication.timeSinceStartup < s_pushNext) return;
            s_pushNext = EditorApplication.timeSinceStartup + 0.2;
            if (t > s_pushDrive) gm.DebugInputOverride = Vector2.zero; // stop right on top of them
            s_pushLog.AppendLine($"t={t:F1} hole={p.Position} r={p.Radius:F2}");
            foreach (var e in s_pushWatch)
            {
                if (!e || e.Current == Edible.State.Eaten) continue;
                var b = e.WorldBounds();
                var d = b.center - p.Position; d.y = 0;
                s_pushLog.AppendLine($"   {e.name} {e.Current} layer={LayerMask.LayerToName(e.gameObject.layer)} kin={e.Body.isKinematic} dist={d.magnitude:F2} y={b.min.y:F2}..{b.max.y:F2} m={e.Metric:F2} v={e.Body.linearVelocity.magnitude:F1}");
            }
        }
            // Things that were shoved off their spot: remember every edible's start position, later list the ones
        // that moved (not eaten, not a mover) with their state and where the nearest hole is. Temp/dev_moved.txt
        static readonly Dictionary<Edible, Vector3> s_startPos = new Dictionary<Edible, Vector3>();

        [MenuItem("Tools/Hole Dev/Mark Positions")]
        static void MarkPositions()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (hm == null || hm.Map == null) return;
            s_startPos.Clear();
            foreach (var e in hm.Map.Edibles)
                if (e && e.Current == Edible.State.Idle && !e.GetComponent<PathMover>() && !e.GetComponentInChildren<ToyRig>() && !e.GetComponentInChildren<Animator>())
                    s_startPos[e] = e.transform.position;
            Debug.Log("[Dev] marked " + s_startPos.Count);
        }

        [MenuItem("Tools/Hole Dev/Dump Moved")]
        static void DumpMoved()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            if (hm == null) return;
            var sb = new StringBuilder();
            foreach (var kv in s_startPos)
            {
                var e = kv.Key;
                if (!e || e.Current == Edible.State.Eaten) continue;
                var moved = e.transform.position - kv.Value;
                if (moved.magnitude < 0.3f) continue;
                var b = e.WorldBounds();
                string near = "";
                float best = float.MaxValue;
                foreach (var h in hm.Holes)
                {
                    var d = b.center - h.Position; d.y = 0;
                    if (d.magnitude < best) { best = d.magnitude; near = $"{h.DisplayName} d={d.magnitude:F2} r={h.Radius:F2} cap={h.Capacity:F2}"; }
                }
                sb.AppendLine($"{e.name} {e.Current} L={LayerMask.LayerToName(e.gameObject.layer)} kin={e.Body.isKinematic} moved={moved.magnitude:F2} y={b.min.y:F2} m={e.SwallowSize:F2} onGround={hm.Map.IsOnGround(b.center)} near {near}");
            }
            File.WriteAllText("Temp/dev_moved.txt", sb.ToString());
        }
            [MenuItem("Tools/Hole Dev/Old Falling Collisions On")]
        static void OldCollOn() => Physics.IgnoreLayerCollision(GameLayers.InHole, GameLayers.OnGround, false);

        [MenuItem("Tools/Hole Dev/Old Falling Collisions Off")]
        static void OldCollOff() => Physics.IgnoreLayerCollision(GameLayers.InHole, GameLayers.OnGround, true);
            // Size-up effect check: levels the player up once and captures the Game view at a few moments
        // of the effect into Temp/sizeup_0..3.png.
        static readonly float[] s_sizeUpShots = { 0.12f, 0.3f, 0.55f, 0.9f };
        static int s_sizeUpShot;
        static double s_sizeUpStart;

        [MenuItem("Tools/Hole Dev/Size Up Preview")]
        static void SizeUpPreview()
        {
            var p = GameManager.Instance ? GameManager.Instance.DebugHoles.Player : null;
            if (!p) return;
            p.AddPoints(Mathf.Max(1, Hole.XpForLevel(p.SizeLevel + 1) - p.Xp));
            s_sizeUpShot = 0;
            s_sizeUpStart = EditorApplication.timeSinceStartup;
            EditorApplication.update -= SizeUpTick;
            EditorApplication.update += SizeUpTick;
        }

        static void SizeUpTick()
        {
            if (s_sizeUpShot >= s_sizeUpShots.Length) { EditorApplication.update -= SizeUpTick; return; }
            if (EditorApplication.timeSinceStartup - s_sizeUpStart < s_sizeUpShots[s_sizeUpShot]) return;
            ScreenCapture.CaptureScreenshot($"Temp/sizeup_{s_sizeUpShot}.png");
            s_sizeUpShot++;
        }
            // Sea check: puts the player on open water Temp/dev_sea.txt metres from the coast (default 8) and sails it
        // along the coast (or straight out with "out" as the second word), so the wake / "got lost" guide show.
        [MenuItem("Tools/Hole Dev/Sail Out To Sea")]
        static void SailOut()
        {
            var gm = GameManager.Instance;
            var hm = gm ? gm.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p || !WaterShore.Sea) { Debug.LogWarning("[Dev] no player or no sea"); return; }
            var args = File.Exists("Temp/dev_sea.txt") ? File.ReadAllText("Temp/dev_sea.txt").Trim().Split(' ') : new string[0];
            float want = args.Length > 0 ? float.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 8f;
            bool outward = args.Length > 1 && args[1] == "out";
            var b = hm.Map.PlayBounds;
            Vector3 best = p.Position;
            float bestErr = float.MaxValue;
            for (int i = 0; i < 4000; i++)
            {
                var q = new Vector3(Random.Range(b.min.x + 6f, b.max.x - 6f), p.Position.y, Random.Range(b.min.z + 6f, b.max.z - 6f));
                float err = Mathf.Abs(WaterShore.DistanceToLand(q) - want);
                if (err < bestErr) { bestErr = err; best = q; }
            }
            p.transform.position = best;
            p.GetComponent<Rigidbody>().position = best;
            var toLand = WaterShore.DirectionToLand(best);
            var dir = outward ? -toLand : args.Length > 1 && args[1] == "in" ? toLand : Vector3.Cross(Vector3.up, toLand);
            gm.DebugInputOverride = new Vector2(dir.x, dir.z);
            Debug.Log($"[Dev] sailing from {best} dist={WaterShore.DistanceToLand(best):F1} out={outward}");
        }
            // Burst of Game view captures: Temp/burst_0..5.png, one every 0.3 s.
        static int s_burstShot;
        static double s_burstNext;

        [MenuItem("Tools/Hole Dev/Capture Burst")]
        static void CaptureBurst()
        {
            s_burstShot = 0;
            s_burstNext = EditorApplication.timeSinceStartup;
            EditorApplication.update -= BurstTick;
            EditorApplication.update += BurstTick;
        }

        static void BurstTick()
        {
            if (s_burstShot >= 6) { EditorApplication.update -= BurstTick; return; }
            if (EditorApplication.timeSinceStartup < s_burstNext) return;
            ScreenCapture.CaptureScreenshot($"Temp/burst_{s_burstShot}.png");
            s_burstShot++;
            s_burstNext = EditorApplication.timeSinceStartup + 0.3;
        }

        /// <summary>Neon conversion of the levels listed (0-based, space separated) in Temp/dev_neon.txt; report in Temp/dev_neon_report.txt.</summary>
        [MenuItem("Tools/Hole Dev/Build Neon Levels From File")]
        static void BuildNeonFromFile()
        {
            var report = new System.Collections.Generic.List<string>();
            foreach (var tok in File.ReadAllText("Temp/dev_neon.txt").Split(new[] { ' ', ',', (char)10, (char)13 }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                int i = int.Parse(tok);
                try { report.Add($"L{i + 1} " + ModelSwap.BuildNeonLevel(i)); }
                catch (System.Exception ex) { report.Add($"L{i + 1} FAILED {ex.Message}"); Debug.LogException(ex); }
                finally { EditorUtility.ClearProgressBar(); }
            }
            ModelSwap.PruneBuildScenes();
            File.WriteAllText("Temp/dev_neon_report.txt", string.Join(System.Environment.NewLine, report));
        }

        /// <summary>Every idle edible: model, where it came from (map, extra fill, sea wall) and the ground under it. Temp/dev_census.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Edible Census")]
        static void DumpCensus()
        {
            var map = GameManager.Instance && GameManager.Instance.DebugHoles ? GameManager.Instance.DebugHoles.Map : null;
            if (map == null) return;
            var rows = new List<(string Model, string Source, string Ground, Vector3 Pos, Vector3 Size)>();
            var grounds = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.gameObject.layer == GameLayers.Ground && r.bounds.size.y < 1f && r.bounds.size.x < 120f && r.bounds.size.z < 120f).ToList();
            foreach (var e in map.Edibles)
            {
                if (!e || !e.gameObject.activeInHierarchy || e.Current != Edible.State.Idle) continue;
                string source = "map";
                for (var t = e.transform; t; t = t.parent)
                    if (t.name == "ExtraItems" || t.name == "ExtraBuildings" || t.name == "SeaWall") { source = t.name; break; }
                string model = e.NeonModel ?? e.name.Split(' ')[0];
                var b = e.WorldBounds();
                // Topmost flat ground piece under the centre (road, pavement, grass...).
                string ground = "-";
                float top = float.NegativeInfinity;
                foreach (var r in grounds)
                {
                    var gb = r.bounds;
                    if (gb.max.y <= top || b.center.x < gb.min.x || b.center.x > gb.max.x || b.center.z < gb.min.z || b.center.z > gb.max.z) continue;
                    top = gb.max.y;
                    ground = r.name.Split(' ')[0] + "/" + (r.sharedMaterial ? r.sharedMaterial.name.Split(' ')[0] : "-");
                }
                rows.Add((model, source, ground, b.center, b.size));
            }
            var sb = new StringBuilder();
            sb.AppendLine("== by model/source");
            foreach (var g in rows.GroupBy(r => (r.Model, r.Source)).OrderByDescending(g => g.Count()))
                sb.AppendLine($"{g.Count(),5} {g.Key.Model} [{g.Key.Source}]");
            sb.AppendLine("== by model/ground");
            foreach (var g in rows.GroupBy(r => (r.Model, r.Ground)).OrderByDescending(g => g.Count()))
                sb.AppendLine($"{g.Count(),5} {g.Key.Model} on {g.Key.Ground}");
            sb.AppendLine("== rows");
            foreach (var r in rows) sb.AppendLine($"{r.Model}|{r.Source}|{r.Ground}|{r.Pos.x:F1}|{r.Pos.z:F1}|{r.Size.x:F1}|{r.Size.y:F1}|{r.Size.z:F1}");
            File.WriteAllText("Temp/dev_census.txt", sb.ToString());
        }

        /// <summary>One capture per line of Temp/dev_views.txt ("px py pz tx ty tz fov name") into Temp/name.png.</summary>
        [MenuItem("Tools/Hole Dev/Capture Views From File")]
        static void CaptureViews()
        {
            foreach (var line in File.ReadAllLines("Temp/dev_views.txt").Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var parts = line.Split(' ');
                File.WriteAllText("Temp/dev_view.txt", string.Join(" ", parts.Take(7)));
                CaptureView();
                File.Copy("Temp/view.png", $"Temp/{parts[7]}.png", true);
            }
        }

        /// <summary>Triangles, bounds and materials of the model assets listed (one path per line) in Temp/dev_models.txt.</summary>
        [MenuItem("Tools/Hole Dev/Dump Models From File")]
        static void DumpModelsFromFile()
        {
            var sb = new StringBuilder();
            foreach (var path in File.ReadAllLines("Temp/dev_models.txt").Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                sb.AppendLine(path);
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (a is Mesh m)
                    {
                        long tris = 0;
                        for (int s = 0; s < m.subMeshCount; s++) tris += m.GetIndexCount(s) / 3;
                        sb.AppendLine($"  mesh {m.name}: tris={tris} verts={m.vertexCount} subs={m.subMeshCount} bounds min={m.bounds.min} max={m.bounds.max}");
                    }
                    else if (a is GameObject go && go.transform.parent == null)
                        foreach (var t in go.GetComponentsInChildren<Transform>(true))
                            sb.AppendLine($"  node {t.name}: pos={t.localPosition} rot={t.localEulerAngles} scale={t.localScale} renderer={(t.GetComponent<Renderer>() ? t.GetComponent<Renderer>().sharedMaterials.Length : -1)}");
                }
            }
            File.WriteAllText("Temp/dev_models_report.txt", sb.ToString());
        }
    }
}
