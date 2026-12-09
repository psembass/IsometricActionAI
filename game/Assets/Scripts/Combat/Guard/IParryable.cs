using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// An attacker that the player's parry can stagger. Found on the hit's source object, so Combat does not
    /// depend on the enemy code. Implemented by the enemy stun adapter.
    /// </summary>
    public interface IParryable
    {
        /// <summary>
        /// Cancels the running swing and staggers the attacker for <paramref name="seconds"/>, even through an Armor
        /// window. <paramref name="awayFromParrier"/> is the horizontal direction from the player to the attacker.
        /// </summary>
        void Stagger(float seconds, Vector3 awayFromParrier);
    }
}
