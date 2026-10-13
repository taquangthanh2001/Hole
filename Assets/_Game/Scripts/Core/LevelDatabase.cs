using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    [Serializable]
    public class LevelDef
    {
        public string DisplayName = "Level";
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
    }

    [CreateAssetMenu(menuName = "Hole Game/Level Database")]
    public class LevelDatabase : ScriptableObject
    {
        public List<LevelDef> Levels = new List<LevelDef>();
    }
}
