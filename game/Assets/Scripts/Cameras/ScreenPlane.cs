using UnityEngine;

namespace Game.Cameras
{
    /// <summary>
    /// Converts between ground offsets (x, z as a <see cref="Vector2"/>) and offsets on the screen in
    /// metres, for an orthographic camera looking down at the ground. A ground offset d becomes
    /// (dot(d, right), dot(d, forwardFlat) * sin(pitch)). See design decision 2.
    /// </summary>
    public readonly struct ScreenPlane
    {
        private readonly Vector2 _right;
        private readonly Vector2 _forwardFlat;
        private readonly float _sinPitch;

        public readonly float HalfWidth;
        public readonly float HalfHeight;

        public ScreenPlane(float yawDegrees, float pitchDegrees, float orthographicSize, float aspect)
        {
            float yaw = yawDegrees * Mathf.Deg2Rad;
            _forwardFlat = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            _right = new Vector2(_forwardFlat.y, -_forwardFlat.x);
            _sinPitch = Mathf.Sin(pitchDegrees * Mathf.Deg2Rad);
            HalfWidth = orthographicSize * aspect;
            HalfHeight = orthographicSize;
        }

        public float Width => HalfWidth * 2f;
        public float Height => HalfHeight * 2f;

        /// <summary>False when the camera looks along the ground, so the conversion cannot be inverted.</summary>
        public bool IsValid => _sinPitch > 1e-3f && HalfWidth > 0f && HalfHeight > 0f;

        public Vector2 GroundToScreen(Vector2 groundOffset)
        {
            return new Vector2(
                Vector2.Dot(groundOffset, _right),
                Vector2.Dot(groundOffset, _forwardFlat) * _sinPitch);
        }

        public Vector2 ScreenToGround(Vector2 screenOffset)
        {
            return _right * screenOffset.x + _forwardFlat * (screenOffset.y / _sinPitch);
        }
    }
}
