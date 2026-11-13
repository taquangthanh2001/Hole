using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditorInternal;
using UnityEditor.Profiling;

namespace HoleGame.EditorTools
{
    /// <summary>Where the main thread allocates garbage: Profiler on, play a while, then dump to Temp/dev_gc.txt.</summary>
    public static class DevGcDump
    {
        [MenuItem("Tools/Hole Dev/Profiler Record On")]
        static void On() { ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; }

        [MenuItem("Tools/Hole Dev/Profiler Record Off")]
        static void Off() => ProfilerDriver.enabled = false;

        [MenuItem("Tools/Hole Dev/Dump Profiler GC")]
        static void Dump()
        {
            int last = ProfilerDriver.lastFrameIndex, first = System.Math.Max(ProfilerDriver.firstFrameIndex, last - 299);
            var bytes = new Dictionary<string, double>();
            int frames = 0;
            double total = 0;
            for (int f = first; f <= last && last >= 0; f++)
            {
                using (var h = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.Default, HierarchyFrameDataView.columnGcMemory, false))
                {
                    if (h == null || !h.valid) continue;
                    frames++;
                    var path = new List<int>();
                    var kids = new List<int>();
                    void Walk(int id, string trail)
                    {
                        h.GetItemChildren(id, kids);
                        foreach (var k in kids.ToArray())
                        {
                            var n = h.GetItemName(k);
                            if (n == "GC.Alloc")
                            {
                                double b = h.GetItemColumnDataAsDouble(k, HierarchyFrameDataView.columnGcMemory);
                                bytes.TryGetValue(trail, out var v);
                                bytes[trail] = v + b;
                                total += b;
                            }
                            else Walk(k, trail.Length == 0 ? n : trail.Split('>').Length >= 4 ? trail.Substring(trail.IndexOf('>') + 1) + ">" + n : trail + ">" + n);
                        }
                    }
                    Walk(h.GetRootItemID(), "");
                }
            }
            var sb = new StringBuilder($"frames {frames}, GC {total / 1024 / System.Math.Max(1, frames):F1} KB/frame\n");
            foreach (var kv in bytes.OrderByDescending(k => k.Value).Take(40))
                sb.AppendLine($"{kv.Value / 1024 / System.Math.Max(1, frames),8:F2} KB  {kv.Key}");
            File.WriteAllText("Temp/dev_gc.txt", sb.ToString());
        }
    }
}
