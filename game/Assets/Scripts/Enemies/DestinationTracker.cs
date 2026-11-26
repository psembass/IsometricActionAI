using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Decides when a chasing enemy needs a new path: on the first call after a reset, and afterwards only when
    /// the target has moved more than the threshold from the last destination sent.
    /// </summary>
    public sealed class DestinationTracker
    {
        private readonly float _thresholdSqr;
        private bool _hasDestination;
        private Vector3 _last;

        public DestinationTracker(float repathDistance)
        {
            float d = repathDistance > 0f ? repathDistance : 0f;
            _thresholdSqr = d * d;
        }

        /// <summary>True when the caller should send <paramref name="target"/> as the new destination (and it is recorded).</summary>
        public bool ShouldRepath(Vector3 target)
        {
            if (_hasDestination && (target - _last).sqrMagnitude <= _thresholdSqr)
            {
                return false;
            }

            _hasDestination = true;
            _last = target;
            return true;
        }

        /// <summary>The next call repaths.</summary>
        public void Reset() => _hasDestination = false;
    }
}
