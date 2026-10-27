using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Auto-rig for the unrigged Neon Toytown figures (boy, police officer). The chibi body is split by position
    /// into 7 bones - hips, spine, head, two arms, two legs - with short blends at the joints, and saved as a
    /// skinned prefab Assets/Art/NeonToytown/Rigged/&lt;name&gt;.prefab driven by ToyRig (procedural walk, run,
    /// idle, wave, fall). Proportions measured on the models (height ~1.2, facing +Z):
    /// head above 58% of the height, legs below 30% split at x = 0, arms outside the torso between 28% and 58%.
    /// </summary>
    public static class NeonAutoRig
    {
        static readonly string[] Characters = { "boy", "police_officer" };

        /// <summary>Torso half-widths read off the front silhouettes: the officer's hands touch the body in that view, so the gap search fails there.</summary>
        static readonly System.Collections.Generic.Dictionary<string, float> TorsoHalfOverride = new System.Collections.Generic.Dictionary<string, float>
        {
            { "boy", 0.19f }, { "police_officer", 0.215f },
        };
        const string OutDir = NeonImportSettings.Root + "/Rigged";

        const float NeckY = 0.58f, HipY = 0.30f, ArmLowY = 0.26f;
        const float Blend = 0.035f;   // joint blend width, fraction of height

        enum Bone { Hips, Spine, Head, ArmL, ArmR, LegL, LegR }

        [MenuItem("Tools/Hole Game/Model Test/Rig Neon Characters")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder(NeonImportSettings.Root, "Rigged");
            foreach (var name in Characters) Rig(name);
            AssetDatabase.SaveAssets();
        }

        public static string PrefabPath(string name) => $"{OutDir}/{name}.prefab";

        static void Rig(string name)
        {
            var src = AssetDatabase.LoadAssetAtPath<Mesh>($"{NeonImportSettings.Root}/Optimized/{name}.asset");
            if (!src) { Debug.LogError($"[Rig] run Optimize Neon Meshes first ({name})"); return; }
            var mesh = Object.Instantiate(src);
            mesh.name = name + "_rigged";
            var verts = mesh.vertices;
            var b = mesh.bounds;
            float h = b.size.y, y0 = b.min.y;

            // Torso half-width per height: the widest |x| of vertices near the body centre line, measured in bands.
            // Measured on the full-detail mesh: the low-poly one is too sparse to see the body / hand gap.
            var full = AssetDatabase.LoadAllAssetsAtPath($"{NeonImportSettings.Root}/Characters/{name}/{name}.fbx").OfType<Mesh>().FirstOrDefault();
            float torsoHalf = TorsoHalfOverride.TryGetValue(name, out var th) ? th : TorsoHalfWidth(full ? full.vertices : verts, y0, h);
            // Shoulders: top of the arm vertices, at the torso edge.
            float shoulderY = y0 + h * (NeckY - 0.04f);
            var armVerts = verts.Where(v => IsArm(v, y0, h, torsoHalf)).ToArray();
            if (armVerts.Length > 0) shoulderY = Mathf.Min(shoulderY, armVerts.Max(v => v.y) - h * 0.03f);

            var pos = new Vector3[7];
            pos[(int)Bone.Hips] = new Vector3(0f, y0 + h * HipY, 0f);
            pos[(int)Bone.Spine] = new Vector3(0f, y0 + h * 0.42f, 0f);
            pos[(int)Bone.Head] = new Vector3(0f, y0 + h * NeckY, 0f);
            pos[(int)Bone.ArmL] = new Vector3(-torsoHalf, shoulderY, 0f);
            pos[(int)Bone.ArmR] = new Vector3(torsoHalf, shoulderY, 0f);
            pos[(int)Bone.LegL] = new Vector3(-torsoHalf * 0.45f, y0 + h * HipY, 0f);
            pos[(int)Bone.LegR] = new Vector3(torsoHalf * 0.45f, y0 + h * HipY, 0f);

            var weights = new BoneWeight[verts.Length];
            for (int i = 0; i < verts.Length; i++) weights[i] = Weigh(verts[i], y0, h, torsoHalf);
            mesh.boneWeights = weights;

            // Hierarchy: root > Hips > (Spine > (Head, ArmL, ArmR)), LegL, LegR. Bones keep identity rotation.
            var root = new GameObject(name);
            var bones = new Transform[7];
            Transform Make(Bone bone, Transform parent)
            {
                var t = new GameObject(bone.ToString()).transform;
                t.SetParent(parent, false);
                t.position = pos[(int)bone];
                bones[(int)bone] = t;
                return t;
            }
            var hips = Make(Bone.Hips, root.transform);
            var spine = Make(Bone.Spine, hips);
            Make(Bone.Head, spine);
            Make(Bone.ArmL, spine);
            Make(Bone.ArmR, spine);
            Make(Bone.LegL, hips);
            Make(Bone.LegR, hips);
            mesh.bindposes = bones.Select(t => t.worldToLocalMatrix * root.transform.localToWorldMatrix).ToArray();
            mesh.RecalculateBounds();

            string meshPath = $"{OutDir}/{name}_rigged.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var smr = root.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = bones;
            smr.rootBone = hips;
            smr.quality = SkinQuality.Bone2;
            smr.updateWhenOffscreen = false;
            smr.localBounds = new Bounds(mesh.bounds.center - hips.localPosition, mesh.bounds.size * 1.6f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{NeonImportSettings.Root}/Materials/{name}.mat");
            if (mat) smr.sharedMaterial = mat;

            var rig = root.AddComponent<ToyRig>();
            rig.Hips = hips; rig.Spine = spine; rig.Head = bones[(int)Bone.Head];
            rig.ArmL = bones[(int)Bone.ArmL]; rig.ArmR = bones[(int)Bone.ArmR];
            rig.LegL = bones[(int)Bone.LegL]; rig.LegR = bones[(int)Bone.LegR];
            rig.Height = h;
            // Hang T-pose arms down to ~25 degrees off the body; arms already down barely move.
            rig.ArmLRest = RestFor(armVerts.Where(v => v.x < 0).ToArray(), pos[(int)Bone.ArmL], -1f);
            rig.ArmRRest = RestFor(armVerts.Where(v => v.x > 0).ToArray(), pos[(int)Bone.ArmR], 1f);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
            Object.DestroyImmediate(root);
            Debug.Log($"[Rig] {name}: {verts.Length} verts, torso half {torsoHalf:F2}, shoulder y {shoulderY:F2}, arm verts {armVerts.Length}");
        }

        static float TorsoHalfWidth(Vector3[] verts, float y0, float h)
        {
            // Just above the legs the body is torso, maybe with hands hanging next to it: take |x| outwards from
            // the centre line until the first gap (the space between body and hand).
            var band = verts.Where(v => v.y > y0 + h * 0.31f && v.y < y0 + h * 0.37f).Select(v => Mathf.Abs(v.x)).OrderBy(x => x).ToArray();
            if (band.Length == 0) return 0.2f;
            float edge = band[0];
            foreach (var x in band)
            {
                if (x - edge > 0.035f) break;
                edge = x;
            }
            return Mathf.Max(0.12f, edge);
        }

        static bool IsArm(Vector3 v, float y0, float h, float torsoHalf) =>
            v.y > y0 + h * ArmLowY && v.y < y0 + h * NeckY && Mathf.Abs(v.x) > torsoHalf;

        static Quaternion RestFor(Vector3[] arm, Vector3 shoulder, float side)
        {
            if (arm.Length == 0) return Quaternion.identity;
            var dir = arm.Aggregate(Vector3.zero, (a, v) => a + v) / arm.Length - shoulder;
            dir.z = 0f;
            if (dir.sqrMagnitude < 1e-6f) return Quaternion.identity;
            var target = new Vector3(side * Mathf.Sin(25f * Mathf.Deg2Rad), -Mathf.Cos(25f * Mathf.Deg2Rad), 0f);
            return Quaternion.FromToRotation(dir.normalized, target);
        }

        static BoneWeight Weigh(Vector3 v, float y0, float h, float torsoHalf)
        {
            float y = (v.y - y0) / h;
            float bw = Blend;
            // Arms outside the torso (checked first: hanging hands reach down to hip height).
            var arm = v.x < 0f ? Bone.ArmL : Bone.ArmR;
            float ax = Mathf.Abs(v.x) - torsoHalf;
            float armW = y > ArmLowY && y < NeckY ? Mathf.InverseLerp(-0.01f * h, 0.03f * h, ax) : 0f;
            if (armW > 0f) return Two(arm, Bone.Spine, armW);
            // Head over the neck.
            if (y > NeckY + bw) return One(Bone.Head);
            // Legs under the hips, split left / right.
            var leg = v.x < 0f ? Bone.LegL : Bone.LegR;
            if (y < HipY - bw) return One(leg);
            if (y < HipY + bw) return Two(leg, Bone.Hips, Mathf.InverseLerp(HipY + bw, HipY - bw, y));
            // Neck blend.
            float headW = y > NeckY - bw ? Mathf.InverseLerp(NeckY - bw, NeckY + bw, y) : 0f;
            if (headW > 0f) return Two(Bone.Head, Bone.Spine, headW);
            return One(Bone.Spine);
        }

        static BoneWeight One(Bone b) => new BoneWeight { boneIndex0 = (int)b, weight0 = 1f };

        static BoneWeight Two(Bone a, Bone b, float wa)
        {
            wa = Mathf.Clamp01(wa);
            return new BoneWeight { boneIndex0 = (int)a, weight0 = wa, boneIndex1 = (int)b, weight1 = 1f - wa };
        }

        /// <summary>Writes the optimized character vertices to Temp/rig_&lt;name&gt;.csv and the full mesh to rig_&lt;name&gt;_full.csv.</summary>
        [MenuItem("Tools/Hole Game/Model Test/Dump Neon Character Vertices")]
        static void DumpVertices()
        {
            foreach (var name in Characters)
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{NeonImportSettings.Root}/Optimized/{name}.asset");
                if (!mesh) { Debug.LogError("[Rig] missing optimized mesh " + name); continue; }
                var sb = new StringBuilder();
                foreach (var v in mesh.vertices) sb.AppendLine(Csv(v));
                File.WriteAllText($"Temp/rig_{name}.csv", sb.ToString());
                // Full-detail mesh with triangles, to draw filled silhouettes.
                var full = AssetDatabase.LoadAllAssetsAtPath($"{NeonImportSettings.Root}/Characters/{name}/{name}.fbx").OfType<Mesh>().First();
                sb.Clear();
                foreach (var v in full.vertices) sb.AppendLine("v," + Csv(v));
                var t = full.triangles;
                for (int i = 0; i < t.Length; i += 3) sb.AppendLine($"f,{t[i]},{t[i + 1]},{t[i + 2]}");
                File.WriteAllText($"Temp/rig_{name}_full.csv", sb.ToString());
            }
        }

        static string Csv(Vector3 v) => System.FormattableString.Invariant($"{v.x:F4},{v.y:F4},{v.z:F4}");
    }
}
