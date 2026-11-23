namespace Game.Combat
{
    /// <summary>
    /// Which side dealt a piece of damage. <see cref="Neutral"/> is the default value so a
    /// default-constructed <see cref="DamageInfo"/> is never mistaken for player or enemy damage.
    /// </summary>
    public enum Team
    {
        Neutral = 0,
        Player,
        Enemy,
    }
}
