using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>Goal icon of every item model on the open map, to Temp/icons/<model>.png (Temp/icon_yaw.txt: front yaw to try).</summary>
    public static class DevIconDump
    {
        [MenuItem("Tools/Hole Dev/Dump Goal Icons")]
        static void Dump()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.DebugHoles.Map == null) return;
            if (File.Exists("Temp/icon_yaw.txt")) IconRenderer.FrontYaw = float.Parse(File.ReadAllText("Temp/icon_yaw.txt").Trim());
            Directory.CreateDirectory("Temp/icons");
            foreach (var e in gm.DebugHoles.Map.Edibles.Where(x => x && x.GetComponent<ItemLevelTag>() && !x.name.StartsWith("wall_"))
                         .GroupBy(x => x.name).Select(g => g.First()))
            {
                var sprite = IconRenderer.For(e);
                if (!sprite) continue;
                var r = sprite.textureRect;
                var tex = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false);
                tex.SetPixels(sprite.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height));
                tex.Apply();
                File.WriteAllBytes($"Temp/icons/{e.name}_{IconRenderer.FrontYaw:0}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }
    }
}
