using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Immutable snapshot of the hit feedback tunables, built from <see cref="EnemyHitFeedbackConfig"/>.
    /// <see cref="HitFlash"/> and <see cref="HitShake"/> only see this type, so EditMode tests
    /// construct it without assets.
    /// </summary>
    public sealed class HitFeedbackTimings
    {
        public HitFeedbackTimings(
            float flashSeconds,
            Color flashColor,
            float shakeSeconds,
            float shakeAmplitude,
            float shakeFrequency,
            float pushDistance)
        {
            FlashSeconds = flashSeconds;
            FlashColor = flashColor;
            ShakeSeconds = shakeSeconds;
            ShakeAmplitude = shakeAmplitude;
            ShakeFrequency = shakeFrequency;
            PushDistance = pushDistance;
        }

        /// <summary>Time the flash takes to fade from full glow to none. 0 turns the flash off.</summary>
        public float FlashSeconds { get; }

        /// <summary>Glow colour at full strength (HDR).</summary>
        public Color FlashColor { get; }

        /// <summary>Time the shake takes to fade to zero. 0 turns the shake off.</summary>
        public float ShakeSeconds { get; }

        /// <summary>Side-to-side jitter in metres at full strength.</summary>
        public float ShakeAmplitude { get; }

        /// <summary>Jitter cycles per second.</summary>
        public float ShakeFrequency { get; }

        /// <summary>Push away from the attacker in metres at full strength.</summary>
        public float PushDistance { get; }

        /// <summary>
        /// Returns a copy in which every negative or NaN number is 0, so a misconfigured feedback still
        /// works. <paramref name="error"/> names the first bad field, or is null when all are valid.
        /// </summary>
        public HitFeedbackTimings Sanitize(out string error)
        {
            error = null;
            float flash = Fix(FlashSeconds, "Flash seconds", ref error);
            float shake = Fix(ShakeSeconds, "Shake seconds", ref error);
            float amplitude = Fix(ShakeAmplitude, "Shake amplitude", ref error);
            float frequency = Fix(ShakeFrequency, "Shake frequency", ref error);
            float push = Fix(PushDistance, "Push distance", ref error);
            return error == null ? this : new HitFeedbackTimings(flash, FlashColor, shake, amplitude, frequency, push);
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
