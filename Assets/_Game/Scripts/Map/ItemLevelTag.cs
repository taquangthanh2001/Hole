using UnityEngine;

namespace HoleGame
{
    /// <summary>Item level (1-8, from LevelConfig) of a generated level's object. Its presence switches the map to level-matched growth (LevelGrowth).</summary>
    public class ItemLevelTag : MonoBehaviour
    {
        public int Level = 1;
    }
}
