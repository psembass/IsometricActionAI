using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Trauma-based screen shake. Hits add trauma (0..1), trauma decays linearly, and the
    /// offset grows with trauma squared, so small hits barely move the view while heavy
    /// ones kick hard. Plain C#: advanced with an explicit delta time.
    /// </summary>
    public sealed class TraumaShake
    {
        private readonly float _maxOffset;
        private readonly float _decayPerSecond;
        private readonly float _frequency;
        private readonly float _seed;
        private float _time;

        public TraumaShake(float maxOffset, float decayPerSecond, float frequency, float seed = 0f)
        {
            _maxOffset = Mathf.Max(0f, maxOffset);
            _decayPerSecond = Mathf.Max(0f, decayPerSecond);
            _frequency = Mathf.Max(0f, frequency);
            _seed = seed;
        }

        /// <summary>Current trauma, 0..1.</summary>
        public float Trauma { get; private set; }

        public bool IsActive => Trauma > 0f;

        /// <summary>Adds trauma, clamped to 1. Negative amounts are ignored.</summary>
        public void Add(float amount)
        {
            if (amount > 0f)
            {
                Trauma = Mathf.Min(1f, Trauma + amount);
            }
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _time += deltaTime;
            Trauma = Mathf.Max(0f, Trauma - _decayPerSecond * deltaTime);
        }

        /// <summary>Screen-plane offset (x right, y up) in world units for this moment.</summary>
        public Vector2 Offset
        {
            get
            {
                if (!IsActive)
                {
                    return Vector2.zero;
                }

                float magnitude = _maxOffset * Trauma * Trauma;
                float t = _time * _frequency;
                float x = Mathf.PerlinNoise(_seed, t) * 2f - 1f;
                float y = Mathf.PerlinNoise(_seed + 31.7f, t) * 2f - 1f;
                return new Vector2(x, y) * magnitude;
            }
        }
    }
}
