using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable player stun tuning (Assets/Data/Combat/PlayerStunConfig.asset). How long each
    /// enemy swing stuns the player is set on that enemy's attack config.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Player Stun Config", fileName = "PlayerStunConfig")]
    public sealed class PlayerStunConfig : ScriptableObject
    {
        [Tooltip("The longest any stun on the player may last, whatever the enemy asks for. 0 means the player is never stunned.")]
        [SerializeField, Min(0f)] private float maxStunSeconds = 0.6f;

        [Tooltip("After a stun ends the player cannot be stunned again for this long (hits still deal damage). Keeps two orcs from chaining stuns. Keep it at least as long as the longest stun.")]
        [SerializeField, Min(0f)] private float immunitySeconds = 1f;

        [Tooltip("Seconds the crossfade into the Hit animation takes.")]
        [SerializeField, Min(0f)] private float hitCrossfadeSeconds = 0.05f;

        [Tooltip("After any hit that leaves the player alive, no other hit lands for this many seconds, so two orcs cannot hit at the same moment. 0 turns it off.")]
        [SerializeField, Min(0f)] private float postHitInvulnerabilitySeconds = 0.5f;

        public PlayerStunSettings ToSettings() =>
            new PlayerStunSettings(maxStunSeconds, immunitySeconds, hitCrossfadeSeconds, postHitInvulnerabilitySeconds);
    }
}
