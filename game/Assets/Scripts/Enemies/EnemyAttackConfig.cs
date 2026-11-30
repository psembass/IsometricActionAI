using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Designer-editable swing tuning of one enemy type (Assets/Data/Combat/Orc*AttackConfig.asset).
    /// Validated at startup by <see cref="EnemyAttackSettings.Sanitize"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy Attack Config", fileName = "EnemyAttackConfig")]
    public sealed class EnemyAttackConfig : ScriptableObject
    {
        private const string ClipLengthHint = " Keep wind-up + hit window + recovery equal to the length of this enemy's Attack clip.";

        [Tooltip("HP removed from the player by one hit of the swing. At least 1.")]
        [SerializeField, Min(1)] private int damage = 10;

        [Tooltip("Seconds from the start of the swing (and of the Attack animation) until the hit window opens. This is the telegraph; at least 0.25 s." + ClipLengthHint)]
        [SerializeField, Min(0f)] private float windUp = 0.5f;

        [Tooltip("Seconds the hit window stays open. Only during this time can the swing deal damage." + ClipLengthHint)]
        [SerializeField, Min(0f)] private float hitWindow = 0.1f;

        [Tooltip("Seconds after the hit window before the swing ends. The enemy stays planted and does not turn until then." + ClipLengthHint)]
        [SerializeField, Min(0f)] private float recovery = 0.5f;

        [Tooltip("Seconds after the swing ends before the next swing may start. The enemy idles and turns to face the player meanwhile.")]
        [SerializeField, Min(0f)] private float cooldown = 1f;

        [Tooltip("Centre of the hitbox in the enemy's local space (metres; +Z is forward).")]
        [SerializeField] private Vector3 hitboxCenter = new Vector3(0f, 1f, 1f);

        [Tooltip("Full size of the hitbox in the enemy's local space (metres). Must be greater than 0 on every axis. Its front edge (centre Z + size Z / 2) must reach the AI config's attack range and no more than 0.5 m beyond it.")]
        [SerializeField] private Vector3 hitboxSize = new Vector3(1.2f, 1.6f, 1.6f);

        [Tooltip("A swing starts only when the angle between the enemy's facing and the direction to the player is at or below this (degrees).")]
        [SerializeField, Min(0f)] private float startFacingToleranceDegrees = 20f;

        [Tooltip("Seconds a hit of this swing stuns the player. 0 means no stun. Must stay shorter than recovery + cooldown + wind-up, so the player is never stunned back to back.")]
        [SerializeField, Min(0f)] private float playerStunSeconds;

        public EnemyAttackSettings ToSettings() => new EnemyAttackSettings(
            damage, windUp, hitWindow, recovery, cooldown, hitboxCenter, hitboxSize, startFacingToleranceDegrees,
            playerStunSeconds);
    }
}
