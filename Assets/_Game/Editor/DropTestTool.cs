using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Dev test: grows the player hole until the nearest tall building fits well inside it, puts the hole beside it and
    /// drives it in with the joystick until the building is in the middle. Logs where the hole was when the building
    /// started to fall and how far the building leans while it drops, to Temp/drop_test.txt.
    /// Temp/drop_target.txt (optional): part of the model name to test.
    /// </summary>
    public static class DropTestTool
    {
        static Edible s_target; static Hole s_hole; static Vector3 s_dir; static float s_t0, s_next; static bool s_logged, s_loose; static float s_offset;
        static readonly StringBuilder s_log = new StringBuilder();

        [MenuItem("Tools/Hole Dev/Building Drop Test")]
        static void Run()
        {
            var hm = GameManager.Instance ? GameManager.Instance.DebugHoles : null;
            var p = hm ? hm.Player : null;
            if (!p) return;
            // Temp/drop_offset.txt: metres to the side of the building the hole's centre passes (0 = straight over it).
            s_offset = File.Exists("Temp/drop_offset.txt") ? float.Parse(File.ReadAllText("Temp/drop_offset.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture) : 0f;
            string want = File.Exists("Temp/drop_target.txt") ? File.ReadAllText("Temp/drop_target.txt").Trim() : "";
            s_target = hm.Map.Edibles.Where(e => e && e.Current == Edible.State.Idle && e.ItemLevel > 0 && e.WorldBounds().size.y > 6f
                    && (want == "" || e.name.Contains(want)))
                .OrderBy(e => (e.WorldBounds().center - p.Position).sqrMagnitude).FirstOrDefault();
            s_log.Clear();
            if (!s_target) { File.WriteAllText("Temp/drop_test.txt", "no building"); return; }
            int lvl = Mathf.Max(p.SizeLevel, s_target.ItemLevel);
            while (lvl < 15 && Hole.RadiusForLevel(lvl) * 2f < s_target.FitSize * 1.3f) lvl++;
            p.ForceLevel(lvl);
            float r = Hole.RadiusForLevel(lvl);
            var b = s_target.WorldBounds();
            // Come in from a side where the start is on the island (the map clamps the hole to it).
            var start = p.Position;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                s_dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                start = b.center - s_dir * (Mathf.Max(b.extents.x, b.extents.z) + r + 1f) + new Vector3(-s_dir.z, 0f, s_dir.x) * s_offset;
                start.y = p.Position.y;
                if ((hm.Map.Clamp(start, 0f) - start).sqrMagnitude < 0.01f) break;
            }
            p.transform.position = start; p.GetComponent<Rigidbody>().position = start;
            s_hole = p; s_t0 = Time.time; s_next = 0f; s_logged = false; s_loose = false;
            s_log.AppendLine($"passing {s_offset:F1} m to the side: {s_target.name} level {s_target.ItemLevel} size {b.size:F1} footprint diagonal {s_target.FitSize:F1}, hole size {lvl} radius {r:F1} (diameter {2 * r:F1})");
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (!Application.isPlaying || !s_target || !s_hole) { EditorApplication.update -= Tick; return; }
            var b = s_target.WorldBounds();
            var to = b.center - s_hole.Position; to.y = 0;
            // Wait until the hole has finished growing, then drive in.
            if (s_target.Current != Edible.State.Falling && s_target.Current != Edible.State.Eaten && Mathf.Abs(s_hole.Radius - Hole.RadiusForLevel(s_hole.SizeLevel)) > 0.05f) return;
            // Joystick towards the building like a player, let go once the building is in the middle of the hole.
            GameManager.Instance.DebugInputOverride = Vector3.Dot(to, s_dir) > 0.3f && s_target.Current != Edible.State.Eaten
                ? new Vector2(Vector3.Dot(s_dir, HoleCameraController.ScreenRight), Vector3.Dot(s_dir, HoleCameraController.ScreenUp)).normalized
                : (Vector2?)null;
            if (s_target.Current == Edible.State.Loose && !s_loose)
            {
                s_loose = true;
                s_log.AppendLine($"knocked loose by something falling: centre {to.magnitude:F1} m from the hole, lean {Vector3.Angle(s_target.transform.up, Vector3.up):F0} deg");
            }
            if (s_target.Current != Edible.State.Falling && s_target.Current != Edible.State.Eaten) return;
            float t = Time.time - s_target.FallStartTime;
            if (!s_logged)
            {
                s_logged = true;
                float half = s_target.FitSize * 0.5f;
                s_log.AppendLine($"group {(s_target.Group != null ? s_target.Group.Members.Count : 0)}, {(s_target.Body.constraints != RigidbodyConstraints.None ? "KEPT UPRIGHT" : "free to tip")}; starts falling: building centre {to.magnitude:F1} m from the hole centre (radius {s_hole.Radius:F1}); its corners reach {to.magnitude + half:F1} m, so {(to.magnitude + half > s_hole.Radius ? "part of it still stands on the ground past the rim" : "it is fully over the opening")}");
            }
            if (t >= s_next)
            {
                s_next += 0.1f;
                s_log.AppendLine($"  t {t:F1}s lean {Vector3.Angle(s_target.transform.up, Vector3.up):F0} deg, bottom {b.min.y - GameManager.Instance.DebugHoles.Map.GroundY:F1} m, centre from hole {to.magnitude:F1} m");
            }
            if (s_target.Current == Edible.State.Eaten || t > 4f)
            {
                s_log.AppendLine(s_target.Current == Edible.State.Eaten ? "eaten" : "still falling after 4 s");
                File.WriteAllText("Temp/drop_test.txt", s_log.ToString());
                GameManager.Instance.DebugInputOverride = null;
                EditorApplication.update -= Tick;
            }
        }
    }
}
