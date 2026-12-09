using Game.Combat;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Thin adapter that slows the whole game for a beat after a parry: the parry's hitstop plays at full speed,
    /// then time drops to <see cref="slowScale"/> and eases back (the plain C# <see cref="SlowMotionPulse"/>,
    /// ticked with unscaled time). It is the only writer of <see cref="Time.timeScale"/>, and puts it back to 1
    /// when disabled. Disabled while idle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ParrySlowMotion : MonoBehaviour
    {
        [SerializeField, Tooltip("Guard to listen to. Found on this object when empty.")]
        private PlayerGuard guard;

        [SerializeField, Range(0.05f, 1f), Tooltip("Time scale during the slow part.")]
        private float slowScale = 0.25f;

        [SerializeField, Min(0f), Tooltip("Real seconds at the slow scale.")]
        private float holdSeconds = 0.3f;

        [SerializeField, Min(0f), Tooltip("Real seconds to ease back to full speed.")]
        private float recoverSeconds = 0.35f;

        private readonly SlowMotionPulse _pulse = new SlowMotionPulse();
        private bool _wrote;

        private void Awake()
        {
            if (guard == null)
            {
                guard = GetComponent<PlayerGuard>();
            }

            if (guard == null)
            {
                Debug.LogError($"{nameof(ParrySlowMotion)} on '{name}' has no {nameof(PlayerGuard)}.", this);
                enabled = false;
                return;
            }

            guard.Parried += OnParried;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (guard != null)
            {
                guard.Parried -= OnParried;
            }
        }

        private void OnParried(GameObject attacker)
        {
            // The hitstop is counted in game time at scale 1, so waiting that long in real time lets it play out first.
            float delay = guard.Settings != null ? guard.Settings.ParryHitstopSeconds : 0f;
            _pulse.Trigger(delay, slowScale, holdSeconds, recoverSeconds);
            enabled = _pulse.IsActive;
        }

        private void Update()
        {
            Time.timeScale = _pulse.Tick(Time.unscaledDeltaTime);
            _wrote = true;
            if (!_pulse.IsActive)
            {
                enabled = false;
            }
        }

        private void OnDisable()
        {
            if (_wrote)
            {
                _pulse.Stop();
                Time.timeScale = 1f;
                _wrote = false;
            }
        }
    }
}
