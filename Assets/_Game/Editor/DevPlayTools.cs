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

        [MenuItem("Tools/Hole Dev/Capture Game")]
        static void CaptureGame()
        {
            // Game view capture includes the UI overlay.
            ScreenCapture.CaptureScreenshot("Temp/game.png");
        }
    }
}
