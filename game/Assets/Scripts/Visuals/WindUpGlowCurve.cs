using System;

namespace Game.Visuals
{
    /// <summary>
    /// Strength (0..1) of an enemy's wind-up glow from its wind-up progress: a quiet build-up that
    /// accelerates, then a full-strength flash over the last part of the wind-up, so the moment to
    /// dodge reads as a clear "now".
    /// </summary>
    public static class WindUpGlowCurve
    {
        /// <param name="progress">Wind-up progress, 0..1 (values outside are clamped).</param>
        /// <param name="buildUpMax">Strength reached at the end of the build-up, 0..1.</param>
        /// <param name="flashStart">Progress at which the full flash starts, 0..1.</param>
        public static float Evaluate(float progress, float buildUpMax, float flashStart)
        {
            if (float.IsNaN(progress) || progress <= 0f)
            {
                return 0f;
            }

            progress = Math.Min(1f, progress);
            buildUpMax = Math.Min(1f, Math.Max(0f, buildUpMax));
            if (flashStart <= 0f || progress >= flashStart)
            {
                return 1f;
            }

            float t = progress / flashStart;
            return buildUpMax * t * t;
        }
    }
}
