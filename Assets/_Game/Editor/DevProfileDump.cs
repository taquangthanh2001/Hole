using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using Unity.Profiling.LowLevel;

namespace HoleGame.EditorTools
{
    /// <summary>Summarises the frames the Profiler window holds (e.g. from a device) into Temp/dev_profile.txt.</summary>
    public static class DevProfileDump
    {
        [MenuItem("Tools/Hole Dev/Connect Profiler To Device")]
        static void Connect()
        {
            var sb = new StringBuilder();
            foreach (var id in ProfilerDriver.GetAvailableProfilers())
                sb.AppendLine($"available {id}: {ProfilerDriver.GetConnectionIdentifier(id)}");
            var android = ProfilerDriver.GetAvailableProfilers().FirstOrDefault(id => ProfilerDriver.GetConnectionIdentifier(id).Contains("Android"));
            if (android != 0) ProfilerDriver.connectedProfiler = android;
            else ProfilerDriver.DirectURLConnect("127.0.0.1:34999");
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.enabled = true;
            sb.AppendLine($"connected: {ProfilerDriver.GetConnectionIdentifier(ProfilerDriver.connectedProfiler)}");
            File.WriteAllText("Temp/dev_profile.txt", sb.ToString());
        }

        [MenuItem("Tools/Hole Dev/Dump Profiler Frames")]
        static void Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"connection: {ProfilerDriver.GetConnectionIdentifier(ProfilerDriver.connectedProfiler)} frames {ProfilerDriver.firstFrameIndex}..{ProfilerDriver.lastFrameIndex}");
            int last = ProfilerDriver.lastFrameIndex, first = System.Math.Max(ProfilerDriver.firstFrameIndex, last - 299);
            if (last < 0) { File.WriteAllText("Temp/dev_profile.txt", sb.ToString()); return; }

            var frameMs = new List<float>();
            var counters = new Dictionary<string, List<double>>();
            var selfByThread = new Dictionary<string, Dictionary<string, double>>();
            int frames = 0;
            for (int f = first; f <= last; f++)
            {
                frames++;
                for (int t = 0; t < 64; t++)
                {
                    string threadName;
                    using (var raw = ProfilerDriver.GetRawFrameDataView(f, t))
                    {
                        if (raw == null || !raw.valid) break;
                        threadName = raw.threadGroupName + "/" + raw.threadName;
                        if (t == 0)
                        {
                            frameMs.Add(raw.frameTimeMs);
                            var markers = new List<FrameDataView.MarkerInfo>();
                            raw.GetMarkers(markers);
                            foreach (var m in markers)
                            {
                                if ((m.flags & MarkerFlags.Counter) == 0 || !raw.HasCounterValue(m.id)) continue;
                                if (!counters.TryGetValue(m.name, out var l)) counters[m.name] = l = new List<double>();
                                l.Add(raw.GetCounterValueAsDouble(m.id));
                            }
                        }
                    }
                    if (t != 0 && !threadName.Contains("Render Thread") && !threadName.Contains("Job")) continue;
                    using (var h = ProfilerDriver.GetHierarchyFrameDataView(f, t, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnSelfTime, false))
                    {
                        if (h == null || !h.valid) continue;
                        string key = threadName.Contains("Job") ? "Jobs" : threadName;
                        if (!selfByThread.TryGetValue(key, out var d)) selfByThread[key] = d = new Dictionary<string, double>();
                        var stack = new Stack<int>(); stack.Push(h.GetRootItemID());
                        var kids = new List<int>();
                        while (stack.Count > 0)
                        {
                            int id = stack.Pop();
                            if (id != h.GetRootItemID())
                            {
                                var n = h.GetItemName(id);
                                d.TryGetValue(n, out var v);
                                d[n] = v + h.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime);
                            }
                            h.GetItemChildren(id, kids);
                            foreach (var k in kids) stack.Push(k);
                        }
                    }
                }
            }
            var sorted = frameMs.OrderBy(x => x).ToList();
            sb.AppendLine($"frames {frames}: avg {frameMs.Average():F1} ms ({1000f / frameMs.Average():F1} fps), median {sorted[sorted.Count / 2]:F1}, p95 {sorted[(int)(sorted.Count * 0.95f)]:F1}, max {sorted.Last():F1}");
            sb.AppendLine("\n== counters (avg / max)");
            foreach (var kv in counters.OrderBy(k => k.Key))
                sb.AppendLine($"{kv.Key}: {kv.Value.Average():F1} / {kv.Value.Max():F1}");
            foreach (var kv in selfByThread)
            {
                sb.AppendLine($"\n== self time per frame, {kv.Key}");
                foreach (var m in kv.Value.OrderByDescending(x => x.Value).Take(30))
                    sb.AppendLine($"{m.Value / frames,8:F2} ms  {m.Key}");
            }
            File.WriteAllText("Temp/dev_profile.txt", sb.ToString());
        }
    }
}
