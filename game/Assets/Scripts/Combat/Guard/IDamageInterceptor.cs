namespace Game.Combat
{
    /// <summary>
    /// Changes a hit before <see cref="Health"/> applies it. Set as <see cref="Health.Interceptor"/>; the
    /// player's guard uses it to block (chip damage) or parry (no damage) enemy swings.
    /// </summary>
    public interface IDamageInterceptor
    {
        /// <summary>Returns the damage to apply instead of <paramref name="info"/>. An amount of 0 or less ignores the hit.</summary>
        DamageInfo Intercept(in DamageInfo info);
    }
}
