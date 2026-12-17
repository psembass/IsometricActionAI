using System;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# height of a launched enemy above the ground (launcher-juggle D2). A launch rises with an ease-out
    /// to the target height, hangs, then falls under gravity from rest. A hold stops the fall where it is; a slam
    /// drives the enemy down at a constant speed. <see cref="Tick"/> returns the new height, and
    /// <see cref="Landed"/> is raised once when it reaches the ground. A non-positive delta time changes nothing,
    /// so the motion freezes during hitstop (the caller does not tick it) and pause.
    /// </summary>
    public sealed class AirborneMotion
    {
        public enum Phase
        {
            Grounded,
            Rising,
            Hanging,
            Falling,
            Slamming,
        }

        private float _riseFrom;
        private float _riseTo;
        private float _riseSeconds;
        private float _riseElapsed;
        private float _hangAfterRise;
        private float _hangLeft;
        private float _fallSpeed;
        private float _gravity;
        private float _slamSpeed;

        /// <summary>The current phase.</summary>
        public Phase State { get; private set; } = Phase.Grounded;

        /// <summary>Meters above the ground.</summary>
        public float Height { get; private set; }

        /// <summary>True while off the ground.</summary>
        public bool IsAirborne => State != Phase.Grounded;

        /// <summary>Raised once each time the enemy reaches the ground.</summary>
        public event Action Landed;

        /// <summary>
        /// Lifts to <paramref name="height"/> meters above the ground over <paramref name="riseSeconds"/>, from the
        /// current height, then hangs for <paramref name="hangSeconds"/> and falls under <paramref name="gravity"/>
        /// (m/s², positive). When already at or above the height it hangs where it is. A non-positive height does nothing.
        /// </summary>
        public void Launch(float height, float riseSeconds, float hangSeconds, float gravity)
        {
            if (!(height > 0f))
            {
                return;
            }

            _gravity = gravity > 0f ? gravity : 0f;
            _fallSpeed = 0f;
            if (Height >= height || !(riseSeconds > 0f))
            {
                Height = Math.Max(Height, height);
                StartHang(hangSeconds);
                return;
            }

            _riseFrom = Height;
            _riseTo = height;
            _riseSeconds = riseSeconds;
            _riseElapsed = 0f;
            _hangAfterRise = hangSeconds > 0f ? hangSeconds : 0f;
            State = Phase.Rising;
        }

        /// <summary>
        /// Stops a fall or extends a hang so the enemy stays at its height for at least <paramref name="seconds"/>.
        /// Never lifts it and never shortens a hang. Does nothing on the ground, while rising or while slammed.
        /// </summary>
        public void Hold(float seconds)
        {
            if (!(seconds > 0f))
            {
                return;
            }

            if (State == Phase.Falling)
            {
                _fallSpeed = 0f;
                StartHang(seconds);
            }
            else if (State == Phase.Hanging && seconds > _hangLeft)
            {
                _hangLeft = seconds;
            }
        }

        /// <summary>Drives an airborne enemy straight down at <paramref name="speed"/> m/s. Does nothing on the ground.</summary>
        public void Slam(float speed)
        {
            if (!IsAirborne || !(speed > 0f))
            {
                return;
            }

            _slamSpeed = speed;
            State = Phase.Slamming;
        }

        /// <summary>
        /// Lets an airborne enemy fall at once under <paramref name="gravity"/>, ending any rise or hang (a death in
        /// the air). A slam keeps going. Does nothing on the ground.
        /// </summary>
        public void Drop(float gravity)
        {
            if (State == Phase.Rising || State == Phase.Hanging)
            {
                _gravity = gravity > 0f ? gravity : 0f;
                _fallSpeed = 0f;
                State = Phase.Falling;
            }
        }

        /// <summary>Puts the enemy back on the ground with no <see cref="Landed"/> event.</summary>
        public void Reset()
        {
            Height = 0f;
            _fallSpeed = 0f;
            State = Phase.Grounded;
        }

        /// <summary>Advances by <paramref name="deltaTime"/> seconds and returns the new height.</summary>
        public float Tick(float deltaTime)
        {
            float left = deltaTime;

            // A phase that ends inside the tick hands the rest of the time to the next one.
            for (int guard = 0; guard < 4 && left > 0f && IsAirborne; guard++)
            {
                switch (State)
                {
                    case Phase.Rising:
                    {
                        float used = Math.Min(left, _riseSeconds - _riseElapsed);
                        _riseElapsed += used;
                        left -= used;
                        float t = _riseElapsed / _riseSeconds;
                        Height = _riseFrom + (_riseTo - _riseFrom) * (1f - (1f - t) * (1f - t));
                        if (_riseElapsed >= _riseSeconds)
                        {
                            Height = _riseTo;
                            StartHang(_hangAfterRise);
                        }

                        break;
                    }

                    case Phase.Hanging:
                    {
                        float used = Math.Min(left, _hangLeft);
                        _hangLeft -= used;
                        left -= used;
                        if (_hangLeft <= 0f)
                        {
                            _fallSpeed = 0f;
                            State = Phase.Falling;
                        }

                        break;
                    }

                    case Phase.Falling:
                        _fallSpeed += _gravity * left;
                        MoveDown(_fallSpeed * left);
                        left = 0f;
                        break;

                    case Phase.Slamming:
                        MoveDown(_slamSpeed * left);
                        left = 0f;
                        break;
                }
            }

            return Height;
        }

        private void StartHang(float seconds)
        {
            _hangLeft = seconds > 0f ? seconds : 0f;
            State = Phase.Hanging;
        }

        private void MoveDown(float meters)
        {
            Height -= meters;
            if (Height <= 0f)
            {
                Height = 0f;
                _fallSpeed = 0f;
                State = Phase.Grounded;
                Landed?.Invoke();
            }
        }
    }
}
