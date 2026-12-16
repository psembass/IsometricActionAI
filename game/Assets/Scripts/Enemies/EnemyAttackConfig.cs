using System.Collections.Generic;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Designer-editable swing tuning of one enemy type (Assets/Data/Combat/Orc*AttackConfig.asset).
    /// The swing is frame data at 60 fps. Validated at startup by <see cref="EnemyAttackSettings.Sanitize"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy Attack Config", fileName = "EnemyAttackConfig")]
    public sealed class EnemyAttackConfig : ScriptableObject
    {
        [Tooltip("HP removed from the player by one hit of the swing. At least 1.")]
        [SerializeField, Min(1)] private int damage = 10;

        [Tooltip("The swing as frame data (60 fps). Startup is the wind-up (the telegraph; at least 15 frames), active is the hit window's length and recovery follows it. Windows are phase points, so they follow the phase lengths. The Hit window must lie inside the active phase. Keep startup + active + recovery equal to the length of this enemy's Attack clip.")]
        [SerializeField] private MoveData swing = new MoveData
        {
            startupFrames = 30,
            activeFrames = 6,
            recoveryFrames = 30,
            windows = new List<MoveWindow> { MoveWindow.Phase(MoveWindowType.Hit, MovePointPhase.Active) },
        };

        [Tooltip("Frames after the swing ends before the next swing may start. The enemy idles and turns to face the player meanwhile.")]
        [SerializeField, Min(0)] private int cooldownFrames = 60;

        [Tooltip("Centre of the hitbox in the enemy's local space (metres; +Z is forward).")]
        [SerializeField] private Vector3 hitboxCenter = new Vector3(0f, 1f, 1f);

        [Tooltip("Full size of the hitbox in the enemy's local space (metres). Must be greater than 0 on every axis. Its front edge (centre Z + size Z / 2) must reach the AI config's attack range and no more than 0.5 m beyond it.")]
        [SerializeField] private Vector3 hitboxSize = new Vector3(1.2f, 1.6f, 1.6f);

        [Tooltip("A swing starts only when the angle between the enemy's facing and the direction to the player is at or below this (degrees).")]
        [SerializeField, Min(0f)] private float startFacingToleranceDegrees = 20f;

        [Tooltip("Frames a hit of this swing stuns the player. 0 means no stun. Must stay shorter than recovery + cooldown + wind-up, so the player is never stunned back to back.")]
        [SerializeField, Min(0)] private int playerStunFrames;

        public EnemyAttackSettings ToSettings() => new EnemyAttackSettings(
            damage, swing, cooldownFrames, hitboxCenter, hitboxSize, startFacingToleranceDegrees, playerStunFrames);
    }
}
