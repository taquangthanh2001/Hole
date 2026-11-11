using System.Linq;
using System.Text;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Level design rule of the generated levels: a hole of size k swallows item level k. On a map whose objects carry an
    /// ItemLevelTag, the hole sizes follow the item levels instead of the usual formula: size k is a little bigger than the
    /// largest level-k object, and eating a share of the level-k objects grows the hole to size k+1. Other maps keep
    /// Hole's own formula.
    /// </summary>
    public static class LevelGrowth
    {
        /// <summary>How much wider than the largest level-k object a size-k hole is.</summary>
        public static float Margin = 1.15f;
        /// <summary>
        /// The hole is a plain gap in the ground (nothing pulls things in): a size-k opening must be wide enough for
        /// every object of level 1..k to drop through lying flat, so its diameter is at least their footprint diagonal
        /// times this.
        /// </summary>
        public static float FitMargin = 1.06f;
        /// <summary>Each size bigger than the one before by at least this much.</summary>
        public static float MinStep = 1.05f;
        /// <summary>Share of the level-k objects (by growth points) to eat for the next size...</summary>
        public static float GrowShare = .2f;
        /// <summary>...but never more than this many of them.</summary>
        public static int GrowMaxItems = 20;

        public static bool Active => Hole.LevelRadii != null;

        public static void Apply(MapRuntime map)
        {
            Clear();
            if (map == null) return;
            // Edge wall pieces are level 1 food but long: they must not make the size-1 hole wider.
            var tagged = map.Edibles.Where(e => e && !e.name.StartsWith("wall_")).Select(e => (e, tag: e.GetComponent<ItemLevelTag>())).Where(x => x.tag).ToList();
            if (tagged.Count == 0) return;
            var levels = tagged.GroupBy(x => x.tag.Level).OrderBy(g => g.Key).ToList();
            int count = levels.Count;
            var radii = new float[count + 1];
            var xp = new int[count + 2];
            float lastCapacity = 0f, maxFit = 0f;
            var log = new StringBuilder("[LevelGrowth] size: capacity / radius / xp\n");
            for (int k = 0; k < count; k++)
            {
                var group = levels[k];
                // The hole's grab compares SwallowSize with its capacity (Hole.GrabEdibles), so size it on what the game measures.
                float need = group.Max(x => x.e.SwallowSize);
                float capacity = Mathf.Max(need * Margin, lastCapacity * MinStep);
                lastCapacity = capacity;
                maxFit = Mathf.Max(maxFit, group.Max(x => x.e.FitSize));
                radii[k + 1] = Mathf.Max(capacity / (2f * 0.95f), maxFit * FitMargin * 0.5f, radii[k] * MinStep);
                // Growth to the next size: a share of this level's points, capped at a number of its objects.
                int total = group.Sum(x => x.e.Points);
                float average = total / (float)group.Count();
                int step = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(total * GrowShare, average * GrowMaxItems)));
                xp[k + 2] = xp[k + 1] + step;
                var sizes = group.Select(x => x.e.SwallowSize).OrderBy(s => s).ToList();
                var largest = group.OrderByDescending(x => x.e.SwallowSize).First().e;
                log.AppendLine($"  {k + 1} (item level {group.Key}): {capacity:F2} m / {radii[k + 1]:F2} m (fit {maxFit:F2} m) / next size after {step} xp; objects measure {sizes[0]:F2}..{sizes[sizes.Count / 2]:F2}..{sizes[sizes.Count - 1]:F2} m (largest {largest.name}, bounds {largest.WorldBounds().size:F1})");
            }
            // No size past the last item level.
            xp[count + 1] = int.MaxValue;
            radii[0] = radii[1];
            Hole.LevelRadii = radii;
            Hole.LevelXp = xp;
            Debug.Log(log.ToString());
        }

        public static void Clear()
        {
            Hole.LevelRadii = null;
            Hole.LevelXp = null;
        }
    }
}
