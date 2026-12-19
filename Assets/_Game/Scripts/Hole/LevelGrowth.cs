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
        /// <summary>Growth points for each size from LateFromSize up are multiplied by this (tester feedback 2026-11-17).</summary>
        public static float LateXpScale = 2f;
        public static int LateFromSize = 5;

        /// <summary>
        /// Sizes past the last item level: nothing new to eat, but the hole keeps growing (and the size bar keeps
        /// filling) by ExtraStep wider a size. The first costs what the last item level's size did, each next one
        /// ExtraCost times more: at the top level the whole map is food, at a flat cost it grew 15 sizes in 45 s.
        /// </summary>
        public static int ExtraSizes = 15;
        public static float ExtraStep = 1.05f, ExtraCost = 1.3f;

        /// <summary>Total points to reach size 1, 2, 3... (LevelDef.GrowthPoints); null: computed from the item levels.</summary>
        public static int[] FixedXp;
        /// <summary>Hole width (metres across the opening) for size 1, 2, 3... (LevelDef.HoleSizes); null: computed.</summary>
        public static float[] FixedWidths;
        /// <summary>
        /// Hole widths set by hand: a size eats its item levels whatever their footprint (Hole.CanSwallow), so a model made
        /// bigger on one map (2026-12-19, user: "size hố không đổi") is still eaten by a hole of the old width.
        /// </summary>
        public static bool WidthsByHand => FixedWidths != null && FixedWidths.Length > 0;

        public static bool Active => Hole.LevelRadii != null;

        public static void Apply(MapRuntime map)
        {
            Clear();
            if (map == null) return;
            // Edge wall pieces are level 1 food but long: they must not make the size-1 hole wider.
            // Parts that drop off a ride (cabins, carousel horses) are small but at the ride's level: they would cap the
            // sizes below the ride (CapBelowBiggerItems) far under what those sizes have to eat.
            var tagged = map.Edibles.Where(e => e && !e.name.StartsWith("wall_") && !e.DropsOff).Select(e => (e, tag: e.GetComponent<ItemLevelTag>())).Where(x => x.tag).ToList();
            if (tagged.Count == 0) return;
            // Item levels are hole sizes and may skip numbers (v3 Excel: 1, 2, 3, 4, 6, 8, 10, 15): the hole still grows
            // one size at a time, a size with no new items being a step between the item levels around it.
            var levels = tagged.GroupBy(x => Mathf.Max(1, x.tag.Level)).OrderBy(g => g.Key).ToList();
            int count = levels[levels.Count - 1].Key;
            int top = count + ExtraSizes;
            var radii = new float[top + 1];
            var xp = new int[top + 2];
            var needR = new float[count + 1];   // smallest radius that still swallows every object of each item level
            float lastCapacity = 0f, maxFit = 0f;
            int lastLevel = 0, lastStep = 0;
            var log = new StringBuilder("[LevelGrowth] size: capacity / radius / xp\n");
            foreach (var group in levels)
            {
                int k = group.Key;
                // The hole's grab compares SwallowSize with its capacity (Hole.GrabEdibles), so size it on what the game measures.
                float need = group.Max(x => x.e.SwallowSize);
                float capacity = Mathf.Max(need * Margin, lastCapacity * MinStep);
                lastCapacity = capacity;
                maxFit = Mathf.Max(maxFit, group.Max(x => x.e.FitSize));
                // One MinStep over the previous item level, not one per skipped size: compounding it over a gap
                // (10 -> 15 is five sizes, x1.28) made the size-15 hole far wider than the level-15 object.
                radii[k] = Mathf.Max(capacity / (2f * 0.95f), maxFit * FitMargin * 0.5f, radii[lastLevel] * MinStep);
                // Sizes between the previous item level and this one: radius in even ratios, the previous level's growth
                // points shared out evenly, so reaching this size costs what it would with no gap.
                for (int g = lastLevel + 1; g < k; g++)
                {
                    float t = (g - lastLevel) / (float)(k - lastLevel);
                    radii[g] = lastLevel > 0 ? radii[lastLevel] * Mathf.Pow(radii[k] / radii[lastLevel], t) : radii[k];
                    log.AppendLine($"  {g} (no new item): {radii[g] * 2f * 0.95f:F2} m / {radii[g]:F2} m");
                }
                if (lastLevel > 0)
                    for (int g = lastLevel + 1; g <= k; g++)
                        xp[g] = xp[lastLevel] + Mathf.Max(g - lastLevel, Mathf.RoundToInt(lastStep * (g - lastLevel) / (float)(k - lastLevel)));
                // Growth to the next size: a share of this level's points, capped at a number of its objects.
                int total = group.Sum(x => x.e.Points);
                float average = total / (float)group.Count();
                int step = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(total * GrowShare, average * GrowMaxItems)));
                xp[k + 1] = xp[k] + step;
                var sizes = group.Select(x => x.e.SwallowSize).OrderBy(s => s).ToList();
                var largest = group.OrderByDescending(x => x.e.SwallowSize).First().e;
                log.AppendLine($"  {k} (item level {group.Key}): {capacity:F2} m / {radii[k]:F2} m (fit {maxFit:F2} m) / next size after {step} xp; objects measure {sizes[0]:F2}..{sizes[sizes.Count / 2]:F2}..{sizes[sizes.Count - 1]:F2} m (largest {largest.name}, bounds {largest.WorldBounds().size:F1})");
                needR[k] = Mathf.Max(need * Margin / (2f * 0.95f), maxFit * FitMargin * 0.5f);
                lastLevel = k; lastStep = step;
            }
            CapBelowBiggerItems(tagged.Select(x => (Mathf.Max(1, x.tag.Level), x.e)).ToList(), levels.Select(g => g.Key).ToList(), radii, needR, log);
            for (int g = count + 1; g <= top; g++)
            {
                radii[g] = radii[g - 1] * ExtraStep;
                xp[g + 1] = xp[g] + Mathf.RoundToInt(lastStep * Mathf.Pow(ExtraCost, g - count - 1));
                log.AppendLine($"  {g} (past the last item level): {radii[g] * 2f * 0.95f:F2} m / {radii[g]:F2} m / next size after {xp[g + 1] - xp[g]} xp");
            }
            // From size LateFromSize on, every size costs LateXpScale times more: by then the lower levels' leftovers
            // are worth several times the points to reach the top item level, so testers grew too fast from size 5.
            int prev = xp[1], built = xp[1];
            for (int g = 2; g <= top + 1; g++)
            {
                int delta = xp[g] - prev;
                prev = xp[g];
                built += g - 1 >= LateFromSize ? Mathf.RoundToInt(delta * LateXpScale) : delta;
                xp[g] = built;
            }
            log.AppendLine($"  sizes {LateFromSize}+ cost x{LateXpScale}: size {LateFromSize} -> {count} takes {xp[count] - xp[LateFromSize]} xp");
            // Nothing past the top size.
            xp[top + 1] = int.MaxValue;
            // A fixed growth table (LevelDef.GrowthPoints) replaces the points above; the sizes stay as measured.
            if (FixedXp != null && FixedXp.Length > 0)
            {
                for (int g = 1; g < xp.Length; g++) xp[g] = g <= FixedXp.Length && g <= top ? FixedXp[g - 1] : int.MaxValue;
                log.AppendLine($"  fixed growth table: {string.Join(", ", FixedXp)} (top size {Mathf.Min(FixedXp.Length, top)})");
            }
            // Widths set by hand (LevelDef.HoleSizes) replace the computed ones; sizes past the list keep growing from the last.
            if (FixedWidths != null && FixedWidths.Length > 0)
            {
                var computed = (float[])radii.Clone();
                for (int g = 1; g <= top; g++)
                    radii[g] = g <= FixedWidths.Length ? FixedWidths[g - 1] * 0.5f : radii[g - 1] * Mathf.Max(ExtraStep, computed[g] / Mathf.Max(0.01f, computed[g - 1]));
                log.AppendLine($"  hole widths set by hand: {string.Join(", ", FixedWidths.Select(w => w.ToString("F2")))}");
                // Objects wider than their size's hole: eaten all the same (WidthsByHand), they go past the rim. Listed.
                foreach (var group in levels)
                {
                    var widest = group.OrderByDescending(x => x.e.FitSize).First().e;
                    if (widest.FitSize > radii[group.Key] * 2f * Hole.FitSlack)
                        log.AppendLine($"  size {group.Key} is {radii[group.Key] * 2f:F2} m across, narrower than its own {widest.name} ({widest.FitSize:F2} m corner to corner): eaten by level");
                }
            }
            radii[0] = radii[1];
            Hole.LevelRadii = radii;
            Hole.LevelXp = xp;
            Debug.Log(log.ToString());
        }

        /// <summary>A hole is never wider than this share of the footprint diagonal of any object it may not eat yet.</summary>
        public static float CapShare = 0.95f;

        /// <summary>
        /// Asked 2026-11-30: an object of a higher item level than the hole must never look smaller than the hole
        /// (the player sees it fit but cannot eat it). Each size's radius is capped so no higher-level object fits
        /// inside the hole (CapShare of its footprint diagonal, the measure the hole uses to swallow), sizes with no new item grow evenly up to that cap, and an item-level
        /// size keeps at least the radius that swallows its own objects. Where both cannot hold, the log says so.
        /// </summary>
        static void CapBelowBiggerItems(System.Collections.Generic.List<(int level, Edible e)> items, System.Collections.Generic.List<int> itemLevels,
            float[] radii, float[] needR, StringBuilder log)
        {
            int count = itemLevels[itemLevels.Count - 1];
            // Footprint diagonal of every object, by level: an object fits inside the hole when this is under its width.
            var side = items.Select(x => (x.level, s: x.e.FitSize)).ToList();
            float Cap(int g)
            {
                float m = float.PositiveInfinity;
                foreach (var (l, s) in side) if (l > g && s < m) m = s;
                return float.IsPositiveInfinity(m) ? float.PositiveInfinity : m * CapShare * 0.5f;
            }
            var before = (float[])radii.Clone();
            int last = 0;
            for (int k = 1; k <= count; k++)
            {
                if (!itemLevels.Contains(k)) continue;
                // Sizes between the previous item level and this one: even ratios from the last size up to this level's cap.
                for (int g = last + 1; g < k; g++)
                {
                    float r0 = last > 0 ? radii[last] : needR[k];
                    float top = Mathf.Max(r0, Mathf.Min(before[k], Cap(g)));
                    radii[g] = Mathf.Max(radii[g - 1], r0 * Mathf.Pow(top / r0, (g - last) / (float)(k - last)));
                }
                float cap = Cap(k);
                radii[k] = Mathf.Max(radii[k - 1], Mathf.Max(needR[k], Mathf.Min(radii[k], cap)));
                if (radii[k] > cap + 0.001f) log.AppendLine($"  CONFLICT size {k}: needs {needR[k] * 2f:F2} m to swallow its own objects, a bigger-level object is only {cap * 2f / CapShare:F2} m across");
                last = k;
            }
            for (int g = 1; g <= count; g++)
                if (Mathf.Abs(radii[g] - before[g]) > 0.005f) log.AppendLine($"  size {g}: radius {before[g]:F2} -> {radii[g]:F2} m (cap {Cap(g):F2} m)");
        }

        public static void Clear()
        {
            Hole.LevelRadii = null;
            Hole.LevelXp = null;
        }
    }
}
