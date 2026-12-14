using UnityEngine;

namespace Game.Cameras
{
    /// <summary>
    /// Plain C# rule for the height the follow camera looks at (camera-floor-height, design decision 1).
    /// The floor height is the player's height the last time they stood on the ground; while airborne it
    /// holds, so jumps never move the camera. The view height eases to the floor height with a critically
    /// damped spring that never passes it.
    /// </summary>
    public sealed class FloorHeightTracker
    {
        private readonly float _smoothing;

        private float _floorHeight;
        private float _viewHeight;
        private float _velocity;

        /// <param name="smoothing">Seconds the view height takes to ease to a new floor height; above 0.</param>
        public FloorHeightTracker(float smoothing)
        {
            _smoothing = smoothing;
        }

        /// <summary>The player's height when last grounded.</summary>
        public float FloorHeight => _floorHeight;

        /// <summary>Height of the plane the view centre lies in.</summary>
        public float ViewHeight => _viewHeight;

        /// <summary>Puts floor and view height at <paramref name="height"/> with no motion (scene start).</summary>
        public void Reset(float height)
        {
            _floorHeight = height;
            _viewHeight = height;
            _velocity = 0f;
        }

        /// <summary>
        /// Advances one update and returns the new view height. A grounded player sets the floor height;
        /// an airborne one leaves it. A non-positive <paramref name="dt"/> holds still (paused game).
        /// </summary>
        public float Step(float playerHeight, bool grounded, float dt)
        {
            if (!(dt > 0f))
            {
                return _viewHeight;
            }

            if (grounded)
            {
                _floorHeight = playerHeight;
            }

            // Mathf.SmoothDamp is the same critically damped curve as the follow solver's and clamps overshoot.
            _viewHeight = Mathf.SmoothDamp(_viewHeight, _floorHeight, ref _velocity, _smoothing, Mathf.Infinity, dt);
            return _viewHeight;
        }
    }
}
