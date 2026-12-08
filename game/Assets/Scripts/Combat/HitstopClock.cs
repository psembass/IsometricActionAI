using System;

namespace Game.Combat
{
    /// <summary>
    /// One character's hitstop as plain C#: while it runs, <see cref="Filter"/> swallows the game time, so
    /// whatever is ticked with the result stands still. Overlapping hitstops do not add up.
    /// </summary>
    public sealed class HitstopClock
    {
        // Absorbs float rounding when a hitstop is consumed by many small ticks.
        private const float Epsilon = 1e-6f;

        private float _remaining;

        public bool IsActive => _remaining > 0f;

        /// <summary>Seconds of hitstop left.</summary>
        public float Remaining => _remaining;

        /// <summary>Freezes for <paramref name="seconds"/>, or for the running remainder when that is longer.</summary>
        public void Begin(float seconds)
        {
            if (seconds > _remaining)
            {
                _remaining = seconds;
            }
        }

        /// <summary>
        /// Takes the hitstop out of <paramref name="deltaTime"/> and returns what is left for the character.
        /// Zero, negative or NaN (pause) counts nothing down and returns 0.
        /// </summary>
        public float Filter(float deltaTime)
        {
            if (!(deltaTime > 0f))
            {
                return 0f;
            }

            if (_remaining <= 0f)
            {
                return deltaTime;
            }

            float used = Math.Min(_remaining, deltaTime);
            _remaining -= used;
            if (_remaining <= Epsilon)
            {
                _remaining = 0f;
            }

            float left = deltaTime - used;
            return left <= Epsilon ? 0f : left;
        }

        /// <summary>
        /// Share of this frame the character's animator may play: the filtered time over the real time. While
        /// paused it is 0 during a hitstop and 1 otherwise.
        /// </summary>
        public float TimeScaleFor(float deltaTime, float filteredDeltaTime)
        {
            return deltaTime > 0f ? filteredDeltaTime / deltaTime : IsActive ? 0f : 1f;
        }
    }
}
