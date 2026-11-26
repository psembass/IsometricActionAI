using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Pure turn-rate rule: returns the new yaw after turning toward a direction by at most
    /// turnSpeed x dt, the short way round. The vertical part of the direction is ignored.
    /// </summary>
    public static class FacingSolver
    {
        private const float MinDirectionSqr = 1e-6f;

        public static float Step(float yawDegrees, Vector3 desiredDirection, float turnSpeedDegrees, float dt)
        {
            float x = desiredDirection.x;
            float z = desiredDirection.z;
            if (x * x + z * z < MinDirectionSqr)
            {
                return yawDegrees;
            }

            float target = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
            return Mathf.MoveTowardsAngle(yawDegrees, target, turnSpeedDegrees * dt);
        }
    }
}
