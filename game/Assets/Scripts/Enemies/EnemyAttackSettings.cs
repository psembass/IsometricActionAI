using Game.Combat.Moves;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Immutable snapshot of one enemy type's swing tunables, built from <see cref="EnemyAttackConfig"/>.
    /// <see cref="EnemyAttackTimeline"/> and the tests only see this type. The swing is a
    /// <see cref="MoveData"/> (wind-up = startup, hit window = active phase, then recovery); the cooldown and the
    /// stun on the player are whole frames held beside it. The seconds properties are derived from the frames.
    /// </summary>
    public sealed class EnemyAttackSettings
    {
        /// <summary>The shortest readable wind-up (the minimum telegraph) in frames. A validation floor, not a tunable.</summary>
        public const int MinStartupFrames = 15;

        /// <summary>The smallest active phase a zero or negative one is raised to, in frames. A validation floor, not a tunable.</summary>
        public const int MinActiveFrames = 1;

        /// <summary>The smallest damage a swing may deal.</summary>
        public const int MinDamage = 1;

        /// <summary>Name used for the swing in move-validation errors.</summary>
        public const string SwingName = "Swing";

        public EnemyAttackSettings(
            int damage,
            MoveData swing,
            int cooldownFrames,
            Vector3 hitboxCenter,
            Vector3 hitboxSize,
            float startFacingToleranceDegrees,
            int playerStunFrames = 0)
            : this(
                damage,
                (swing ?? new MoveData()).Clone(),
                cooldownFrames,
                hitboxCenter,
                hitboxSize,
                startFacingToleranceDegrees,
                playerStunFrames,
                IsValidSize(hitboxSize) && IsFinite(hitboxCenter),
                MoveValidator.Validate(SwingName, swing) == null)
        {
        }

        private EnemyAttackSettings(
            int damage,
            MoveData swing,
            int cooldownFrames,
            Vector3 hitboxCenter,
            Vector3 hitboxSize,
            float startFacingToleranceDegrees,
            int playerStunFrames,
            bool hasValidHitbox,
            bool hasValidMove)
        {
            Damage = damage;
            Swing = swing;
            CooldownFrames = cooldownFrames;
            HitboxCenter = hitboxCenter;
            HitboxSize = hitboxSize;
            StartFacingToleranceDegrees = startFacingToleranceDegrees;
            PlayerStunFrames = playerStunFrames;
            HasValidHitbox = hasValidHitbox;
            HasValidMove = hasValidMove;
        }

        /// <summary>HP removed by one hit of the swing.</summary>
        public int Damage { get; }

        /// <summary>The swing as frame data. Do not modify: it is part of this snapshot.</summary>
        public MoveData Swing { get; }

        /// <summary>Frames after the swing ends before the next one may start.</summary>
        public int CooldownFrames { get; }

        /// <summary>Hitbox centre in the enemy's local space.</summary>
        public Vector3 HitboxCenter { get; }

        /// <summary>Full hitbox size in the enemy's local space.</summary>
        public Vector3 HitboxSize { get; }

        /// <summary>A swing starts only when the angle to the target is at or below this.</summary>
        public float StartFacingToleranceDegrees { get; }

        /// <summary>Frames a hit of this swing asks to stun the player. 0 means no stun. Never negative after sanitizing.</summary>
        public int PlayerStunFrames { get; }

        /// <summary>False when the hitbox size is not greater than zero on every axis (or not a number); the enemy must not swing.</summary>
        public bool HasValidHitbox { get; }

        /// <summary>False when the swing breaks the move-timing rules; the enemy must not swing.</summary>
        public bool HasValidMove { get; }

        /// <summary>True when the enemy may swing at all.</summary>
        public bool CanSwing => HasValidHitbox && HasValidMove;

        /// <summary>Telegraph before the hit window opens, in seconds. At least the minimum telegraph after sanitizing.</summary>
        public float WindUp => FrameTime.ToSeconds(Swing.startupFrames);

        /// <summary>How long the hit window stays open, in seconds.</summary>
        public float Active => FrameTime.ToSeconds(Swing.activeFrames);

        /// <summary>Time after the hit window before the swing ends, in seconds.</summary>
        public float Recovery => FrameTime.ToSeconds(Swing.recoveryFrames);

        /// <summary>Time after the swing ends before the next one may start, in seconds.</summary>
        public float Cooldown => FrameTime.ToSeconds(CooldownFrames);

        /// <summary>Seconds a hit of this swing asks to stun the player.</summary>
        public float PlayerStunSeconds => FrameTime.ToSeconds(PlayerStunFrames);

        /// <summary>Wind-up + hit window + recovery, in seconds: the length the Attack clip should have.</summary>
        public float SwingLength => FrameTime.ToSeconds(Swing.TotalFrames);

        /// <summary>
        /// Returns a copy in which a negative frame count, damage or tolerance is 0, then a wind-up below
        /// <see cref="MinStartupFrames"/> is raised to it, an active phase below <see cref="MinActiveFrames"/> to it
        /// and a damage below 1 to 1. Windows after a raised phase move with it. An invalid hitbox or a swing that
        /// breaks the move-timing rules cannot be repaired: it is reported and <see cref="CanSwing"/> is false.
        /// <paramref name="error"/> names the first offending field, or is null when all are valid.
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

            MoveData swing = Swing.Clone();
            swing.startupFrames = Fix(swing.startupFrames, "Wind-up", ref error);
            swing.activeFrames = Fix(swing.activeFrames, "Active phase", ref error);
            swing.recoveryFrames = Fix(swing.recoveryFrames, "Recovery", ref error);
            int cooldown = Fix(CooldownFrames, "Cooldown", ref error);
            float tolerance = StartFacingToleranceDegrees >= 0f ? StartFacingToleranceDegrees : FixTolerance(StartFacingToleranceDegrees, ref error);
            int playerStun = Fix(PlayerStunFrames, "Player stun", ref error);

            if (swing.startupFrames < MinStartupFrames)
            {
                error ??= $"Wind-up ({swing.startupFrames} frames) is shorter than the minimum telegraph time ({MinStartupFrames} frames); using {MinStartupFrames}.";
                InsertFrames(swing, swing.startupFrames, MinStartupFrames - swing.startupFrames, extendEndsAtBoundary: false);
                swing.startupFrames = MinStartupFrames;
            }

            if (swing.activeFrames < MinActiveFrames)
            {
                error ??= $"Active phase must be at least {MinActiveFrames} frame (was {swing.activeFrames}); using {MinActiveFrames}.";
                InsertFrames(swing, swing.ActiveEndFrame, MinActiveFrames - swing.activeFrames, extendEndsAtBoundary: true);
                swing.activeFrames = MinActiveFrames;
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

            string moveError = MoveValidator.Validate(SwingName, swing);
            if (moveError != null)
            {
                error ??= $"{moveError} The enemy will not swing.";
            }

            return error == null
                ? this
                : new EnemyAttackSettings(
                    damage, swing, cooldown, HitboxCenter, HitboxSize, tolerance, playerStun, HasValidHitbox, moveError == null);
        }

        private static int Fix(int value, string field, ref string error)
        {
            if (value >= 0)
            {
                return value;
            }

            error ??= $"{field} must not be negative (was {value} frames); using 0.";
            return 0;
        }

        private static float FixTolerance(float value, ref string error)
        {
            error ??= $"Start-facing tolerance must not be negative or NaN (was {value}); using 0.";
            return 0f;
        }

        // Adds count frames to the move's timeline at the given frame: a window position at or after it moves later.
        // With extendEndsAtBoundary set (an empty active phase gets its first frame), a Hit window keeps its start
        // and grows over the new frames instead of moving.
        private static void InsertFrames(MoveData move, int at, int count, bool extendEndsAtBoundary)
        {
            if (move.windows == null)
            {
                return;
            }

            for (int i = 0; i < move.windows.Count; i++)
            {
                MoveWindow w = move.windows[i];
                bool keepsStart = extendEndsAtBoundary && w.type == MoveWindowType.Hit;
                if (w.startFrame >= at && !keepsStart)
                {
                    w.startFrame += count;
                }

                if (w.endFrame > at || (extendEndsAtBoundary && w.type == MoveWindowType.Hit && w.endFrame == at))
                {
                    w.endFrame += count;
                }

                move.windows[i] = w;
            }
        }

        private static bool IsValidSize(Vector3 size) => size.x > 0f && size.y > 0f && size.z > 0f;

        private static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z)
            && !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
    }
}
