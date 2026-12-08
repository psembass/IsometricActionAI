using Game.Combat.Moves;
using UnityEngine;

namespace Game.Throwaway
{
    /// <summary>Throwaway task 1.2 check: shows how <see cref="MoveData"/> serializes in the Inspector. Delete after checking, never commit.</summary>
    [CreateAssetMenu(menuName = "Throwaway/MoveData Probe")]
    public sealed class MoveDataProbe : ScriptableObject
    {
        public MoveData move = new MoveData();
    }
}
