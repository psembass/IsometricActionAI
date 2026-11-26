using System;

namespace Game.Enemies
{
    /// <summary>
    /// Immutable snapshot of the death timeline tunables, built from <see cref="EnemyDeathConfig"/>.
    /// <see cref="DeathSequence"/> only sees this type, so EditMode tests construct it without assets.
    /// </summary>
    public sealed class DeathTimings
    {
        public DeathTimings(float lingerSeconds, float sinkSeconds, float sinkDistance)
        {
            LingerSeconds = lingerSeconds;
            SinkSeconds = sinkSeconds;
            SinkDistance = sinkDistance;
        }

        /// <summary>Time the body stays in place after death.</summary>
        public float LingerSeconds { get; }

        /// <summary>Time the body takes to sink after the linger.</summary>
        public float SinkSeconds { get; }

        /// <summary>Metres the body sinks straight down.</summary>
        public float SinkDistance { get; }

        /// <summary>
        /// Returns a copy in which every negative or NaN field is 0, so a misconfigured death still
        /// removes the body. <paramref name="error"/> names the first bad field, or is null when all are valid.
        /// </summary>
        public DeathTimings Sanitize(out string error)
        {
            error = null;
            float linger = Fix(LingerSeconds, "Linger seconds", ref error);
            float sink = Fix(SinkSeconds, "Sink seconds", ref error);
            float distance = Fix(SinkDistance, "Sink distance", ref error);
            return error == null ? this : new DeathTimings(linger, sink, distance);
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
