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

        // Static state survives when domain reload is off, so it is cleared on every Play mode start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Current = null;
        }

        public static void Register(Transform target)
        {
            Current = target;
        }

        /// <summary>Clears <see cref="Current"/> only when it is <paramref name="target"/>.</summary>
        public static void Unregister(Transform target)
        {
            if (Current == target)
            {
                Current = null;
            }
        }
    }
}
