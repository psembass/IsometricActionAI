using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A combo configuration the player can use: the linear fallback (<see cref="ComboConfig"/>) or the
    /// two-button tree (<see cref="ComboTreeConfig"/>). <see cref="PlayerCombat"/> only sees this type.
    /// </summary>
    public abstract class ComboConfigBase : ScriptableObject
    {
        /// <summary>Builds the immutable snapshot the state machine runs on.</summary>
        public abstract ComboTimings ToTimings();
    }
}
