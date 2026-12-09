namespace Game.Combat
{
    /// <summary>
    /// Immutable snapshot of the player stun tunables, built from <see cref="PlayerStunConfig"/>.
    /// <see cref="PlayerStunState"/> and its tests only see this type, so no asset is needed.
    /// </summary>
    public sealed class PlayerStunSettings
    {
        public PlayerStunSettings(float maxStunSeconds, float immunitySeconds, float hitCrossfadeSeconds, float postHitInvulnerabilitySeconds = 0f)
        {
            PostHitInvulnerabilitySeconds = postHitInvulnerabilitySeconds;
            MaxStunSeconds = maxStunSeconds;
            ImmunitySeconds = immunitySeconds;
            HitCrossfadeSeconds = hitCrossfadeSeconds;
        }

        /// <summary>No stun on the player lasts longer than this. 0 means the player is never stunned.</summary>
        public float MaxStunSeconds { get; }

        /// <summary>After every stun that ends (except through death) the player cannot be stunned again for this long.</summary>
        public float ImmunitySeconds { get; }

        /// <summary>After any hit that leaves the player alive, no hit lands for this long. 0 turns it off.</summary>
        public float PostHitInvulnerabilitySeconds { get; }

        /// <summary>Crossfade into the Hit animation.</summary>
        public float HitCrossfadeSeconds { get; }

        /// <summary>
        /// Returns a copy in which every negative or NaN field is 0. <paramref name="error"/> names the first
        /// bad field, or is null when all are valid.
        /// </summary>
        public PlayerStunSettings Sanitize(out string error)
        {
            error = null;
            float max = Fix(MaxStunSeconds, "Max stun seconds", ref error);
            float immunity = Fix(ImmunitySeconds, "Stun immunity seconds", ref error);
            float crossfade = Fix(HitCrossfadeSeconds, "Hit crossfade seconds", ref error);
            float invulnerable = Fix(PostHitInvulnerabilitySeconds, "Post-hit invulnerability seconds", ref error);
            return error == null ? this : new PlayerStunSettings(max, immunity, crossfade, invulnerable);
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
