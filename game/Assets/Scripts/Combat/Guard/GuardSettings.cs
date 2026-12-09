namespace Game.Combat
{
    /// <summary>
    /// Immutable snapshot of the guard tunables in seconds, built from <see cref="GuardConfig"/> (authored in
    /// 60 fps frames). <see cref="GuardStateMachine"/> and its tests only see this type, so no asset is needed.
    /// </summary>
    public sealed class GuardSettings
    {
        public GuardSettings(
            float parryWindowSeconds,
            float mashLockoutSeconds,
            float counterWindowSeconds,
            float blockArcDegrees,
            float chipDamageFraction,
            float counterDamageMultiplier,
            float parryStaggerSeconds,
            float parryHitstopSeconds,
            float blockHitstopSeconds,
            float guardCrossfadeSeconds,
            float parryGraceSeconds = 0f,
            float holdOffSeconds = 0f,
            float holdOffRadius = 0f)
        {
            ParryGraceSeconds = parryGraceSeconds;
            HoldOffSeconds = holdOffSeconds;
            HoldOffRadius = holdOffRadius;
            ParryWindowSeconds = parryWindowSeconds;
            MashLockoutSeconds = mashLockoutSeconds;
            CounterWindowSeconds = counterWindowSeconds;
            BlockArcDegrees = blockArcDegrees;
            ChipDamageFraction = chipDamageFraction;
            CounterDamageMultiplier = counterDamageMultiplier;
            ParryStaggerSeconds = parryStaggerSeconds;
            ParryHitstopSeconds = parryHitstopSeconds;
            BlockHitstopSeconds = blockHitstopSeconds;
            GuardCrossfadeSeconds = guardCrossfadeSeconds;
        }

        /// <summary>A hit that lands within this long after a guard press is parried instead of blocked.</summary>
        public float ParryWindowSeconds { get; }

        /// <summary>A press within this long of the previous press opens no parry window (it still blocks): mashing never parries.</summary>
        public float MashLockoutSeconds { get; }

        /// <summary>After a parry, an attack started within this long is a counter and deals extra damage.</summary>
        public float CounterWindowSeconds { get; }

        /// <summary>Full width of the arc in front of the player in which hits are guarded. Hits from outside it land.</summary>
        public float BlockArcDegrees { get; }

        /// <summary>Share of a blocked hit's damage that still gets through (0 blocks everything).</summary>
        public float ChipDamageFraction { get; }

        /// <summary>Damage multiplier of the counter swing.</summary>
        public float CounterDamageMultiplier { get; }

        /// <summary>Stun on the attacker of a parried hit.</summary>
        public float ParryStaggerSeconds { get; }

        /// <summary>Hitstop of both sides on a parry.</summary>
        public float ParryHitstopSeconds { get; }

        /// <summary>Hitstop of both sides on a block.</summary>
        public float BlockHitstopSeconds { get; }

        /// <summary>After a parry, every other hit is deflected (no damage) for this long, from any side, guard up or not.</summary>
        public float ParryGraceSeconds { get; }

        /// <summary>On a parry, enemies within <see cref="HoldOffRadius"/> drop a wind-up and start no swing for this long.</summary>
        public float HoldOffSeconds { get; }

        /// <summary>Metres around the player in which a parry holds enemies off.</summary>
        public float HoldOffRadius { get; }

        /// <summary>Crossfade into and out of the guard animation.</summary>
        public float GuardCrossfadeSeconds { get; }

        /// <summary>
        /// Returns a copy in which negative or NaN values are 0, the arc is at most 360 and the chip fraction at
        /// most 1. <paramref name="error"/> names the first bad field, or is null when all are valid.
        /// </summary>
        public GuardSettings Sanitize(out string error)
        {
            error = null;
            float parry = Fix(ParryWindowSeconds, "Parry window", float.MaxValue, ref error);
            float mash = Fix(MashLockoutSeconds, "Mash lockout", float.MaxValue, ref error);
            float counter = Fix(CounterWindowSeconds, "Counter window", float.MaxValue, ref error);
            float arc = Fix(BlockArcDegrees, "Block arc", 360f, ref error);
            float chip = Fix(ChipDamageFraction, "Chip damage fraction", 1f, ref error);
            float multiplier = Fix(CounterDamageMultiplier, "Counter damage multiplier", float.MaxValue, ref error);
            float stagger = Fix(ParryStaggerSeconds, "Parry stagger", float.MaxValue, ref error);
            float parryStop = Fix(ParryHitstopSeconds, "Parry hitstop", float.MaxValue, ref error);
            float blockStop = Fix(BlockHitstopSeconds, "Block hitstop", float.MaxValue, ref error);
            float crossfade = Fix(GuardCrossfadeSeconds, "Guard crossfade", float.MaxValue, ref error);
            float grace = Fix(ParryGraceSeconds, "Parry grace", float.MaxValue, ref error);
            float holdOff = Fix(HoldOffSeconds, "Hold-off", float.MaxValue, ref error);
            float radius = Fix(HoldOffRadius, "Hold-off radius", float.MaxValue, ref error);
            return error == null
                ? this
                : new GuardSettings(parry, mash, counter, arc, chip, multiplier, stagger, parryStop, blockStop, crossfade, grace, holdOff, radius);
        }

        private static float Fix(float value, string field, float max, ref string error)
        {
            if (value >= 0f && value <= max)
            {
                return value;
            }

            float fixedValue = value > max ? max : 0f;
            error ??= $"{field} must be between 0 and {max} (was {value}); using {fixedValue}.";
            return fixedValue;
        }
    }
}
