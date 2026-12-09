namespace Game.Combat
{
    /// <summary>
    /// An attacker that the player's parry can make hesitate: found on enemies around the player, so Combat does
    /// not depend on the enemy code. Implemented by the enemy swing adapter.
    /// </summary>
    public interface IHoldOff
    {
        /// <summary>Drops a swing still in its wind-up and starts no new swing for at least <paramref name="seconds"/>.</summary>
        void HoldOff(float seconds);
    }
}
