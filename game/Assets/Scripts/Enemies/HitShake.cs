using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# shake: a side-to-side jitter plus a push away from the attacker, both fading to zero.
    /// <c>Offset = envelope * (pushDirection * pushDistance + side * amplitude * sin(2 pi f t))</c>,
    /// with <c>envelope = 1 - t / shakeSeconds</c>. The offset is exactly zero once finished and its
    /// length never exceeds pushDistance + amplitude. A shake time of 0 never activates.
    /// </summary>
    public sealed class HitShake
    {
        private readonly HitFeedbackTimings _timings;
        private Vector3 _push;
        private Vector3 _side;
        private float _elapsed;

        public HitShake(HitFeedbackTimings timings)
        {
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
        }

        public bool IsActive { get; private set; }

        /// <summary>Current world-space offset of the model from its rest position.</summary>
        public Vector3 Offset { get; private set; }

        /// <summary>
        /// Starts or restarts the shake at full strength. <paramref name="pushDirection"/> is flattened
        /// to the ground plane and normalised; a zero or vertical direction means no push.
        /// </summary>
        public void Trigger(Vector3 pushDirection)
        {
            if (!(_timings.ShakeSeconds > 0f))
            {
                return;
            }

            pushDirection.y = 0f;
            if (pushDirection.sqrMagnitude > 1e-8f)
            {
                _push = pushDirection.normalized;
                _side = Vector3.Cross(Vector3.up, _push).normalized;
            }
            else
            {
                _push = Vector3.zero;
                _side = Vector3.right;
            }

            IsActive = true;
            _elapsed = 0f;
            UpdateOffset();
        }

        /// <summary>Advances the shake. Does nothing when it is not active.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsActive)
            {
                return;
            }

            _elapsed += deltaTime > 0f ? deltaTime : 0f;
            UpdateOffset();
        }

        private void UpdateOffset()
        {
            if (_elapsed >= _timings.ShakeSeconds)
            {
                IsActive = false;
                Offset = Vector3.zero;
                return;
            }

            float envelope = 1f - _elapsed / _timings.ShakeSeconds;
            float jitter = _timings.ShakeAmplitude * Mathf.Sin(2f * Mathf.PI * _timings.ShakeFrequency * _elapsed);
            Offset = envelope * (_push * _timings.PushDistance + _side * jitter);
        }
    }
}
