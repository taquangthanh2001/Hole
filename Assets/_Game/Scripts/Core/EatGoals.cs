using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HoleGame
{
    /// <summary>What an eat goal counts (original game: "eat 60 City_Apartments_Red", one tag shared by many prefabs).</summary>
    public enum EatKind { People, Cars, Trees, Plants, Buildings, Lamps, Benches, Bins, Cones }

    public class EatGoal
    {
        public EatKind Kind;
        /// <summary>Set for a goal from the level Excel: one model ("seashell_02"); Kind is unused then.</summary>
        public string Model;
        public int Target;
        public int Count;
        public Sprite Icon;
        public bool Done => Count >= Target;
        public string Label => Model != null ? EatGoals.LabelFor(Model, Target) : EatGoals.LabelFor(Kind, Target);
    }

    /// <summary>
    /// Eat-by-type level goals like the original Hole.io levels: 2-3 kinds of objects (one small, one medium, one
    /// big) with a count each, picked from what the map actually holds. The player wins once every count is met.
    /// </summary>
    public static class EatGoals
    {
        static readonly EatKind[] Small = { EatKind.People, EatKind.Plants, EatKind.Benches, EatKind.Bins, EatKind.Cones, EatKind.Lamps };
        static readonly EatKind[] Medium = { EatKind.Cars, EatKind.Trees };

        /// <summary>Kind of every edible on the map, filled by Build.</summary>
        static readonly Dictionary<Edible, EatKind> s_kinds = new Dictionary<Edible, EatKind>();

        public static bool TryKind(Edible e, out EatKind kind) => s_kinds.TryGetValue(e, out kind);

        /// <summary>Model of every edible a model goal counts, filled by FromModels.</summary>
        static readonly Dictionary<Edible, string> s_models = new Dictionary<Edible, string>();

        /// <summary>Does swallowing this edible count for the goal?</summary>
        public static bool Counts(EatGoal g, Edible e) => g.Model != null
            ? s_models.TryGetValue(e, out var m) && m == g.Model
            : s_kinds.TryGetValue(e, out var k) && k == g.Kind;

        /// <summary>"winter_cabin5_08_F3": a floor above the ground one of a sliced building.</summary>
        static bool IsUpperFloor(string name, string model)
        {
            int i = name.IndexOf("_F", model.Length, System.StringComparison.Ordinal);
            return i >= 0 && int.TryParse(name.Substring(i + 2), out int k) && k > 0;
        }

        /// <summary>The map item is this model: its name, or the name plus a suffix (" (3)", "_F0" for a floor).</summary>
        static bool IsModel(string name, string model)
        {
            if (!name.StartsWith(model, System.StringComparison.OrdinalIgnoreCase)) return false;
            if (name.Length == model.Length) return true;
            char next = name[model.Length];
            return !char.IsLetterOrDigit(next);
        }

        /// <summary>
        /// Goals of the level Excel: eat counts[i] of model models[i]. A count above what the map holds asks for all of
        /// them; a model the map does not have is left out (logged). Null when none is left (the map picks goals then).
        /// </summary>
        public static List<EatGoal> FromModels(MapRuntime map, IList<string> models, IList<int> counts)
        {
            s_kinds.Clear();
            s_models.Clear();
            var goals = new List<EatGoal>();
            for (int i = 0; i < models.Count && i < counts.Count; i++)
            {
                var model = models[i] == null ? null : models[i].Trim();
                if (string.IsNullOrEmpty(model) || counts[i] <= 0) continue;
                int found = 0;
                foreach (var e in map.Edibles)
                {
                    if (!e || !e.gameObject.activeInHierarchy || e.Current == Edible.State.Eaten || !IsModel(e.name, model)) continue;
                    // One per thing: a ferris wheel's cabins and a building's upper floors are not more wheels or houses.
                    if (e.DropsOff || IsUpperFloor(e.name, model)) continue;
                    s_models[e] = model;
                    found++;
                }
                if (found == 0) { Debug.LogWarning($"[EatGoals] level goal model {model} is not on this map"); continue; }
                goals.Add(new EatGoal { Model = model, Target = Mathf.Min(counts[i], found) });
            }
            return goals.Count > 0 ? goals : null;
        }

        /// <summary>"seashell_02" -> "Seashells", "gift_box_08" -> "Gift boxes", "snowman_08" -> "Snowmen".</summary>
        public static string LabelFor(string model, int count)
        {
            // The ticket item of the amusement park is drawn as a flower pot (ThemeFixBuilder).
            if (model == "ticket_10") model = "flower_pot_10";
            var words = model.Split('_').Where(w => w.Length > 0 && !w.All(char.IsDigit)).ToList();
            if (words.Count == 0) return model;
            string last = words[words.Count - 1].ToLowerInvariant();
            if (count != 1 && !last.EndsWith("s") && last != "children" && last != "people")
                last = last.EndsWith("man") && last != "human" ? last.Substring(0, last.Length - 3) + "men"
                    : last.EndsWith("ch") || last.EndsWith("sh") || last.EndsWith("x") ? last + "es"
                    : last + "s";
            words[words.Count - 1] = last;
            var text = string.Join(" ", words).ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        public static EatKind? Classify(Edible e)
        {
            if (e.IsBuilding) return EatKind.Buildings;
            if (e.GetComponentInChildren<ToyRig>()) return EatKind.People;
            // Neon maps: the model actually shown ("Neon_oak_tree") decides; the ripped root name may be another thing.
            foreach (Transform c in e.transform)
                if (c.name.StartsWith("Neon_")) return NeonKind(c.name.Substring(5).ToLowerInvariant());
            var n = e.name.ToLowerInvariant();
            if (e.GetComponentInChildren<ToyRig>() || Has(n, "character", "people", "person", "officer", "pedestrian")) return EatKind.People;
            if (Has(n, "vehicle", "car_", "_car", "taxi", "truck", "van", "bus", "police", "sedan")) return EatKind.Cars;
            if (Has(n, "tree", "palm")) return EatKind.Trees;
            if (Has(n, "lamp", "lightpost", "light_post", "streetlight")) return EatKind.Lamps;
            if (Has(n, "bush", "hedge", "flower", "plant")) return EatKind.Plants;
            if (Has(n, "bench")) return EatKind.Benches;
            if (Has(n, "bin", "trash", "garbage", "dumpster")) return EatKind.Bins;
            if (Has(n, "cone", "barrier")) return EatKind.Cones;
            return null;
        }

        static EatKind? NeonKind(string model) => model switch
        {
            "oak_tree" or "pine_tree" => EatKind.Trees,
            "bush" or "flower_planter" => EatKind.Plants,
            "bus" or "fire_truck" or "police" or "sedan" or "taxi" or "van" => EatKind.Cars,
            "street_lamp" => EatKind.Lamps,
            "bench" => EatKind.Benches,
            "trash_can" => EatKind.Bins,
            "cone_barrier" => EatKind.Cones,
            "boy" or "police_officer" => EatKind.People,
            _ => null,
        };

        static bool Has(string n, params string[] keys)
        {
            foreach (var k in keys) if (n.Contains(k)) return true;
            return false;
        }

        public static string LabelFor(EatKind kind, int count)
        {
            bool one = count == 1;
            return kind switch
            {
                EatKind.People => one ? "Person" : "People",
                EatKind.Cars => one ? "Car" : "Cars",
                EatKind.Trees => one ? "Tree" : "Trees",
                EatKind.Plants => one ? "Bush" : "Bushes",
                EatKind.Buildings => one ? "Building block" : "Building blocks",
                EatKind.Lamps => one ? "Lamp" : "Lamps",
                EatKind.Benches => one ? "Bench" : "Benches",
                EatKind.Bins => one ? "Bin" : "Bins",
                _ => one ? "Cone" : "Cones",
            };
        }

        /// <summary>
        /// Goals for a level: one small kind, one medium, and building blocks when the city has them. Each asks
        /// for a share of what the map holds; more bots (eating from the same pool) and early levels ask less.
        /// The same level always gets the same goals.
        /// </summary>
        public static List<EatGoal> Build(MapRuntime map, int levelIndex, int bots)
        {
            s_kinds.Clear();
            s_models.Clear();
            var counts = new Dictionary<EatKind, int>();
            foreach (var e in map.Edibles)
            {
                if (!e || !e.gameObject.activeInHierarchy || e.Current == Edible.State.Eaten) continue;
                var k = Classify(e);
                if (!k.HasValue) continue;
                s_kinds[e] = k.Value;
                counts.TryGetValue(k.Value, out int c);
                counts[k.Value] = c + 1;
            }

            var rng = new System.Random(levelIndex * 7919 + 17);
            // The first levels sit on big cities: ask for less there so the player wins early and feels huge.
            float share = Mathf.Clamp(1.4f / (bots + 1) + 0.12f, 0.25f, 0.6f) * (1f + 0.015f * Mathf.Min(levelIndex, 20))
                * Mathf.Min(1f, 0.6f + 0.1f * levelIndex);
            var goals = new List<EatGoal>();
            void Add(EatKind kind)
            {
                // Big cities hold thousands of things: cap the ask like the original (40-65 items on early levels).
                int cap = kind == EatKind.Buildings ? Mathf.Min(200, 40 + 6 * levelIndex)
                    : System.Array.IndexOf(Medium, kind) >= 0 ? Mathf.Min(60, 10 + 2 * levelIndex)
                    : Mathf.Min(150, 30 + 4 * levelIndex);
                int target = Mathf.Max(3, Mathf.Min(cap, Mathf.RoundToInt(counts[kind] * share)));
                if (target > 20) target = Mathf.RoundToInt(target / 5f) * 5;
                goals.Add(new EatGoal { Kind = kind, Target = target });
            }
            EatKind? Pick(EatKind[] from, int minCount)
            {
                var ok = from.Where(k => counts.TryGetValue(k, out int c) && c >= minCount).ToList();
                return ok.Count == 0 ? (EatKind?)null : ok[rng.Next(ok.Count)];
            }

            var small = Pick(Small, 12) ?? Pick(Small, 5);
            if (small.HasValue) Add(small.Value);
            var medium = Pick(Medium, 6) ?? Pick(Medium, 3);
            if (medium.HasValue) Add(medium.Value);
            if (counts.TryGetValue(EatKind.Buildings, out int b) && b >= 8) Add(EatKind.Buildings);
            // Thin maps: fill up to two goals with whatever is plentiful.
            foreach (var kv in counts.OrderByDescending(kv => kv.Value))
            {
                if (goals.Count >= 2) break;
                if (kv.Value >= 5 && goals.All(g => g.Kind != kv.Key)) Add(kv.Key);
            }
            return goals;
        }

        /// <summary>Goal items still on the map (bots eat them too: never ask for more than exists).</summary>
        public static int Remaining(MapRuntime map, EatGoal g)
        {
            if (g.Model == null) return Remaining(map, g.Kind);
            int left = 0;
            foreach (var kv in s_models)
                if (kv.Value == g.Model && kv.Key && kv.Key.Current != Edible.State.Eaten && kv.Key.gameObject.activeInHierarchy) left++;
            return left;
        }

        /// <summary>A typical object of the goal, for its icon.</summary>
        public static Edible Sample(EatGoal g)
        {
            if (g.Model == null) return Sample(g.Kind);
            var list = s_models.Where(kv => kv.Value == g.Model && kv.Key).Select(kv => kv.Key).OrderBy(e => e.Metric).ToList();
            return list.Count == 0 ? null : list[list.Count / 2];
        }

        public static int Remaining(MapRuntime map, EatKind kind)
        {
            int left = 0;
            foreach (var kv in s_kinds)
                if (kv.Value == kind && kv.Key && kv.Key.Current != Edible.State.Eaten && kv.Key.gameObject.activeInHierarchy) left++;
            return left;
        }

        /// <summary>A typical object of the kind, for its icon: a mid-sized one (whole building for floors).</summary>
        public static Edible Sample(EatKind kind)
        {
            var list = s_kinds.Where(kv => kv.Value == kind && kv.Key).Select(kv => kv.Key).OrderBy(e => e.Metric).ToList();
            return list.Count == 0 ? null : list[list.Count / 2];
        }

        public static void Clear() { s_kinds.Clear(); s_models.Clear(); }
    }
}
