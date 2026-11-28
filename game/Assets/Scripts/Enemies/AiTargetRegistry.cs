using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The one transform enemies chase (the latest registered, null when none). Filled by <see cref="AiTarget"/>,
    /// so enemies, including spawned ones, find the player without a scene search.
    /// </summary>
    public static class AiTargetRegistry
    {
        public static Transform Current { get; private set; }

        /// <summary>Health of <see cref="Current"/>, or null when it has none. Enemies treat a dead one as no target.</summary>
        public static HealthComponent CurrentHealth { get; private set; }

        // Static state survives when domain reload is off, so it is cleared on every Play mode start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Current = null;
            CurrentHealth = null;
        }

        public static void Register(Transform target, HealthComponent health = null)
        {
            Current = target;
            CurrentHealth = health;
        }

        /// <summary>Clears <see cref="Current"/> and its health only when it is <paramref name="target"/>.</summary>
        public static void Unregister(Transform target)
        {
            if (Current == target)
            {
                Current = null;
                CurrentHealth = null;
            }
        }
    }
}
