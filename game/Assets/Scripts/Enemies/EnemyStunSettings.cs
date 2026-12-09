namespace Game.Enemies
{
    /// <summary>Immutable snapshot of one enemy type's stun tuning, built from <see cref="EnemyStunConfig"/>.</summary>
    public sealed class EnemyStunSettings
    {
        public EnemyStunSettings(float stunScale, float postStunDelaySeconds = 0f, float knockbackScale = 1f)
        {
            StunScale = stunScale;
            PostStunDelaySeconds = postStunDelaySeconds;
            KnockbackScale = knockbackScale;
        }

        /// <summary>Multiplies the push of every hit this enemy takes. 1 takes the full push, 0 is never pushed.</summary>
        public float KnockbackScale { get; }

        /// <summary>Multiplies the stun time of every hit this enemy takes. 0 means it is never stunned.</summary>
        public float StunScale { get; }

        /// <summary>Seconds after a stun ends before the enemy may start a swing. 0 means at once.</summary>
        public float PostStunDelaySeconds { get; }

        /// <summary>
        /// Seconds a hit stuns this enemy for, or 0 for no stun: a lethal hit, a hit while an Armor window of
        /// its swing is open, or a stun time or scale of 0.
        /// </summary>
        public float StunSecondsFor(float hitStunSeconds, int hpAfterHit, bool armored)
        {
            if (hpAfterHit <= 0 || armored)
            {
                return 0f;
            }

            float seconds = hitStunSeconds * StunScale;
            return seconds > 0f ? seconds : 0f;
        }

        /// <summary>
        /// Returns a copy in which a negative or NaN scale, delay or knockback scale is 0. <paramref name="error"/> names the
        /// first bad field, or is null when valid.
        /// </summary>
        public EnemyStunSettings Sanitize(out string error)
        {
            error = null;

            float scale = Fix(StunScale, "Stun scale", ref error);
            float delay = Fix(PostStunDelaySeconds, "Post-stun delay", ref error);
            float knockback = Fix(KnockbackScale, "Knockback scale", ref error);

            return error == null ? this : new EnemyStunSettings(scale, delay, knockback);
        }

        private static float Fix(float value, string field, ref string error)
        {
            if (value >= 0f)
            {
                return value;
            }

            error ??= $"{field} must not be negative or NaN (was {value}); using 0.";
            return 0f;
        }
    }
}
