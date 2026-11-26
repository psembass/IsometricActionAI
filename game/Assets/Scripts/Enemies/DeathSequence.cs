using System;

namespace Game.Enemies
{
    /// <summary>The phases of <see cref="DeathSequence"/>.</summary>
    public enum DeathPhase
    {
        Alive,
        Lingering,
        Sinking,
        Done,
    }

    /// <summary>
    /// Plain C# death timeline: Alive, then after <see cref="Begin"/> Lingering, Sinking and Done.
    /// Frame-rate independent: leftover time of a tick carries into the next phase, so one long
    /// tick can cross every phase. A sink time or sink distance of 0 skips the Sinking phase.
    /// </summary>
    public sealed class DeathSequence
    {
        private readonly DeathTimings _timings;
        private float _elapsedInPhase;
        private bool _sank;

        public DeathSequence(DeathTimings timings)
        {
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
        }

        /// <summary>Raised once, on entering <see cref="DeathPhase.Done"/>.</summary>
        public event Action Finished;

        public DeathPhase Phase { get; private set; } = DeathPhase.Alive;

        /// <summary>How far the body has moved down, from 0 to the sink distance.</summary>
        public float SinkOffset
        {
            get
            {
                switch (Phase)
                {
                    case DeathPhase.Sinking:
                        return _timings.SinkDistance * (_elapsedInPhase / _timings.SinkSeconds);
                    case DeathPhase.Done:
                        return _sank ? _timings.SinkDistance : 0f;
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>Starts the timeline. A second call does nothing, so the schedule never moves.</summary>
        public void Begin()
        {
            if (Phase != DeathPhase.Alive)
            {
                return;
            }

            Phase = DeathPhase.Lingering;
            _elapsedInPhase = 0f;
            Advance(0f);
        }

        /// <summary>Advances the timeline. Does nothing before <see cref="Begin"/> or after Done.</summary>
        public void Tick(float deltaTime)
        {
            if (Phase == DeathPhase.Alive || Phase == DeathPhase.Done)
            {
                return;
            }

            Advance(deltaTime > 0f ? deltaTime : 0f);
        }

        private void Advance(float remaining)
        {
            if (Phase == DeathPhase.Lingering)
            {
                float left = _timings.LingerSeconds - _elapsedInPhase;
                if (remaining < left)
                {
                    _elapsedInPhase += remaining;
                    return;
                }

                remaining -= left;
                _elapsedInPhase = 0f;
                if (_timings.SinkSeconds > 0f && _timings.SinkDistance > 0f)
                {
                    Phase = DeathPhase.Sinking;
                }
                else
                {
                    Finish();
                    return;
                }
            }

            if (Phase == DeathPhase.Sinking)
            {
                float left = _timings.SinkSeconds - _elapsedInPhase;
                if (remaining < left)
                {
                    _elapsedInPhase += remaining;
                    return;
                }

                _sank = true;
                Finish();
            }
        }

        private void Finish()
        {
            Phase = DeathPhase.Done;
            Finished?.Invoke();
        }
    }
}
