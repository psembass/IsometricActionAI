namespace Game.Combat
{
    /// <summary>
    /// Immutable snapshot of the player death tunables, built from <see cref="PlayerDeathConfig"/>.
    /// <see cref="PlayerDeathSequence"/> and its tests only see this type, so no asset is needed.
    /// </summary>
    public sealed class PlayerDeathTimings
    {
        /// <summary>All zero: the prompt shows on the first tick and there is no crossfade. Used for a missing config.</summary>
        public static readonly PlayerDeathTimings Zero = new PlayerDeathTimings(0f, 0f);

        public PlayerDeathTimings(float promptDelaySeconds, float deathCrossfadeSeconds)
        {
            PromptDelaySeconds = promptDelaySeconds;
            DeathCrossfadeSeconds = deathCrossfadeSeconds;
        }

        /// <summary>Game time between death and the "You died" prompt.</summary>
        public float PromptDelaySeconds { get; }

        /// <summary>Crossfade into the death animation.</summary>
        public float DeathCrossfadeSeconds { get; }

        /// <summary>
        /// Returns a copy in which every negative or NaN field is 0, so a misconfigured death still
        /// offers a restart. <paramref name="error"/> names the first bad field, or is null when all are valid.
        /// </summary>
        public PlayerDeathTimings Sanitize(out string error)
        {
            error = null;
            float delay = Fix(PromptDelaySeconds, "Prompt delay seconds", ref error);
            float crossfade = Fix(DeathCrossfadeSeconds, "Death crossfade seconds", ref error);
            return error == null ? this : new PlayerDeathTimings(delay, crossfade);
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
