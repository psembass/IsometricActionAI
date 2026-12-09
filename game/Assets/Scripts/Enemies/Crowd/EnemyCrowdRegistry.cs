using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The living enemies around the player, so a circling enemy can keep its distance from the others without a
    /// scene search. Filled by <see cref="EnemyAi"/> while it is enabled (a dead enemy disables it).
    /// </summary>
    public static class EnemyCrowdRegistry
    {
        private static readonly List<Transform> Members = new List<Transform>();

        public static int Count => Members.Count;

        // Static state survives when domain reload is off, so it is cleared on every Play mode start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Members.Clear();

        public static void Register(Transform member)
        {
            if (member != null && !Members.Contains(member))
            {
                Members.Add(member);
            }
        }

        public static void Unregister(Transform member) => Members.Remove(member);

        /// <summary>Fills <paramref name="positions"/> with the position of every member except <paramref name="self"/>.</summary>
        public static void CollectOthers(Transform self, List<Vector3> positions)
        {
            positions.Clear();
            for (int i = Members.Count - 1; i >= 0; i--)
            {
                Transform t = Members[i];
                if (t == null)
                {
                    Members.RemoveAt(i);
                    continue;
                }

                if (t != self)
                {
                    positions.Add(t.position);
                }
            }
        }
    }
}
