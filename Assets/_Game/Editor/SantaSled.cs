using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Map 8 (asked 2026-12-04): the wooden sled with Santa sitting on it, santa_sled_08 (the sled's size and front: +x).
    /// Santa is the map's own santa_claus_08, made small and set down into the sled so he reads as sitting. Pictures of it
    /// from both sides go to Temp/shots/santa_sled_*.png.
    /// </summary>
    static class SantaSled
    {
        const string Built = "Assets/Art/map08_thi_tran_mua_dong/Built";
        /// <summary>Santa's size against the sled's length, his turn (so he looks along +x) and how deep he sits.</summary>
        public static float SantaScale = .5f, SantaYaw = 90f, SinkInto = .18f, Back = -.08f;

        [MenuItem("Tools/Hole Dev/Map 8/Build Santa Sled")]
        static void Build()
        {
            var sled = AssetDatabase.LoadAssetAtPath<GameObject>($"{Built}/wooden_sled_08/wooden_sled_08.prefab");
            var santa = AssetDatabase.LoadAssetAtPath<GameObject>($"{Built}/santa_claus_08/santa_claus_08.prefab");
            if (!sled || !santa) { Debug.LogWarning("[SantaSled] sled or Santa missing"); return; }
            var root = new GameObject("santa_sled_08");
            var s = (GameObject)PrefabUtility.InstantiatePrefab(sled); PrefabUtility.UnpackPrefabInstance(s, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            s.transform.SetParent(root.transform, false);
            float top = Top(s);
            var p = (GameObject)PrefabUtility.InstantiatePrefab(santa); PrefabUtility.UnpackPrefabInstance(p, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            p.transform.SetParent(root.transform, false);
            p.transform.localScale = Vector3.one * SantaScale;
            p.transform.localRotation = Quaternion.Euler(0f, SantaYaw, 0f);
            p.transform.localPosition = new Vector3(Back, top - SinkInto, 0f);
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var dir = $"{Built}/santa_sled_08";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Built, "santa_sled_08");
            var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/santa_sled_08.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Temp/shots");
            foreach (var yaw in new[] { 0f, 90f, 180f }) PrefabBoundsDump.ShotPrefab(saved, yaw, $"Temp/shots/santa_sled_{yaw:0}.png");
            Debug.Log("[SantaSled] " + dir);
        }

        static float Top(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.max.y;
        }
    }
}
