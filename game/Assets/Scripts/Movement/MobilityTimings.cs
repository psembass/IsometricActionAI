namespace Game.Movement
{
    /// <summary>
    /// Immutable snapshot of every dash and jump tuning value, built from <see cref="MobilityConfig"/>.
    /// The state machine only sees this type, so EditMode tests construct it without assets. All times
    /// are seconds, distances and heights are meters. Defaults are play-testing starting points.
    /// </summary>
    public sealed class MobilityTimings
    {
        public const float DefaultDashDistance = 4f;
        public const float DefaultDashDuration = 0.3f;
        public const float DefaultDashRecovery = 0.15f;
        public const float DefaultInvulnerabilityStart = 0f;
        public const float DefaultInvulnerabilityEnd = 0.25f;
        public const float DefaultDashCooldown = 0.4f;
        public const float DefaultDashCrossfade = 0.05f;
        public const float DefaultJumpHeight = 1.2f;
        public const float DefaultLandingDuration = 0.1f;
        public const float DefaultJumpCrossfade = 0.05f;
        public const float DefaultLandCrossfade = 0.05f;
        public const float DefaultGravity = -25f;
        public const float DefaultPlungeHang = 0.12f;
        public const float DefaultPlungeSpeed = 20f;
        public const float DefaultAirAttackFallSpeed = 0f;

        public MobilityTimings(
            float dashDistance = DefaultDashDistance,
            float dashDuration = DefaultDashDuration,
            float dashRecovery = DefaultDashRecovery,
            float invulnerabilityStart = DefaultInvulnerabilityStart,
            float invulnerabilityEnd = DefaultInvulnerabilityEnd,
            float dashCooldown = DefaultDashCooldown,
            float dashCrossfade = DefaultDashCrossfade,
            float jumpHeight = DefaultJumpHeight,
            float landingDuration = DefaultLandingDuration,
            float jumpCrossfade = DefaultJumpCrossfade,
            float landCrossfade = DefaultLandCrossfade,
            float gravity = DefaultGravity,
            float plungeHang = DefaultPlungeHang,
            float plungeSpeed = DefaultPlungeSpeed,
            float airAttackFallSpeed = DefaultAirAttackFallSpeed)
        {
            AirAttackFallSpeed = airAttackFallSpeed;
            PlungeHang = plungeHang;
            PlungeSpeed = plungeSpeed;
            DashDistance = dashDistance;
            DashDuration = dashDuration;
            DashRecovery = dashRecovery;
            InvulnerabilityStart = invulnerabilityStart;
            InvulnerabilityEnd = invulnerabilityEnd;
            DashCooldown = dashCooldown;
            DashCrossfade = dashCrossfade;
            JumpHeight = jumpHeight;
            LandingDuration = landingDuration;
            JumpCrossfade = jumpCrossfade;
            LandCrossfade = landCrossfade;
            Gravity = gravity;
        }

        public float DashDistance { get; }
        public float DashDuration { get; }
        public float DashRecovery { get; }

        /// <summary>Seconds after the dash starts at which invulnerability begins.</summary>
        public float InvulnerabilityStart { get; }

        /// <summary>Seconds after the dash starts at which invulnerability ends.</summary>
        public float InvulnerabilityEnd { get; }

        /// <summary>Seconds after the dash's movement ends before another dash may start.</summary>
        public float DashCooldown { get; }

        public float DashCrossfade { get; }
        public float JumpHeight { get; }
        public float LandingDuration { get; }
        public float JumpCrossfade { get; }
        public float LandCrossfade { get; }

        /// <summary>The player's gravity in m/s² (negative), the single source for the launch speed.</summary>
        public float Gravity { get; }

        /// <summary>Vertical speed at takeoff that reaches <see cref="JumpHeight"/> under <see cref="Gravity"/>.</summary>
        /// <summary>Seconds a plunge hangs in the air (the overhead pose) before it dives.</summary>
        public float PlungeHang { get; }

        /// <summary>Downward speed of the plunge's dive in m/s (positive).</summary>
        public float PlungeSpeed { get; }

        /// <summary>Downward speed in m/s while an air attack runs; 0 hangs the player in place.</summary>
        public float AirAttackFallSpeed { get; }

        public float LaunchSpeed => UnityEngine.Mathf.Sqrt(2f * UnityEngine.Mathf.Abs(Gravity) * JumpHeight);

        /// <summary>
        /// Checks the rejection rules of the player-dash and player-jump specs. Returns null when valid,
        /// otherwise an error that names the offending field.
        /// </summary>
        public string Validate()
        {
            if (!(DashDuration > 0f))
            {
                return $"Dash duration must be greater than zero (was {DashDuration}).";
            }

            if (!(DashDistance >= 0f))
            {
                return $"Dash distance must not be negative (was {DashDistance}).";
            }

            if (!(DashRecovery >= 0f))
            {
                return $"Dash recovery must not be negative (was {DashRecovery}).";
            }

            if (!(DashCooldown >= 0f))
            {
                return $"Dash cooldown must not be negative (was {DashCooldown}).";
            }

            if (!(DashCrossfade >= 0f))
            {
                return $"Dash crossfade must not be negative (was {DashCrossfade}).";
            }

            if (!(InvulnerabilityStart >= 0f))
            {
                return $"Dash invulnerability window start must not be negative (was {InvulnerabilityStart}).";
            }

            if (!(InvulnerabilityStart <= InvulnerabilityEnd))
            {
                return $"Dash invulnerability window start ({InvulnerabilityStart}) must not be after the invulnerability window end ({InvulnerabilityEnd}).";
            }

            if (!(InvulnerabilityEnd <= DashDuration))
            {
                return $"Dash invulnerability window end ({InvulnerabilityEnd}) must not be after the dash duration ({DashDuration}).";
            }

            if (!(JumpHeight > 0f))
            {
                return $"Jump height must be greater than zero (was {JumpHeight}).";
            }

            if (!(LandingDuration >= 0f))
            {
                return $"Landing duration must not be negative (was {LandingDuration}).";
            }

            if (!(JumpCrossfade >= 0f))
            {
                return $"Jump crossfade must not be negative (was {JumpCrossfade}).";
            }

            if (!(LandCrossfade >= 0f))
            {
                return $"Land crossfade must not be negative (was {LandCrossfade}).";
            }

            if (!(PlungeHang >= 0f))
            {
                return $"Plunge hang must not be negative (was {PlungeHang}).";
            }

            if (!(PlungeSpeed > 0f))
            {
                return $"Plunge speed must be greater than zero (was {PlungeSpeed}).";
            }

            if (!(AirAttackFallSpeed >= 0f))
            {
                return $"Air attack fall speed must not be negative (was {AirAttackFallSpeed}).";
            }

            if (!(Gravity < 0f))
            {
                return $"Gravity must be negative (was {Gravity}).";
            }

            return null;
        }
    }
}
