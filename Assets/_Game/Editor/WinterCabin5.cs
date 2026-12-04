using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Buildings with another number of floors, made from a model built as a stack of 3 (ground floor, middle floor, top
    /// floor with the roof; BuildingSlicer eats them floor by floor from the Neon_warehouse_floor stack):
    ///   - Map 8 level 1 (2026-12-03): "nhà gỗ tuyết 2" has 5 floors, 2 points each: winter_cabin5_08;
    ///   - Map 5 level 1 (2026-12-03): "nhà trú động vật" has 2 floors, 5 points each: animal_shelter2_05.
    /// The points are the layout's (item points), the floors share them evenly.
    /// </summary>
    static class WinterCabin5
    {
        [MenuItem("Tools/Hole Dev/Map 8/Build 5-Floor Cabin")]
        static void Cabin5() => Build("Assets/Art/map08_thi_tran_mua_dong/Built", "winter_cabin_08", "winter_cabin5_08", 5);

        /// <summary>Map 8 (2026-12-04): "nhà gỗ tuyết 2" is one floor (eaten whole, 14 points).</summary>
        [MenuItem("Tools/Hole Dev/Map 8/Build 1-Floor Cabin")]
        static void Cabin1() => Build("Assets/Art/map08_thi_tran_mua_dong/Built", "winter_cabin_08", "winter_cabin1_08", 1);

        [MenuItem("Tools/Hole Dev/Map 5/Build 2-Floor Shelter")]
        static void Shelter2() => Build("Assets/Art/map05_vuon_thu/Built", "animal_shelter_05", "animal_shelter2_05", 2);

        static void Build(string built, string srcName, string dstName, int floors)
        {
            var srcPath = $"{built}/{srcName}/{srcName}.prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
            if (!src) { Debug.LogWarning("[Floors] no " + srcPath); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = dstName;
            var stack = go.transform.Find("Neon_warehouse_floor");
            var f1 = stack.Find("Floor1"); var top = stack.Find("Floor2");
            // One floor's height: how far the top floor's body sits above the middle one's.
            float step = top.Find("body").localPosition.y - f1.Find("body").localPosition.y;
            if (floors == 1)
            {
                // The ground floor with the roof straight on it (where the next floor would start); no stack of two
                // or more, so BuildingSlicer leaves it whole.
                var roof = top.Find("roof");
                float roofY = f1.Find("body").localPosition.y;
                roof.SetParent(stack.Find("Floor0"), false);
                roof.localPosition = new Vector3(roof.localPosition.x, roofY, roof.localPosition.z);
                Object.DestroyImmediate(f1.gameObject); Object.DestroyImmediate(top.gameObject);
            }
            else Stack(stack, f1, top, step, floors);
            var dir = $"{built}/{dstName}";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(built, dstName);
            PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{dstName}.prefab");
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Floors] {dir}/{dstName}.prefab: {floors} floors, floor step {step:F3}");
        }

        static void Stack(Transform stack, Transform f1, Transform top, float step, int floors)
        {
            int middles = floors - 2;                       // floors between the ground floor and the top one
            for (int k = 1; k < middles; k++)
            {
                var copy = Object.Instantiate(f1.gameObject, stack).transform;
                copy.name = "Floor" + (1 + k);
                copy.Find("body").localPosition += Vector3.up * step * k;
                copy.SetSiblingIndex(1 + k);
            }
            if (middles == 0) Object.DestroyImmediate(f1.gameObject);
            top.name = "Floor" + (floors - 1);
            foreach (Transform c in top) c.localPosition += Vector3.up * step * (middles - 1);
            top.SetAsLastSibling();
        }
    }
}
