using System;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# flash envelope: <see cref="Weight"/> goes from 1 to 0 linearly over the flash time.
    /// A new <see cref="Trigger"/> restarts it at full strength. A flash time of 0 never activates.
    /// </summary>
    public sealed class HitFlash
    {
        private readonly HitFeedbackTimings _timings;
        private float _elapsed;

        public HitFlash(HitFeedbackTimings timings)
        {
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
        }

        public bool IsActive { get; private set; }

        /// <summary>Glow strength from 1 (just hit) to 0 (finished or inactive).</summary>
        public float Weight => IsActive ? 1f - _elapsed / _timings.FlashSeconds : 0f;

        /// <summary>Starts or restarts the flash at full strength.</summary>
        public void Trigger()
        {
            if (!(_timings.FlashSeconds > 0f))
            {
                return;
            }

            IsActive = true;
            _elapsed = 0f;
        }

        /// <summary>Advances the flash. Does nothing when it is not active.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsActive)
            {
                return;
            }

            _elapsed += deltaTime > 0f ? deltaTime : 0f;
            if (_elapsed >= _timings.FlashSeconds)
            {
                IsActive = false;
            }
        }
    }
}
