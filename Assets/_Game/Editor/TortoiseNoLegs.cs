using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Map 5 (asked 2026-12-04): the tortoise without legs. Everything below Cut (share of the model's height) is pressed
    /// flat onto that height and the model is set back down on the ground, pulled in under the shell (PullIn), so the shell sits on the ground, the legs are
    /// gone and the underside stays closed. Works on tortoise_05_mesh.asset in place (the original is in git); run Build
    /// Model LODs after. Temp/dev_tortoise.txt can hold another Cut. Pictures: Temp/shots/tortoise_nolegs_*.png.
    /// </summary>
    static class TortoiseNoLegs
    {
        const string Dir = "Assets/Art/map05_vuon_thu/Built/tortoise_05";
        public static float Cut = .3f, PullIn = .6f;

        [MenuItem("Tools/Hole Dev/Map 5/Tortoise No Legs")]
        static void Run()
        {
            if (File.Exists("Temp/dev_tortoise.txt")) Cut = float.Parse(File.ReadAllText("Temp/dev_tortoise.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{Dir}/tortoise_05_mesh.asset");
            var v = mesh.vertices; var n = mesh.normals;
            float min = v.Min(p => p.y), max = v.Max(p => p.y);
            float cut = Mathf.Lerp(min, max, Cut);
            // The pressed feet would show as flat pads round the shell: pulled in under it, towards the middle.
            var mid = new Vector3((v.Min(p => p.x) + v.Max(p => p.x)) * .5f, 0f, (v.Min(p => p.z) + v.Max(p => p.z)) * .5f);
            int moved = 0;
            for (int i = 0; i < v.Length; i++)
            {
                if (v[i].y < cut) { v[i] = new Vector3(mid.x + (v[i].x - mid.x) * PullIn, cut, mid.z + (v[i].z - mid.z) * PullIn); if (n.Length == v.Length) n[i] = Vector3.down; moved++; }
                v[i].y -= cut;
            }
            mesh.vertices = v;
            if (n.Length == v.Length) mesh.normals = n;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/tortoise_05.prefab");
            Directory.CreateDirectory("Temp/shots");
            foreach (var yaw in new[] { 0f, 90f, 180f }) PrefabBoundsDump.ShotPrefab(prefab, yaw, $"Temp/shots/tortoise_nolegs_{yaw:0}.png");
            Debug.Log($"[Tortoise] cut at {Cut:P0} of {max - min:F3} high: {moved} of {v.Length} points pressed flat");
        }
    }
}
