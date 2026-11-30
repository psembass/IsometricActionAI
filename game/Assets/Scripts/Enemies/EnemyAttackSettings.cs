using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Immutable snapshot of one enemy type's swing tunables, built from <see cref="EnemyAttackConfig"/>.
    /// <see cref="EnemyAttackTimeline"/> and the tests only see this type. Times are seconds of game time.
    /// </summary>
    public sealed class EnemyAttackSettings
    {
        /// <summary>The shortest readable wind-up (the minimum telegraph time). A validation floor, not a tunable.</summary>
        public const float MinWindUp = 0.25f;

        /// <summary>The smallest positive hit window a zero or negative one is raised to. A validation floor, not a tunable.</summary>
        public const float MinActive = 0.01f;

        /// <summary>The smallest damage a swing may deal.</summary>
        public const int MinDamage = 1;

        public EnemyAttackSettings(
            int damage,
            float windUp,
            float active,
            float recovery,
            float cooldown,
            Vector3 hitboxCenter,
            Vector3 hitboxSize,
            float startFacingToleranceDegrees,
            float playerStunSeconds = 0f)
            : this(damage, windUp, active, recovery, cooldown, hitboxCenter, hitboxSize, startFacingToleranceDegrees, playerStunSeconds, IsValidSize(hitboxSize) && IsFinite(hitboxCenter))
        {
        }

        private EnemyAttackSettings(
            int damage,
            float windUp,
            float active,
            float recovery,
            float cooldown,
            Vector3 hitboxCenter,
            Vector3 hitboxSize,
            float startFacingToleranceDegrees,
            float playerStunSeconds,
            bool hasValidHitbox)
        {
            PlayerStunSeconds = playerStunSeconds;
            Damage = damage;
            WindUp = windUp;
            Active = active;
            Recovery = recovery;
            Cooldown = cooldown;
            HitboxCenter = hitboxCenter;
            HitboxSize = hitboxSize;
            StartFacingToleranceDegrees = startFacingToleranceDegrees;
            HasValidHitbox = hasValidHitbox;
        }

        /// <summary>HP removed by one hit of the swing.</summary>
        public int Damage { get; }

        /// <summary>Telegraph before the hit window opens. At least <see cref="MinWindUp"/> after sanitizing.</summary>
        public float WindUp { get; }

        /// <summary>How long the hit window stays open.</summary>
        public float Active { get; }

        /// <summary>Time after the hit window before the swing ends.</summary>
        public float Recovery { get; }

        /// <summary>Time after the swing ends before the next one may start.</summary>
        public float Cooldown { get; }

        /// <summary>Hitbox centre in the enemy's local space.</summary>
        public Vector3 HitboxCenter { get; }

        /// <summary>Full hitbox size in the enemy's local space.</summary>
        public Vector3 HitboxSize { get; }

        /// <summary>A swing starts only when the angle to the target is at or below this.</summary>
        public float StartFacingToleranceDegrees { get; }

        /// <summary>Seconds a hit of this swing asks to stun the player. 0 means no stun. Never negative after sanitizing.</summary>
        public float PlayerStunSeconds { get; }

        /// <summary>False when the hitbox size is not greater than zero on every axis (or not a number); the enemy must not swing.</summary>
        public bool HasValidHitbox { get; }

        /// <summary>Wind-up + hit window + recovery: the length the Attack clip should have.</summary>
        public float SwingLength => WindUp + Active + Recovery;

        /// <summary>
        /// Returns a copy in which a negative or NaN time, damage or tolerance is 0, then a wind-up below
        /// <see cref="MinWindUp"/> is raised to it, a hit window of 0 or less to <see cref="MinActive"/> and a
        /// damage below 1 to 1. An invalid hitbox cannot be repaired: it is reported and
        /// <see cref="HasValidHitbox"/> stays false. <paramref name="error"/> names the first offending
        /// field, or is null when all are valid.
        /// </summary>
        public EnemyAttackSettings Sanitize(out string error)
        {
            error = null;

            int damage = Damage;
            if (damage < 0)
            {
                error ??= $"Damage must not be negative (was {damage}); using 0.";
                damage = 0;
            }

            float windUp = Fix(WindUp, "Wind-up", ref error);
            float active = Fix(Active, "Hit window", ref error);
            float recovery = Fix(Recovery, "Recovery", ref error);
            float cooldown = Fix(Cooldown, "Cooldown", ref error);
            float tolerance = Fix(StartFacingToleranceDegrees, "Start-facing tolerance", ref error);
            float playerStun = Fix(PlayerStunSeconds, "Player stun", ref error);

            if (windUp < MinWindUp)
            {
                error ??= $"Wind-up ({windUp} s) is shorter than the minimum telegraph time ({MinWindUp} s); using {MinWindUp}.";
                windUp = MinWindUp;
            }

            if (active <= 0f)
            {
                error ??= $"Hit window must be longer than 0 (was {active} s); using {MinActive}.";
                active = MinActive;
            }

            if (damage < MinDamage)
            {
                error ??= $"Damage must be at least {MinDamage} (was {damage}); using {MinDamage}.";
                damage = MinDamage;
            }

            if (!HasValidHitbox)
            {
                error ??= IsFinite(HitboxCenter)
                    ? $"Hitbox size must be greater than 0 on every axis (was {HitboxSize}); the enemy will not swing."
                    : $"Hitbox center must be a number on every axis (was {HitboxCenter}); the enemy will not swing.";
            }

            return error == null
                ? this
                : new EnemyAttackSettings(damage, windUp, active, recovery, cooldown, HitboxCenter, HitboxSize, tolerance, playerStun, HasValidHitbox);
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

        private static bool IsValidSize(Vector3 size) => size.x > 0f && size.y > 0f && size.z > 0f;

        private static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z)
            && !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
    }
}
