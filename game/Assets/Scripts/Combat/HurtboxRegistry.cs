using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Maps colliders to their <see cref="Hurtbox"/>, so a physics overlap result is turned into a
    /// target with one dictionary lookup instead of a GetComponent call. Hurtboxes register in
    /// OnEnable and unregister in OnDisable.
    /// </summary>
    public static class HurtboxRegistry
    {
        private static readonly Dictionary<Collider, Hurtbox> Map = new Dictionary<Collider, Hurtbox>();

        // Static state survives when domain reload is off, so it is cleared on every Play mode start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Map.Clear();
        }

        public static void Register(Collider collider, Hurtbox hurtbox)
        {
            if (collider != null)
            {
                Map[collider] = hurtbox;
            }
        }

        public static void Unregister(Collider collider, Hurtbox hurtbox)
        {
            if (collider != null && Map.TryGetValue(collider, out Hurtbox current) && current == hurtbox)
            {
                Map.Remove(collider);
            }
        }

        /// <summary>Finds the hurtbox of a collider. A destroyed hurtbox counts as missing.</summary>
        public static bool TryGet(Collider collider, out Hurtbox hurtbox)
        {
            if (collider != null && Map.TryGetValue(collider, out hurtbox) && hurtbox != null)
            {
                return true;
            }

            hurtbox = null;
            return false;
        }
    }
}
