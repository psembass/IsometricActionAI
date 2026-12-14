using UnityEngine;

namespace Game.Cameras
{
    /// <summary>
    /// Tunable inputs for <see cref="CameraFollowSolver"/>. Passed in rather than read from a serialized
    /// field so the solver stays a plain C# class that EditMode tests can drive directly.
    /// Dead zone and hard limit are fractions of the view (0.5 is the screen edge); the dead zone is a
    /// half-width by half-height. Level bounds are a rectangle on the ground plane (x, z).
    /// </summary>
    public readonly struct CameraFollowSettings
    {
        public readonly Vector2 DeadZone;
        public readonly float DampingTime;
        public readonly float LookAheadDistance;
        public readonly float FullSpeed;
        public readonly float LookAheadSmoothing;
        public readonly Vector2 HardLimit;
        public readonly Vector2 BoundsCenter;
        public readonly Vector2 BoundsSize;

        /// <summary>Seconds the view height takes to ease to a new floor height (camera-floor-height).</summary>
        public readonly float FloorHeightSmoothing;

        public CameraFollowSettings(
            Vector2 deadZone,
            float dampingTime,
            float lookAheadDistance,
            float fullSpeed,
            float lookAheadSmoothing,
            Vector2 hardLimit,
            Vector2 boundsCenter,
            Vector2 boundsSize,
            float floorHeightSmoothing)
        {
            DeadZone = deadZone;
            DampingTime = dampingTime;
            LookAheadDistance = lookAheadDistance;
            FullSpeed = fullSpeed;
            LookAheadSmoothing = lookAheadSmoothing;
            HardLimit = hardLimit;
            BoundsCenter = boundsCenter;
            BoundsSize = boundsSize;
            FloorHeightSmoothing = floorHeightSmoothing;
        }

        /// <summary>
        /// Name of the first invalid field, or null when the settings are valid. Comparisons are written so
        /// that NaN counts as invalid.
        /// </summary>
        public string FirstInvalidField()
        {
            if (!(DampingTime > 0f)) return "Damping time";
            if (!(LookAheadSmoothing > 0f)) return "Look-ahead smoothing";
            if (!(FloorHeightSmoothing > 0f)) return "Floor height smoothing";
            if (!(LookAheadDistance >= 0f)) return "Look-ahead distance";
            if (!(FullSpeed > 0f)) return "Full speed";
            if (!(DeadZone.x >= 0f) || !(DeadZone.y >= 0f)) return "Dead zone";
            if (!(HardLimit.x > DeadZone.x) || !(HardLimit.y > DeadZone.y)
                || !(HardLimit.x < 0.5f) || !(HardLimit.y < 0.5f))
            {
                return "Hard limit";
            }

            if (!(BoundsSize.x > 0f) || !(BoundsSize.y > 0f)) return "Level bounds";
            return null;
        }
    }
}
