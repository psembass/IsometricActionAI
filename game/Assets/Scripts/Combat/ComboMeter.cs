using System;

namespace Game.Combat
{
    /// <summary>
    /// Plain C# rules of the combo meter: counts enemies damaged by the player, breaks when the player
    /// takes damage or when no enemy was damaged for <see cref="TimeoutSeconds"/>. Time comes in as a
    /// parameter, so the rules run without a clock or a scene.
    /// </summary>
    public sealed class ComboMeter
    {
        private float _lastHitTime;

        /// <param name="timeoutSeconds">Seconds without damaging an enemy after which the combo breaks. Must be above 0.</param>
        public ComboMeter(float timeoutSeconds)
        {
            if (!(timeoutSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), timeoutSeconds, "Combo timeout must be above 0.");
            }

            TimeoutSeconds = timeoutSeconds;
        }

        /// <summary>Raised with the new count whenever the count changes.</summary>
        public event Action<int> Changed;

        public float TimeoutSeconds { get; }

        /// <summary>Enemies damaged in the current combo. 0 when there is no combo.</summary>
        public int Count { get; private set; }

        /// <summary>Adds <paramref name="hits"/> enemies damaged at time <paramref name="now"/> and restarts the timeout.</summary>
        public void AddHits(int hits, float now)
        {
            if (hits <= 0)
            {
                return;
            }

            // A hit after the timeout starts a new combo, even if Tick did not run in between.
            if (Count > 0 && now - _lastHitTime >= TimeoutSeconds)
            {
                Count = 0;
            }

            _lastHitTime = now;
            SetCount(Count + hits);
        }

        /// <summary>Breaks the combo, e.g. when the player took damage.</summary>
        public void Break() => SetCount(0);

        /// <summary>Breaks the combo when the timeout has passed since the last hit.</summary>
        public void Tick(float now)
        {
            if (Count > 0 && now - _lastHitTime >= TimeoutSeconds)
            {
                SetCount(0);
            }
        }

        private void SetCount(int count)
        {
            if (count == Count)
            {
                return;
            }

            Count = count;
            Changed?.Invoke(count);
        }
    }
}
