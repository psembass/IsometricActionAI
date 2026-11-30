using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Designer-editable stun tuning of one enemy type (Assets/Data/Combat/Orc*StunConfig.asset).
    /// Validated at startup by <see cref="EnemyStunSettings.Sanitize"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy Stun Config", fileName = "EnemyStunConfig")]
    public sealed class EnemyStunConfig : ScriptableObject
    {
        [Tooltip("Multiplies the stun time of every player attack that hits this enemy. 1 takes the full stun, 0.5 half of it, 0 is never stunned.")]
        [SerializeField, Min(0f)] private float stunScale = 1f;

        [Tooltip("Seconds after a stun ends before this enemy may start a swing. Its AI runs meanwhile (it can turn and chase). A swing cooldown with more time left is not shortened. 0 means it may swing at once.")]
        [SerializeField, Min(0f)] private float postStunDelaySeconds;

        public EnemyStunSettings ToSettings() => new EnemyStunSettings(stunScale, postStunDelaySeconds);
    }
}
