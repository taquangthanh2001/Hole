using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// One piece of a model built from separate parts (Neon_parts_floor stack): the airplane parked at a boarding-stairs
    /// truck, the cabins of a Ferris wheel. At map load every part becomes its own edible (BuildingSlicer), not a floor
    /// of a stack: it is eaten on its own, at its own item level.
    /// </summary>
    public class ModelPart : MonoBehaviour
    {
        /// <summary>Item level of this part (0: the level of the whole model).</summary>
        public int Level;
        /// <summary>Hangs on the main part (first part without this flag) and drops off when that one starts to fall.</summary>
        public bool DropsWithMain;
    }
}
