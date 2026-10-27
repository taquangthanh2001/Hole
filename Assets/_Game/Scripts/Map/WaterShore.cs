using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Gives the Hole/Water shader its shoreline: a small distance-to-land texture built from the map's ground
    /// grid at load time (no depth texture needed). The shader draws shallow colour, a foam rim and waves
    /// rolling in from it.
    /// </summary>
    public static class WaterShore
    {
        /// <summary>Metres from land at which the water counts as fully deep.</summary>
        public const float Range = 12f;
        const int Padding = 16;

        static readonly int s_tex = Shader.PropertyToID("_ShoreTex");
        static readonly int s_rect = Shader.PropertyToID("_ShoreRect");
        static readonly int s_enabled = Shader.PropertyToID("_ShoreEnabled");
        static Texture2D s_texture;

        public static void Apply(MapRuntime map)
        {
            Clear();
            if (map == null || map.LandCells == null) return;

            int lw = map.LandWidth, lh = map.LandHeight;
            int w = lw + Padding * 2, h = lh + Padding * 2;
            float cell = MapRuntime.LandCellSize;
            const float Far = 1e6f;

            // Two-pass chamfer distance (in cells) from every water cell to the nearest land cell.
            var dist = new float[w * h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int gx = x - Padding, gz = z - Padding;
                    bool land = gx >= 0 && gz >= 0 && gx < lw && gz < lh && map.LandCells[gz * lw + gx];
                    dist[z * w + x] = land ? 0f : Far;
                }
            const float D = 1f, Diag = 1.4142f;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    float v = dist[i];
                    if (x > 0) v = Mathf.Min(v, dist[i - 1] + D);
                    if (z > 0)
                    {
                        v = Mathf.Min(v, dist[i - w] + D);
                        if (x > 0) v = Mathf.Min(v, dist[i - w - 1] + Diag);
                        if (x < w - 1) v = Mathf.Min(v, dist[i - w + 1] + Diag);
                    }
                    dist[i] = v;
                }
            for (int z = h - 1; z >= 0; z--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = z * w + x;
                    float v = dist[i];
                    if (x < w - 1) v = Mathf.Min(v, dist[i + 1] + D);
                    if (z < h - 1)
                    {
                        v = Mathf.Min(v, dist[i + w] + D);
                        if (x < w - 1) v = Mathf.Min(v, dist[i + w + 1] + Diag);
                        if (x > 0) v = Mathf.Min(v, dist[i + w - 1] + Diag);
                    }
                    dist[i] = v;
                }

            var format = SystemInfo.SupportsTextureFormat(TextureFormat.R8) ? TextureFormat.R8 : TextureFormat.RGBA32;
            s_texture = new Texture2D(w, h, format, false, true) { name = "ShoreDistance", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                // Land cells sit half a cell inside the coast: shift so the value reaches 0 at the cell edge.
                float metres = Mathf.Max(0f, dist[i] - 0.5f) * cell;
                byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(metres / Range) * 255f);
                px[i] = new Color32(b, b, b, 255);
            }
            s_texture.SetPixels32(px);
            s_texture.Apply(false, true);

            var min = map.LandMin - new Vector2(Padding * cell, Padding * cell);
            Shader.SetGlobalTexture(s_tex, s_texture);
            Shader.SetGlobalVector(s_rect, new Vector4(min.x, min.y, 1f / (w * cell), 1f / (h * cell)));
            Shader.SetGlobalFloat(s_enabled, 1f);
        }

        public static void Clear()
        {
            Shader.SetGlobalFloat(s_enabled, 0f);
            if (s_texture) Object.Destroy(s_texture);
            s_texture = null;
        }
    }
}
