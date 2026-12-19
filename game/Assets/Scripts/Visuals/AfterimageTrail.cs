using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Timing for a trail of afterimages: decides when a new ghost is captured and how faded
    /// each one is. Ghosts live in a fixed ring of slots; a new ghost reuses the oldest slot.
    /// The first ghost is captured the moment emitting starts, then one every interval.
    /// Plain C#: time is passed in.
    /// </summary>
    public sealed class AfterimageTrail
    {
        private readonly float[] _spawnTime;
        private readonly float _interval;
        private readonly float _lifetime;
        private int _next;
        private float _lastSpawn;
        private bool _wasEmitting;

        public AfterimageTrail(int capacity, float interval, float lifetime)
        {
            Capacity = Mathf.Max(1, capacity);
            _interval = Mathf.Max(0.001f, interval);
            _lifetime = Mathf.Max(0.001f, lifetime);
            _spawnTime = new float[Capacity];
            Clear();
        }

        public int Capacity { get; }

        /// <summary>Slots needed so a ghost never gets reused before it has faded out.</summary>
        public static int CapacityFor(float interval, float lifetime) =>
            Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0.001f, lifetime) / Mathf.Max(0.001f, interval)) + 1);

        /// <summary>
        /// Advances the trail. Returns the slot the caller should capture a ghost into this
        /// frame, or -1 when no ghost is due.
        /// </summary>
        public int Tick(float now, bool emitting)
        {
            bool due = emitting && (!_wasEmitting || now - _lastSpawn >= _interval - 0.0001f);
            _wasEmitting = emitting;
            if (!due)
            {
                return -1;
            }

            int slot = _next;
            _next = (_next + 1) % Capacity;
            _spawnTime[slot] = now;
            _lastSpawn = now;
            return slot;
        }

        /// <summary>1 for a ghost captured now, falling to 0 at the end of its lifetime; 0 for an empty slot.</summary>
        public float Fade(int slot, float now)
        {
            float age = now - _spawnTime[slot];
            if (age < 0f || age >= _lifetime)
            {
                return 0f;
            }

            return 1f - age / _lifetime;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
            {
                _spawnTime[i] = float.NegativeInfinity;
            }

            _next = 0;
            _wasEmitting = false;
        }
    }
}
