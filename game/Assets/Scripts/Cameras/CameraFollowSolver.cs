using UnityEngine;

namespace Game.Cameras
{
    /// <summary>
    /// Plain C# follow maths for the isometric camera: look-ahead, dead zone, damped catch-up, hard limit
    /// and level bounds, in that order (design decision 3). The view centre is a ground point (x, z); the
    /// player's height is ignored, so jumps never move the camera.
    /// </summary>
    public sealed class CameraFollowSolver
    {
        private readonly CameraFollowSettings _settings;

        private Vector2 _centre;
        private Vector2 _lead;
        private Vector2 _leadVelocity;
        private Vector2 _screenVelocity;
        private Vector2 _previousPlayer;

        public CameraFollowSolver(CameraFollowSettings settings)
        {
            _settings = settings;
        }

        /// <summary>Ground point shown at the centre of the screen.</summary>
        public Vector2 ViewCentre => _centre;

        /// <summary>Current look-ahead offset on the ground.</summary>
        public Vector2 Lead => _lead;

        /// <summary>Puts the player at the view centre (clamped to the bounds) with no lead or motion.</summary>
        public void Snap(Vector3 playerPosition)
        {
            _previousPlayer = new Vector2(playerPosition.x, playerPosition.z);
            _centre = ClampToBounds(_previousPlayer);
            _lead = Vector2.zero;
            _leadVelocity = Vector2.zero;
            _screenVelocity = Vector2.zero;
        }

        /// <summary>Advances one update and returns the new view centre. A non-positive dt holds still.</summary>
        public Vector2 Step(Vector3 playerPosition, float dt, in ScreenPlane plane)
        {
            if (!(dt > 0f))
            {
                return _centre;
            }

            var player = new Vector2(playerPosition.x, playerPosition.z);
            Vector2 velocity = (player - _previousPlayer) / dt;
            _previousPlayer = player;

            UpdateLead(velocity, dt);

            // Dead zone: where the centre would have to go to put the tracked point on the zone's edge.
            Vector2 tracked = player + _lead;
            Vector2 offset = plane.GroundToScreen(tracked - _centre);
            Vector2 deadZone = new Vector2(_settings.DeadZone.x * plane.Width, _settings.DeadZone.y * plane.Height);
            var wanted = new Vector2(Excess(offset.x, deadZone.x), Excess(offset.y, deadZone.y));

            // Damped catch-up, per screen axis.
            var move = new Vector2(
                SmoothDamp(0f, wanted.x, ref _screenVelocity.x, _settings.DampingTime, dt),
                SmoothDamp(0f, wanted.y, ref _screenVelocity.y, _settings.DampingTime, dt));
            _centre += plane.ScreenToGround(move);

            // Hard limit: the real player position (no lead) must stay inside it.
            Vector2 playerOffset = plane.GroundToScreen(player - _centre);
            Vector2 hardLimit = new Vector2(_settings.HardLimit.x * plane.Width, _settings.HardLimit.y * plane.Height);
            var push = new Vector2(Excess(playerOffset.x, hardLimit.x), Excess(playerOffset.y, hardLimit.y));
            if (push != Vector2.zero)
            {
                _centre += plane.ScreenToGround(push);
            }

            // Level bounds win over everything above.
            Vector2 clamped = ClampToBounds(_centre);
            if (clamped != _centre)
            {
                _centre = clamped;
                _screenVelocity = Vector2.zero;
            }

            return _centre;
        }

        private void UpdateLead(Vector2 velocity, float dt)
        {
            Vector2 target = Vector2.zero;
            float distance = _settings.LookAheadDistance;
            if (distance > 0f)
            {
                target = velocity / _settings.FullSpeed * distance;
                if (target.sqrMagnitude > distance * distance)
                {
                    target = target.normalized * distance;
                }
            }

            float smoothing = _settings.LookAheadSmoothing;
            _lead.x = SmoothDamp(_lead.x, target.x, ref _leadVelocity.x, smoothing, dt);
            _lead.y = SmoothDamp(_lead.y, target.y, ref _leadVelocity.y, smoothing, dt);
        }

        private Vector2 ClampToBounds(Vector2 point)
        {
            Vector2 half = _settings.BoundsSize * 0.5f;
            Vector2 min = _settings.BoundsCenter - half;
            Vector2 max = _settings.BoundsCenter + half;
            return new Vector2(Mathf.Clamp(point.x, min.x, max.x), Mathf.Clamp(point.y, min.y, max.y));
        }

        /// <summary>How far <paramref name="value"/> lies beyond +-<paramref name="limit"/>, signed; 0 inside.</summary>
        private static float Excess(float value, float limit)
        {
            if (value > limit) return value - limit;
            if (value < -limit) return value + limit;
            return 0f;
        }

        /// <summary>
        /// Critically damped spring (same curve as Unity's SmoothDamp) that never passes its target.
        /// When already at the target it only lets leftover velocity die out.
        /// </summary>
        private static float SmoothDamp(float current, float target, ref float velocity, float smoothTime, float dt)
        {
            smoothTime = Mathf.Max(0.0001f, smoothTime);
            float omega = 2f / smoothTime;
            float x = omega * dt;
            float decay = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target;
            float temp = (velocity + omega * change) * dt;
            velocity = (velocity - omega * temp) * decay;
            float output = target + (change + temp) * decay;

            if (target != current && (target - current > 0f) == (output > target))
            {
                output = target;
                velocity = 0f;
            }

            return output;
        }
    }
}
