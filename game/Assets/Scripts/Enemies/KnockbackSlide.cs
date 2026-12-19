using System;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# push-back: covers a distance over a duration with an ease-out (fast at first, settling at the
    /// end). <see cref="Tick"/> returns the metres to move this frame, so the sum over the slide is exactly the
    /// distance whatever the frame times. A new <see cref="Start"/> replaces the running slide.
    /// </summary>
    public sealed class KnockbackSlide
    {
        private float _distance;
        private float _seconds;
        private float _elapsed;
        private float _covered;

        public bool IsActive { get; private set; }

        /// <summary>Starts a slide of <paramref name="distance"/> metres over <paramref name="seconds"/>. Non-positive values start nothing.</summary>
        public void Start(float distance, float seconds)
        {
            if (!(distance > 0f) || !(seconds > 0f))
            {
                IsActive = false;
                return;
            }

            _distance = distance;
            _seconds = seconds;
            _elapsed = 0f;
            _covered = 0f;
            IsActive = true;
        }

        /// <summary>Advances by <paramref name="deltaTime"/> and returns the metres to move now (0 when inactive or paused).</summary>
        public float Tick(float deltaTime)
        {
            if (!IsActive || !(deltaTime > 0f))
            {
                return 0f;
            }

            _elapsed = Math.Min(_elapsed + deltaTime, _seconds);
            float t = _elapsed / _seconds;
            float target = _distance * (1f - (1f - t) * (1f - t));
            float step = target - _covered;
            _covered = target;
            if (_elapsed >= _seconds)
            {
                IsActive = false;
            }

            return step;
        }

        public void Stop()
        {
            IsActive = false;
        }
    }
}
