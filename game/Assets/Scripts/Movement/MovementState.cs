using UnityEngine;

namespace Game.Movement
{
    /// <summary>
    /// Result of a single movement step: the horizontal velocity to apply this frame and the
    /// facing the character should show.
    /// </summary>
    public readonly struct MovementState
    {
        public readonly Vector3 Velocity;
        public readonly float YawDegrees;

        public MovementState(Vector3 velocity, float yawDegrees)
        {
            Velocity = velocity;
            YawDegrees = yawDegrees;
        }

        public bool IsMoving => Velocity.sqrMagnitude > 0f;
    }
}
