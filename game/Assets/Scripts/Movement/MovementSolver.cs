using UnityEngine;

namespace Game.Movement
{
    /// <summary>
    /// Camera-relative ground movement as pure math: turns a move input plus a camera yaw into a
    /// horizontal velocity and a facing angle. No Unity object is touched, so EditMode tests can
    /// drive it frame by frame. See openspec/changes/player-movement/design.md for the decisions.
    /// </summary>
    public sealed class MovementSolver
    {
        /// <summary>
        /// Input magnitudes at or below this count as "no input". Absorbs cancelled keys and
        /// stick noise so the character actually stops instead of creeping.
        /// </summary>
        public const float InputEpsilon = 1e-4f;

        private float _yawDegrees;

        public MovementSolver(float initialYawDegrees = 0f)
        {
            _yawDegrees = NormalizeYaw(initialYawDegrees);
        }

        /// <summary>Current facing in degrees, where 0 looks along world +Z.</summary>
        public float YawDegrees => _yawDegrees;

        /// <summary>
        /// Advances movement by one step.
        /// </summary>
        /// <param name="input">Raw move input; y is "forward" as the Input System reports it.</param>
        /// <param name="cameraYawDegrees">Yaw of the isometric camera, the frame input is read in.</param>
        /// <param name="deltaTime">Seconds to advance. Non-positive values hold the facing and stop.</param>
        /// <param name="settings">Speed and turn rate to apply.</param>
        public MovementState Step(Vector2 input, float cameraYawDegrees, float deltaTime, in MovementSettings settings)
        {
            // Clamping the vector (not each axis) is what keeps diagonals inside the speed cap.
            Vector2 clampedInput = Vector2.ClampMagnitude(input, 1f);
            float inputMagnitude = clampedInput.magnitude;

            if (deltaTime <= 0f || inputMagnitude <= InputEpsilon)
            {
                return new MovementState(Vector3.zero, _yawDegrees);
            }

            Vector3 direction = RotateByYaw(new Vector3(clampedInput.x, 0f, clampedInput.y), cameraYawDegrees);

            // direction.magnitude == inputMagnitude, which is at most 1, so speed never exceeds
            // MaxSpeed and partial stick deflection scales it down.
            Vector3 velocity = direction * settings.MaxSpeed;

            float targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            _yawDegrees = Mathf.MoveTowardsAngle(_yawDegrees, targetYaw, settings.TurnDegreesPerSecond * deltaTime);

            return new MovementState(velocity, _yawDegrees);
        }

        /// <summary>
        /// Sets the facing instantly to the camera-relative direction of <paramref name="input"/>, for
        /// the start of an attack. With no input (at or below <see cref="InputEpsilon"/>) the facing is
        /// kept. The next <see cref="Step"/> turns from the snapped yaw.
        /// </summary>
        public void SnapFacing(Vector2 input, float cameraYawDegrees)
        {
            if (input.magnitude <= InputEpsilon)
            {
                return;
            }

            Vector3 direction = RotateByYaw(new Vector3(input.x, 0f, input.y), cameraYawDegrees);
            _yawDegrees = NormalizeYaw(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg);
        }

        /// <summary>Sets the facing instantly to a world <paramref name="direction"/> (ground plane). A zero direction keeps it.</summary>
        public void FaceDirection(Vector3 direction)
        {
            if (new Vector2(direction.x, direction.z).sqrMagnitude <= InputEpsilon * InputEpsilon)
            {
                return;
            }

            _yawDegrees = NormalizeYaw(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg);
        }

        private static Vector3 RotateByYaw(Vector3 direction, float yawDegrees)
        {
            return yawDegrees == 0f ? direction : Quaternion.AngleAxis(yawDegrees, Vector3.up) * direction;
        }

        private static float NormalizeYaw(float yawDegrees)
        {
            return Mathf.Repeat(yawDegrees + 180f, 360f) - 180f;
        }
    }
}
