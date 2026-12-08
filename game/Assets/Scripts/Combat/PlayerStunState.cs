using System;

namespace Game.Combat
{
    /// <summary>
    /// Plain C# stun rules of the player: a stun is capped, a hit during a stun or during the immunity that
    /// follows it never starts or extends one, and death <see cref="Stop"/>s it for good. A non-positive delta time pauses both timers, so a stun follows game time. Expects
    /// sanitized settings (<see cref="PlayerStunSettings.Sanitize"/>).
    /// </summary>
    public sealed class PlayerStunState
    {
        private readonly PlayerStunSettings _settings;
        private float _stunRemaining;
        private float _immunityRemaining;
        private bool _stopped;

        public PlayerStunState(PlayerStunSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool IsStunned => _stunRemaining > 0f;

        /// <summary>True while a hit cannot start a stun because one just ended.</summary>
        public bool IsImmune => _immunityRemaining > 0f;

        public float StunRemaining => _stunRemaining;

        public float ImmunityRemaining => _immunityRemaining;

        /// <summary>Length in seconds of the stun started last, after the cap.</summary>
        public float LastStunSeconds { get; private set; }

        /// <summary>Raised once when a stun runs out. Not raised by <see cref="Stop"/>.</summary>
        public event Action Ended;

        /// <summary>
        /// Starts a stun of <paramref name="seconds"/>, capped at the maximum, and returns true. Returns false
        /// (and changes nothing) when already stunned, immune, stopped, <paramref name="armored"/> (an Armor
        /// window of the player's move is open), or when the stun would last 0 s.
        /// </summary>
        public bool TryStun(float seconds, bool armored = false)
        {
            if (_stopped || armored || IsStunned || IsImmune || !(seconds > 0f))
            {
                return false;
            }

            float length = Math.Min(seconds, _settings.MaxStunSeconds);
            if (!(length > 0f))
            {
                return false;
            }

            _stunRemaining = length;
            LastStunSeconds = length;
            return true;
        }

        /// <summary>Ends the stun and any immunity for good (death). Later stuns are refused. A stun has no other early end.</summary>
        public void Stop()
        {
            _stopped = true;
            _stunRemaining = 0f;
            _immunityRemaining = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!(deltaTime > 0f))
            {
                return;
            }

            if (IsStunned)
            {
                if (deltaTime < _stunRemaining)
                {
                    _stunRemaining -= deltaTime;
                    return;
                }

                // A long frame carries its leftover time into the immunity, so a stun's end is exact.
                float leftover = deltaTime - _stunRemaining;
                _stunRemaining = 0f;
                _immunityRemaining = Math.Max(_settings.ImmunitySeconds - leftover, 0f);
                Ended?.Invoke();
                return;
            }

            if (IsImmune)
            {
                _immunityRemaining = Math.Max(_immunityRemaining - deltaTime, 0f);
            }
        }
    }
}
