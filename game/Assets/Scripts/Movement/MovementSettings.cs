namespace Game.Movement
{
    /// <summary>
    /// Tunable inputs for <see cref="MovementSolver"/>. They are passed in rather than read from a
    /// serialized field so the solver stays a plain C# class that EditMode tests can drive directly.
    /// </summary>
    public readonly struct MovementSettings
    {
        /// <summary>Default top speed in units per second, from the player-movement spec.</summary>
        public const float DefaultMaxSpeed = 6f;

        /// <summary>
        /// Default turn rate in degrees per second. At this rate a 180 degree reversal takes
        /// exactly 0.1 seconds, which is the worst case the spec allows.
        /// </summary>
        public const float DefaultTurnDegreesPerSecond = 1800f;

        public readonly float MaxSpeed;
        public readonly float TurnDegreesPerSecond;

        public MovementSettings(float maxSpeed, float turnDegreesPerSecond)
        {
            MaxSpeed = maxSpeed < 0f ? 0f : maxSpeed;
            TurnDegreesPerSecond = turnDegreesPerSecond < 0f ? 0f : turnDegreesPerSecond;
        }

        public static MovementSettings Default => new MovementSettings(DefaultMaxSpeed, DefaultTurnDegreesPerSecond);
    }
}
