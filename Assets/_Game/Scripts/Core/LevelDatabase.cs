using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>Classic: reach the score goal. Battle: be #1 on the leaderboard when time runs out. Solo: no rivals, eat a share of the city.</summary>
    public enum LevelMode { Classic, Battle, Solo }

    [Serializable]
    public class LevelDef
    {
        public string DisplayName = "Level";
        public LevelMode Mode = LevelMode.Classic;
        [Tooltip("Map scene name (must be in Build Settings).")]
        public string SceneName;
        [Tooltip("Points needed to win (clamped at runtime to 70% of what the map contains).")]
        public int Goal = 250;
        public float TimeLimit = 120f;
        public int Bots = 4;
        [Range(0, 1)] public float BotSkill = 0.5f;
        [Tooltip("Bots start this many sizes bigger/smaller than the player.")]
        public int BotStartLevel = 1;
        public int CoinReward = 50;
        [Tooltip("Holes may leave the original play area and roam the whole map, sea included (no boundary, no dimmed border).")]
        public bool FreeRoam;
        [Tooltip("Night map: dark blue tint, glowing neon colours, light pools under the street lamps (NightMode).")]
        public bool Night;
        [Tooltip("Classic level asks for points instead of eat-by-type goals (\"eat 40 people, 12 cars...\").")]
        public bool ScoreGoal;
        [Tooltip("Win by eating these models (level Excel, Maps sheet: Muc tieu 1/2), GoalCounts of each. Empty: goals picked from the map.")]
        public List<string> GoalModels = new List<string>();
        public List<int> GoalCounts = new List<int>();
        [Tooltip("Fixed growth table (design sheet, page 5): total points to reach size 1, 2, 3... The hole stops at the last size. Empty: sizes from the item levels (LevelGrowth).")]
        public List<int> GrowthPoints = new List<int>();
        [Tooltip("Hole width by size (metres across the black opening): size 1, 2, 3... Sizes past the list keep the computed width. Empty: widths from the item levels (LevelGrowth). Tools/Hole Dev/Write Hole Sizes To Level fills it with the current widths.")]
        public List<float> HoleSizes = new List<float>();
        [Tooltip("Fixed points per item level (PointLevels[i] gives PointValues[i]). Empty: points from the object's size.")]
        public List<int> PointLevels = new List<int>();
        public List<int> PointValues = new List<int>();
        [Tooltip("Start the player here (world x, z) instead of the map's start: levels sharing a map differ by where they start (2026-12-04).")]
        public bool UseSpawn;
        public Vector2 Spawn;

        /// <summary>Default mode rotation for the built-in campaign: every 5th level is a battle, the 3rd of each block is solo.</summary>
        public static LevelMode DefaultModeFor(int index) => index % 5 == 4 ? LevelMode.Battle : index % 5 == 2 ? LevelMode.Solo : LevelMode.Classic;
    }

    [CreateAssetMenu(menuName = "Hole Game/Level Database")]
    public class LevelDatabase : ScriptableObject
    {
        public List<LevelDef> Levels = new List<LevelDef>();
    }
}
