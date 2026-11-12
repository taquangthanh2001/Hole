using UnityEngine;

namespace HoleGame
{
    /// <summary>Item level (1-15, from LevelConfig; it is the hole size that eats it) of a generated level's object. Its presence switches the map to level-matched growth (LevelGrowth).</summary>
    public class ItemLevelTag : MonoBehaviour
    {
        public int Level = 1;
    }
}
