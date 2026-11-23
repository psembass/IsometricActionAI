using UnityEngine;

namespace Game.Combat
{
    /// <summary>Designer-editable health tunables. One asset per entity kind (player, grunt, elite, dummy).</summary>
    [CreateAssetMenu(menuName = "Game/Health Config")]
    public sealed class HealthConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int maxHp = 100;

        public int MaxHp => maxHp;
    }
}
