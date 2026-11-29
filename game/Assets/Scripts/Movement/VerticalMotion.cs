namespace Game.Movement
{
    /// <summary>Result of one vertical step: meters to move this tick and the velocity at its end.</summary>
    public readonly struct VerticalStep
    {
        public readonly float Displacement;
        public readonly float Velocity;

        public VerticalStep(float displacement, float velocity)
        {
            Displacement = displacement;
            Velocity = velocity;
        }
    }

    /// <summary>
    /// Vertical motion under constant gravity as pure math. The midpoint form (average of the start and
    /// end velocity) is exact for constant acceleration, so a jump reaches its configured height at any
    /// frame rate. Adding gravity first and then moving by the new velocity would lose about v0·dt/2.
    /// </summary>
    public static class VerticalMotion
    {
        /// <summary>Advances one tick of free flight. <paramref name="gravity"/> is negative.</summary>
        public static VerticalStep Step(float velocity, float gravity, float deltaTime)
        {
            float next = velocity + gravity * deltaTime;
            return new VerticalStep((velocity + next) * 0.5f * deltaTime, next);
        }

        /// <summary>
        /// As <see cref="Step(float, float, float)"/>, but while grounded and not moving up the velocity
        /// is held at <paramref name="groundedVelocity"/> (a small downward push that keeps the
        /// controller grounded) and no gravity is added.
        /// </summary>
        public static VerticalStep Step(float velocity, float gravity, float deltaTime, bool grounded, float groundedVelocity)
        {
            if (grounded && velocity < 0f)
            {
                return new VerticalStep(groundedVelocity * deltaTime, groundedVelocity);
            }

            return Step(velocity, gravity, deltaTime);
        }
    }
}
