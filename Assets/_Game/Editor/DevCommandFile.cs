using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Automation fallback when the MCP bridge is down: polls Temp/dev_cmd.txt and runs one command per line,
    /// then deletes the file and appends results to Temp/dev_cmd_log.txt.
    /// Commands: "play", "stop", "open Assets/.../Scene.unity", "menu Tools/Hole Dev/Capture Game" (any menu path).
    /// </summary>
    [InitializeOnLoad]
    static class DevCommandFile
    {
        const string CommandPath = "Temp/dev_cmd.txt";
        const string LogPath = "Temp/dev_cmd_log.txt";
        static double s_next;

        static DevCommandFile() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < s_next) return;
            s_next = EditorApplication.timeSinceStartup + 0.5;
            if (!File.Exists(CommandPath) || EditorApplication.isCompiling) return;
            string[] lines;
            try { lines = File.ReadAllLines(CommandPath); File.Delete(CommandPath); }
            catch (IOException) { return; }
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                string result;
                if (line == "play") { EditorApplication.isPlaying = true; result = "ok"; }
                else if (line == "stop") { EditorApplication.isPlaying = false; result = "ok"; }
                else if (line.StartsWith("open "))
                {
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(line.Substring(5), UnityEditor.SceneManagement.OpenSceneMode.Single);
                    result = "ok";
                }
                else if (line.StartsWith("menu ")) result = EditorApplication.ExecuteMenuItem(line.Substring(5)) ? "ok" : "menu not found";
                else result = "unknown command";
                File.AppendAllText(LogPath, $"{System.DateTime.Now:HH:mm:ss} {line} -> {result}\n");
            }
        }
    }
}
