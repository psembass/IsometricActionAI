using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Ring buffer of blade samples (base and tip positions with a timestamp) that builds a
    /// ribbon for a weapon trail. Samples older than the lifetime drop out. Between samples
    /// the ribbon is smoothed with Catmull-Rom, so a fast swing sampled at 30-60 fps still
    /// reads as an arc. Plain C#: time is passed in, output goes to caller-owned arrays.
    /// UVs: x = age (0 newest, 1 oldest), y = 0 at the base, 1 at the tip.
    /// </summary>
    public sealed class BladeTrailBuffer
    {
        private readonly Vector3[] _base;
        private readonly Vector3[] _tip;
        private readonly float[] _time;
        private readonly float _lifetime;
        private int _start;

        public BladeTrailBuffer(int capacity, float lifetime)
        {
            Capacity = Mathf.Max(2, capacity);
            _lifetime = Mathf.Max(0.0001f, lifetime);
            _base = new Vector3[Capacity];
            _tip = new Vector3[Capacity];
            _time = new float[Capacity];
        }

        public int Capacity { get; }

        /// <summary>Number of samples held, oldest first.</summary>
        public int Count { get; private set; }

        /// <summary>Most vertices <see cref="Build"/> can write for a given subdivision count.</summary>
        public int MaxVertices(int subdivisions) => (((Capacity - 1) * Mathf.Max(1, subdivisions)) + 1) * 2;

        /// <summary>Adds a sample; when full, the oldest one is dropped.</summary>
        public void Add(Vector3 basePosition, Vector3 tipPosition, float time)
        {
            int index;
            if (Count < Capacity)
            {
                index = (_start + Count) % Capacity;
                Count++;
            }
            else
            {
                index = _start;
                _start = (_start + 1) % Capacity;
            }

            _base[index] = basePosition;
            _tip[index] = tipPosition;
            _time[index] = time;
        }

        /// <summary>Drops samples older than the lifetime.</summary>
        public void Prune(float now)
        {
            while (Count > 0 && now - _time[_start] > _lifetime)
            {
                _start = (_start + 1) % Capacity;
                Count--;
            }
        }

        public void Clear()
        {
            _start = 0;
            Count = 0;
        }

        /// <summary>
        /// Writes the ribbon as vertex pairs (base, tip) from newest to oldest and returns the
        /// vertex count. Fewer than two samples give 0. Arrays must hold
        /// <see cref="MaxVertices"/> entries.
        /// </summary>
        public int Build(float now, int subdivisions, Vector3[] vertices, Vector2[] uvs)
        {
            if (Count < 2)
            {
                return 0;
            }

            subdivisions = Mathf.Max(1, subdivisions);
            int written = 0;

            // Walk segments newest -> oldest. Sample i is the i-th newest.
            for (int i = 0; i < Count - 1; i++)
            {
                int steps = i == Count - 2 ? subdivisions + 1 : subdivisions;
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)subdivisions;
                    Vector3 b = CatmullRom(_base, i, t);
                    Vector3 tip = CatmullRom(_tip, i, t);
                    float sampleTime = Mathf.Lerp(TimeAt(i), TimeAt(i + 1), t);
                    float age = Mathf.Clamp01((now - sampleTime) / _lifetime);

                    vertices[written] = b;
                    uvs[written] = new Vector2(age, 0f);
                    vertices[written + 1] = tip;
                    uvs[written + 1] = new Vector2(age, 1f);
                    written += 2;
                }
            }

            return written;
        }

        private int IndexOfNewest(int i) => (_start + Count - 1 - i) % Capacity;

        private float TimeAt(int i) => _time[IndexOfNewest(i)];

        private Vector3 PointAt(Vector3[] points, int i)
        {
            i = Mathf.Clamp(i, 0, Count - 1);
            return points[IndexOfNewest(i)];
        }

        // Segment from newest-index i to i + 1, neighbours clamped at the ends.
        private Vector3 CatmullRom(Vector3[] points, int i, float t)
        {
            Vector3 p0 = PointAt(points, i - 1);
            Vector3 p1 = PointAt(points, i);
            Vector3 p2 = PointAt(points, i + 1);
            Vector3 p3 = PointAt(points, i + 2);
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
