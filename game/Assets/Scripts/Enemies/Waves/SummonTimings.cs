using System.Collections.Generic;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// Immutable snapshot of the summon tunables, built from <see cref="SummonConfig"/>, so EditMode tests
    /// construct it without assets.
    /// </summary>
    public sealed class SummonTimings
    {
        public SummonTimings(float summonTime, float fadeTime, float circleRadius)
        {
            SummonTime = summonTime;
            FadeTime = fadeTime;
            CircleRadius = circleRadius;
        }

        /// <summary>Seconds between a wave starting (circles appear) and its enemies appearing.</summary>
        public float SummonTime { get; }

        /// <summary>Seconds a circle takes to fade out after its enemy appears.</summary>
        public float FadeTime { get; }

        /// <summary>Metres, radius of the circle on the floor.</summary>
        public float CircleRadius { get; }

        /// <summary>
        /// Returns a copy in which a negative or NaN time is 0, adding an error naming each bad field to
        /// <paramref name="errors"/>. <paramref name="enabled"/> is false when summoning cannot run: no circle prefab,
        /// or a radius that is not above 0. The spawner then spawns without circles.
        /// </summary>
        public SummonTimings Sanitize(bool hasCirclePrefab, List<string> errors, out bool enabled)
        {
            enabled = true;
            if (!hasCirclePrefab)
            {
                errors.Add("summon config has no circle prefab; enemies spawn without a summon.");
                enabled = false;
            }

            if (!(CircleRadius > 0f))
            {
                errors.Add($"summon config circle radius must be above 0 (was {CircleRadius}); enemies spawn without a summon.");
                enabled = false;
            }

            float summon = FixTime(SummonTime, "summon time", errors);
            float fade = FixTime(FadeTime, "fade time", errors);
            return new SummonTimings(summon, fade, CircleRadius);
        }

        private static float FixTime(float value, string field, List<string> errors)
        {
            if (value >= 0f)
            {
                return value;
            }

            errors.Add($"summon config {field} must not be negative or NaN (was {value}); using 0.");
            return 0f;
        }
    }
}
