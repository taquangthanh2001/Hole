using UnityEngine;

namespace HoleGame
{
    /// <summary>Item level (1-15, from LevelConfig; it is the hole size that eats it) of a generated level's object. Its presence switches the map to level-matched growth (LevelGrowth).</summary>
    [SelectionBase] // editor: a Scene view click picks the item root, not its mesh
    public class ItemLevelTag : MonoBehaviour
    {
        public int Level = 1;
        [Tooltip("Points for the whole thing, 0 = the level's points from the level's table (a 5-floor cabin of 2 points a floor = 10).")]
        public int Points;
    }
}
