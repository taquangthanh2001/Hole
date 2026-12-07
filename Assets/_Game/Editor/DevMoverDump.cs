using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>Every route mover in play: speed and what stops it, appended to Temp/movers.txt (to find traffic jams).</summary>
    public static class DevMoverDump
    {
        [MenuItem("Tools/Hole Dev/Dump Movers")]
        static void Dump()
        {
            var movers = Object.FindObjectsByType<PathMover>(FindObjectsSortMode.None);
            int stopped = movers.Count(m => m.CurrentSpeed <= 0.01f);
            var sb = new StringBuilder($"t {Time.time:0.0}: movers {movers.Length}, stopped {stopped}\n");
            foreach (var m in movers.Where(m => m.CurrentSpeed <= 0.01f))
                sb.AppendLine($"  {m.name} @{m.transform.position:F0} by {m.BlockedBy}");
            File.AppendAllText("Temp/movers.txt", sb.ToString());
        }
    }
}
