using Game.Combat.Moves;

namespace Game.Enemies
{
    /// <summary>Immutable snapshot of one enemy type's stun tuning, built from <see cref="EnemyStunConfig"/>.</summary>
    public sealed class EnemyStunSettings
    {
        public const int DefaultLaunchRiseFrames = 18;
        public const int DefaultLaunchHangFrames = 0;
        public const float DefaultFallGravity = 14f;
        public const float DefaultSlamSpeed = 20f;
        public const int DefaultLandingStunFrames = 45;

        public EnemyStunSettings(
            float stunScale, float postStunDelaySeconds = 0f, float knockbackScale = 1f, AirborneSettings airborne = null)
        {
            StunScale = stunScale;
            PostStunDelaySeconds = postStunDelaySeconds;
            KnockbackScale = knockbackScale;
            Airborne = airborne ?? AirborneSettings.Default;
        }

        /// <summary>How this enemy is launched, falls, is slammed and lands.</summary>
        public AirborneSettings Airborne { get; }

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
            AirborneSettings a = Airborne;
            var airborne = new AirborneSettings(
                Fix(a.LaunchScale, "Launch scale", ref error),
                FixPositive(a.RiseSeconds, "Launch rise", FrameTime.ToSeconds(DefaultLaunchRiseFrames), ref error),
                Fix(a.HangSeconds, "Launch hang", ref error),
                FixPositive(a.FallGravity, "Fall gravity", DefaultFallGravity, ref error),
                FixPositive(a.SlamSpeed, "Slam speed", DefaultSlamSpeed, ref error),
                Fix(a.LandingStunSeconds, "Landing stun", ref error));

            return error == null ? this : new EnemyStunSettings(scale, delay, knockback, airborne);
        }

        private static float FixPositive(float value, string field, float fallback, ref string error)
        {
            if (value > 0f && !float.IsInfinity(value))
            {
                return value;
            }

            error ??= $"{field} must be greater than zero (was {value}); using {fallback}.";
            return fallback;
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

    /// <summary>Immutable airborne tuning of one enemy type (launcher-juggle). Seconds and m/s, already converted from frames.</summary>
    public sealed class AirborneSettings
    {
        public static readonly AirborneSettings Default = new AirborneSettings(
            1f,
            FrameTime.ToSeconds(EnemyStunSettings.DefaultLaunchRiseFrames),
            FrameTime.ToSeconds(EnemyStunSettings.DefaultLaunchHangFrames),
            EnemyStunSettings.DefaultFallGravity,
            EnemyStunSettings.DefaultSlamSpeed,
            FrameTime.ToSeconds(EnemyStunSettings.DefaultLandingStunFrames));

        public AirborneSettings(
            float launchScale, float riseSeconds, float hangSeconds, float fallGravity, float slamSpeed, float landingStunSeconds)
        {
            LaunchScale = launchScale;
            RiseSeconds = riseSeconds;
            HangSeconds = hangSeconds;
            FallGravity = fallGravity;
            SlamSpeed = slamSpeed;
            LandingStunSeconds = landingStunSeconds;
        }

        /// <summary>Multiplies every launch height. 0 means this enemy is never launched.</summary>
        public float LaunchScale { get; }

        public float RiseSeconds { get; }

        public float HangSeconds { get; }

        /// <summary>m/s², positive.</summary>
        public float FallGravity { get; }

        /// <summary>m/s down while slammed.</summary>
        public float SlamSpeed { get; }

        /// <summary>Seconds the enemy stays stunned after it lands.</summary>
        public float LandingStunSeconds { get; }

        /// <summary>
        /// Meters a hit lifts this enemy, or 0 for no launch: a lethal hit, an armored swing, a launch scale or
        /// height of 0.
        /// </summary>
        public float LaunchHeightFor(float hitLaunchHeight, int hpAfterHit, bool armored)
        {
            if (hpAfterHit <= 0 || armored)
            {
                return 0f;
            }

            float height = hitLaunchHeight * LaunchScale;
            return height > 0f ? height : 0f;
        }
    }
}
