using UnityEngine;

namespace Game.Movement
{
    /// <summary>
    /// Designer-editable dash and jump tuning. The player's instance is
    /// Assets/Data/Movement/PlayerMobilityConfig.asset. Defaults come from <see cref="MobilityTimings"/>
    /// and are play-testing starting points.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Mobility Config", fileName = "MobilityConfig")]
    public sealed class MobilityConfig : ScriptableObject
    {
        [Header("Dash")]
        [Tooltip("Meters covered along the dash direction, at any stick deflection.")]
        [SerializeField, Min(0f)] private float dashDistance = MobilityTimings.DefaultDashDistance;

        [Tooltip("Seconds the dash's movement lasts. Must be greater than zero.")]
        [SerializeField, Min(0f)] private float dashDuration = MobilityTimings.DefaultDashDuration;

        [Tooltip("Seconds the player stands still after the dash. An attack, dash or jump press cuts it.")]
        [SerializeField, Min(0f)] private float dashRecovery = MobilityTimings.DefaultDashRecovery;

        [Tooltip("Seconds after the dash starts at which invulnerability begins.")]
        [SerializeField, Min(0f)] private float invulnerabilityStart = MobilityTimings.DefaultInvulnerabilityStart;

        [Tooltip("Seconds after the dash starts at which invulnerability ends. Must not exceed the dash duration.")]
        [SerializeField, Min(0f)] private float invulnerabilityEnd = MobilityTimings.DefaultInvulnerabilityEnd;

        [Tooltip("Seconds after the dash's movement ends before another dash may start.")]
        [SerializeField, Min(0f)] private float dashCooldown = MobilityTimings.DefaultDashCooldown;

        [SerializeField, Min(0f)] private float dashCrossfadeSeconds = MobilityTimings.DefaultDashCrossfade;

        [Header("Jump")]
        [Tooltip("Meters from the takeoff point to the feet at the apex. Must be greater than zero.")]
        [SerializeField, Min(0f)] private float jumpHeight = MobilityTimings.DefaultJumpHeight;

        [Tooltip("Seconds of landing after touchdown, during which the player does not move.")]
        [SerializeField, Min(0f)] private float landingDuration = MobilityTimings.DefaultLandingDuration;

        [SerializeField, Min(0f)] private float jumpCrossfadeSeconds = MobilityTimings.DefaultJumpCrossfade;
        [SerializeField, Min(0f)] private float landCrossfadeSeconds = MobilityTimings.DefaultLandCrossfade;

        [Header("Plunge (attack in the air)")]
        [Tooltip("Seconds the player hangs in the overhead pose before diving.")]
        [SerializeField, Min(0f)] private float plungeHangSeconds = MobilityTimings.DefaultPlungeHang;
        [Tooltip("Downward speed of the dive, m/s. Must be greater than zero.")]
        [SerializeField, Min(0f)] private float plungeSpeed = MobilityTimings.DefaultPlungeSpeed;

        /// <summary>
        /// Builds the immutable snapshot the state machine runs on. <paramref name="gravity"/> (negative)
        /// is the player's own, so the launch speed has a single source of truth.
        /// </summary>
        public MobilityTimings ToTimings(float gravity)
        {
            return new MobilityTimings(
                dashDistance,
                dashDuration,
                dashRecovery,
                invulnerabilityStart,
                invulnerabilityEnd,
                dashCooldown,
                dashCrossfadeSeconds,
                jumpHeight,
                landingDuration,
                jumpCrossfadeSeconds,
                landCrossfadeSeconds,
                gravity,
                plungeHangSeconds,
                plungeSpeed);
        }
    }
}
