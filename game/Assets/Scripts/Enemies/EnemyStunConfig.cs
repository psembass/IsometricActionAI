using Game.Combat.Moves;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Designer-editable stun and knockback tuning of one enemy type (Assets/Data/Combat/Orc*StunConfig.asset).
    /// Validated at startup by <see cref="EnemyStunSettings.Sanitize"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy Stun Config", fileName = "EnemyStunConfig")]
    public sealed class EnemyStunConfig : ScriptableObject
    {
        [Tooltip("Multiplies the stun time of every player attack that hits this enemy. 1 takes the full stun, 0.5 half of it, 0 is never stunned.")]
        [SerializeField, Min(0f)] private float stunScale = 1f;

        [Tooltip("Seconds after a stun ends before this enemy may start a swing. Its AI runs meanwhile (it can turn and chase). A swing cooldown with more time left is not shortened. 0 means it may swing at once.")]
        [SerializeField, Min(0f)] private float postStunDelaySeconds;

        [Tooltip("Resistance to knockback: multiplies the push distance of every player attack that hits this enemy. 1 takes the full push, 0.5 half of it (a heavy enemy), 0 is never pushed. The push keeps the attack's duration, so a heavy enemy also slides slower.")]
        [SerializeField, Min(0f)] private float knockbackScale = 1f;

        [Header("Airborne (launcher-juggle)")]
        [Tooltip("Multiplies the launch height of every player attack that launches this enemy. 1 takes the full height, 0 is never launched.")]
        [SerializeField, Min(0f)] private float launchScale = 1f;

        [Tooltip("Frames at 60 fps a launch takes to reach its height. It eases out: fast at first, slowing at the top. Must be greater than zero.")]
        [SerializeField, Min(1)] private int launchRiseFrames = EnemyStunSettings.DefaultLaunchRiseFrames;

        [Tooltip("Frames at 60 fps a launched enemy hangs at the top before it falls. 0 means it falls at once.")]
        [SerializeField, Min(0)] private int launchHangFrames = EnemyStunSettings.DefaultLaunchHangFrames;

        [Tooltip("Gravity of an airborne enemy's fall in m/s². Must be greater than zero.")]
        [SerializeField, Min(0.01f)] private float fallGravity = EnemyStunSettings.DefaultFallGravity;

        [Tooltip("Meters per second a slam (the plunge) drives an airborne enemy down. Must be greater than zero.")]
        [SerializeField, Min(0.01f)] private float slamSpeed = EnemyStunSettings.DefaultSlamSpeed;

        [Tooltip("Frames at 60 fps the enemy stays stunned after an airborne enemy lands. 0 means it acts at once.")]
        [SerializeField, Min(0)] private int landingStunFrames = EnemyStunSettings.DefaultLandingStunFrames;

        public EnemyStunSettings ToSettings() => new EnemyStunSettings(
            stunScale, postStunDelaySeconds, knockbackScale, new AirborneSettings(
                launchScale,
                FrameTime.ToSeconds(launchRiseFrames),
                FrameTime.ToSeconds(launchHangFrames),
                fallGravity,
                slamSpeed,
                FrameTime.ToSeconds(landingStunFrames)));
    }
}
