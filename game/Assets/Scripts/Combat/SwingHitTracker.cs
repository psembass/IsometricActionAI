using System.Collections.Generic;

namespace Game.Combat
{
    /// <summary>
    /// Remembers which targets the current swing has already hit, so each is damaged at most once per
    /// swing. Keyed by <see cref="Health"/>, so several colliders of one object count as one target.
    /// The set is reused and never reallocated.
    /// </summary>
    public sealed class SwingHitTracker
    {
        private readonly HashSet<Health> _hit = new HashSet<Health>();
        private int _swingId;

        /// <summary>Starts tracking <paramref name="swingId"/>. Clears the set only when the id changed.</summary>
        public void Begin(int swingId)
        {
            if (swingId == _swingId)
            {
                return;
            }

            _swingId = swingId;
            _hit.Clear();
        }

        /// <summary>Returns true the first time a target is marked in this swing, false afterwards.</summary>
        public bool TryMark(Health target)
        {
            return target != null && _hit.Add(target);
        }
    }
}
