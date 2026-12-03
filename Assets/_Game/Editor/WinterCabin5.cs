using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Map 8 level 1 (asked 2026-12-03): "nhà gỗ tuyết 2" has 5 floors, 2 points each. The winter cabin is a stack of 3
    /// (ground floor, middle floor, top floor with the roof); this builds winter_cabin5_08 with the middle floor three
    /// times, so the hole eats it floor by floor (BuildingSlicer reads the Neon_warehouse_floor stack).
    /// </summary>
    static class WinterCabin5
    {
        const string Src = "Assets/Art/map08_thi_tran_mua_dong/Built/winter_cabin_08/winter_cabin_08.prefab";
        const string Dir = "Assets/Art/map08_thi_tran_mua_dong/Built/winter_cabin5_08";
        const string Dst = Dir + "/winter_cabin5_08.prefab";

        [MenuItem("Tools/Hole Dev/Map 8/Build 5-Floor Cabin")]
        static void Build()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Src);
            if (!src) { Debug.LogWarning("[Cabin5] no " + Src); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "winter_cabin5_08";
            var stack = go.transform.Find("Neon_warehouse_floor");
            var f1 = stack.Find("Floor1"); var f2 = stack.Find("Floor2");
            // One floor's height: how far the top floor's body sits above the middle one's.
            float step = f2.Find("body").localPosition.y - f1.Find("body").localPosition.y;
            // Floors 2 and 3: copies of the middle floor, each a floor higher; the top floor (with the roof) goes up two.
            for (int k = 1; k <= 2; k++)
            {
                var copy = Object.Instantiate(f1.gameObject, stack).transform;
                copy.name = "Floor" + (1 + k);
                copy.Find("body").localPosition += Vector3.up * step * k;
                copy.SetSiblingIndex(1 + k);
            }
            f2.name = "Floor4";
            foreach (Transform c in f2) c.localPosition += Vector3.up * step * 2;
            f2.SetAsLastSibling();
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/map08_thi_tran_mua_dong/Built", "winter_cabin5_08");
            PrefabUtility.SaveAsPrefabAsset(go, Dst);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Cabin5] {Dst}: 5 floors, floor step {step:F3}");
        }
    }
}
