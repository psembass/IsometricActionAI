using System;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# stun countdown of one enemy. A new stun never shortens the one running: it sets the
    /// remaining time to the longer of the two. A non-positive delta time pauses it, so a stun does not
    /// run out while the time scale is 0.
    /// </summary>
    public sealed class EnemyStunTimer
    {
        /// <summary>Seconds of stun left. 0 when not stunned.</summary>
        public float Remaining { get; private set; }

        public bool IsStunned => Remaining > 0f;

        /// <summary>Raised once when a running stun counts down to 0. Not raised by <see cref="Stop"/>.</summary>
        public event Action Ended;

        /// <summary>Starts or extends the stun to at least <paramref name="seconds"/>. Zero, negative and NaN do nothing.</summary>
        public void Apply(float seconds)
        {
            if (seconds > Remaining)
            {
                Remaining = seconds;
            }
        }

        public void Tick(float deltaTime)
        {
            if (!IsStunned || !(deltaTime > 0f))
            {
                return;
            }

            Remaining -= deltaTime;
            if (Remaining <= 0f)
            {
                Remaining = 0f;
                Ended?.Invoke();
            }
        }

        /// <summary>Ends the stun with no <see cref="Ended"/> event (death).</summary>
        public void Stop() => Remaining = 0f;
    }
}
