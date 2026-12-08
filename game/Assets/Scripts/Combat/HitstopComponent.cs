using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Gives a character its <see cref="HitstopClock"/>. The component that ticks the character's move
    /// (<see cref="PlayerCombat"/>, the enemy attack) filters its time through the clock.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitstopComponent : MonoBehaviour
    {
        public HitstopClock Clock { get; } = new HitstopClock();
    }
}
