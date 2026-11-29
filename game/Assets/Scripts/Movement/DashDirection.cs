using UnityEngine;

namespace Game.Movement
{
    /// <summary>Which of the four dash animations a dash plays, from its direction relative to the facing.</summary>
    public enum DashKind
    {
        Forward = 0,
        Back = 1,
        Left = 2,
        Right = 3,
    }

    /// <summary>
    /// Pure functions that turn a move input into a dash direction and pick the dash kind. No Unity
    /// object is touched, so EditMode tests drive them directly.
    /// </summary>
    public static class DashDirection
    {
        /// <summary>Angles within this many degrees of 45 or 135 count as exactly on the boundary (a side).</summary>
        private const float BoundaryToleranceDegrees = 1e-3f;

        private const float ForwardLimitDegrees = 45f;
        private const float BackLimitDegrees = 135f;

        /// <summary>
        /// The unit world direction of a dash: the camera-relative move input, or straight backwards
        /// (opposite to the facing) when no input is held. Full distance at any stick deflection.
        /// </summary>
        public static Vector3 Resolve(Vector2 input, float cameraYawDegrees, float facingYawDegrees)
        {
            if (input.magnitude <= MovementSolver.InputEpsilon)
            {
                return -YawToForward(facingYawDegrees);
            }

            Vector3 direction = Quaternion.AngleAxis(cameraYawDegrees, Vector3.up) * new Vector3(input.x, 0f, input.y);
            return direction.normalized;
        }

        /// <summary>
        /// Picks the dash kind from the angle between <paramref name="dashDirection"/> (XZ plane) and the
        /// facing: under 45 degrees is Forward, over 135 is Back, and 45 to 135 inclusive is Left or Right
        /// by the side the direction lies on. A zero direction counts as Back.
        /// </summary>
        public static DashKind Classify(Vector3 dashDirection, float facingYawDegrees)
        {
            if (new Vector2(dashDirection.x, dashDirection.z).sqrMagnitude <= MovementSolver.InputEpsilon * MovementSolver.InputEpsilon)
            {
                return DashKind.Back;
            }

            float directionYaw = Mathf.Atan2(dashDirection.x, dashDirection.z) * Mathf.Rad2Deg;
            // Positive is clockwise seen from above, which is the right-hand side of the facing.
            float relative = Mathf.DeltaAngle(facingYawDegrees, directionYaw);
            float magnitude = Mathf.Abs(relative);

            if (magnitude < ForwardLimitDegrees - BoundaryToleranceDegrees)
            {
                return DashKind.Forward;
            }

            if (magnitude > BackLimitDegrees + BoundaryToleranceDegrees)
            {
                return DashKind.Back;
            }

            return relative > 0f ? DashKind.Right : DashKind.Left;
        }

        private static Vector3 YawToForward(float yawDegrees)
        {
            float radians = yawDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }
    }
}
