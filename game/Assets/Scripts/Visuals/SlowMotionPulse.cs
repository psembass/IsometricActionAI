using System;

namespace Game.Visuals
{
    /// <summary>
    /// Plain C# time-scale envelope for a slow-motion beat: a delay at full speed (so a hitstop plays out
    /// first), a hold at a low scale, then a smooth recovery to 1. Ticked with unscaled time; the adapter
    /// writes <see cref="Scale"/> to the global time scale. A trigger during a running pulse restarts it, but
    /// skips the delay when the slow part has already begun, so time never speeds up between two triggers.
    /// </summary>
    public sealed class SlowMotionPulse
    {
        private float _delay;
        private float _hold;
        private float _recover;
        private float _slowScale = 1f;
        private float _elapsed;

        /// <summary>True from a trigger until the recovery ends.</summary>
        public bool IsActive { get; private set; }

        /// <summary>The time scale now: 1 when inactive or in the delay, the slow scale in the hold, then rising to 1.</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>
        /// Starts a pulse. Negative or NaN times count as 0 and the scale is clamped to 0..1. A pulse with no hold
        /// and no recovery, or with a scale of 1, does nothing.
        /// </summary>
        public void Trigger(float delaySeconds, float slowScale, float holdSeconds, float recoverSeconds)
        {
            float scale = slowScale >= 0f ? Math.Min(slowScale, 1f) : 0f;
            float hold = holdSeconds > 0f ? holdSeconds : 0f;
            float recover = recoverSeconds > 0f ? recoverSeconds : 0f;
            if (scale >= 1f || (hold <= 0f && recover <= 0f))
            {
                return;
            }

            bool alreadySlow = IsActive && _elapsed >= _delay;
            _delay = alreadySlow ? 0f : (delaySeconds > 0f ? delaySeconds : 0f);
            _slowScale = alreadySlow ? Math.Min(scale, Scale) : scale;
            _hold = hold;
            _recover = recover;
            _elapsed = 0f;
            IsActive = true;
            Scale = Evaluate();
        }

        /// <summary>Advances by <paramref name="unscaledDeltaTime"/> real seconds and returns <see cref="Scale"/>.</summary>
        public float Tick(float unscaledDeltaTime)
        {
            if (!IsActive)
            {
                return Scale;
            }

            if (unscaledDeltaTime > 0f)
            {
                _elapsed += unscaledDeltaTime;
            }

            if (_elapsed >= _delay + _hold + _recover)
            {
                IsActive = false;
                Scale = 1f;
                return Scale;
            }

            Scale = Evaluate();
            return Scale;
        }

        /// <summary>Ends the pulse at once, back to full speed.</summary>
        public void Stop()
        {
            IsActive = false;
            Scale = 1f;
        }

        private float Evaluate()
        {
            if (_elapsed < _delay)
            {
                return 1f;
            }

            float t = _elapsed - _delay;
            if (t < _hold || _recover <= 0f)
            {
                return _slowScale;
            }

            float k = Math.Min((t - _hold) / _recover, 1f);
            float smooth = k * k * (3f - 2f * k);
            return _slowScale + (1f - _slowScale) * smooth;
        }
    }
}
