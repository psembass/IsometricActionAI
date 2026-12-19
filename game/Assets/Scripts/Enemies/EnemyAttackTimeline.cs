using System;
using Game.Combat.Moves;

namespace Game.Enemies
{
    /// <summary>The phases of one enemy swing. Only <see cref="Active"/> may deal damage.</summary>
    public enum EnemyAttackPhase
    {
        Ready = 0,
        WindUp,
        Active,
        Recovery,
        Cooldown,
    }

    /// <summary>
    /// Plain C# timeline of one enemy's swing: Ready → WindUp → Active → Recovery → Cooldown → Ready,
    /// driven by an explicit delta time. A long tick crosses every boundary inside it, carrying the
    /// leftover time into the next phase, so no hit window can be skipped. <see cref="Cancel"/> leaves
    /// any swinging phase at once and starts no cooldown. Expects sanitized settings
    /// (<see cref="EnemyAttackSettings.Sanitize"/>).
    /// </summary>
    public sealed class EnemyAttackTimeline
    {
        // Absorbs float rounding when elapsed times are summed from many small ticks (same as ComboStateMachine).
        private const float BoundaryEpsilon = 1e-6f;

        // A tick crosses at most four boundaries; the guard only protects against a bad state.
        private const int MaxTransitionsPerTick = 16;

        private readonly EnemyAttackSettings _settings;

        // Length of the current cooldown: the configured one, or longer after RaiseCooldown.
        private float _cooldownLength;

        public EnemyAttackTimeline(EnemyAttackSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _cooldownLength = _settings.Cooldown;
        }

        public EnemyAttackPhase Phase { get; private set; } = EnemyAttackPhase.Ready;

        /// <summary>Seconds spent in the current phase.</summary>
        public float ElapsedInPhase { get; private set; }

        /// <summary>Seconds since the running swing started, or 0 between swings.</summary>
        public float SwingSeconds
        {
            get
            {
                switch (Phase)
                {
                    case EnemyAttackPhase.WindUp: return ElapsedInPhase;
                    case EnemyAttackPhase.Active: return _settings.WindUp + ElapsedInPhase;
                    case EnemyAttackPhase.Recovery: return _settings.WindUp + _settings.Active + ElapsedInPhase;
                    default: return 0f;
                }
            }
        }

        /// <summary>
        /// How far the wind-up has run, 0..1: 0 outside a swing, rising through the wind-up, 1 from the
        /// first active frame to the end of recovery. Drives telegraph visuals.
        /// </summary>
        public float WindUpProgress
        {
            get
            {
                switch (Phase)
                {
                    case EnemyAttackPhase.WindUp:
                        return _settings.WindUp > 0f ? Math.Min(1f, Math.Max(0f, ElapsedInPhase / _settings.WindUp)) : 1f;
                    case EnemyAttackPhase.Active:
                    case EnemyAttackPhase.Recovery:
                        return 1f;
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>Phase of the running swing as a move phase, or <see cref="MovePhase.None"/> between swings.</summary>
        public MovePhase CurrentPhase
        {
            get
            {
                switch (Phase)
                {
                    case EnemyAttackPhase.WindUp: return MovePhase.Startup;
                    case EnemyAttackPhase.Active: return MovePhase.Active;
                    case EnemyAttackPhase.Recovery: return MovePhase.Recovery;
                    default: return MovePhase.None;
                }
            }
        }

        /// <summary>True while the running swing has an open window of <paramref name="type"/>. False between swings.</summary>
        public bool IsMoveWindowOpen(MoveWindowType type) =>
            IsSwinging && MoveTimeline.IsWindowOpen(_settings.Swing, type, SwingSeconds);

        /// <summary>Increments on every started swing, so a second swing is a new swing for hit tracking. 0 before the first.</summary>
        public int SwingId { get; private set; }

        /// <summary>True in WindUp, Active and Recovery.</summary>
        public bool IsSwinging =>
            Phase == EnemyAttackPhase.WindUp || Phase == EnemyAttackPhase.Active || Phase == EnemyAttackPhase.Recovery;

        /// <summary>True while the hit window is open.</summary>
        public bool IsHitWindowOpen => Phase == EnemyAttackPhase.Active;

        /// <summary>
        /// True when the hit window was open at any moment of the last <see cref="Tick"/>, including a window
        /// that opened and closed inside it. Cleared by every tick and by <see cref="Cancel"/>.
        /// </summary>
        public bool HitOpenThisTick { get; private set; }

        public event Action SwingStarted;
        public event Action HitWindowOpened;
        public event Action HitWindowClosed;

        /// <summary>Raised when the recovery ends normally (the cooldown starts).</summary>
        public event Action SwingEnded;

        /// <summary>Raised when <see cref="Cancel"/> stops a running swing.</summary>
        public event Action SwingCancelled;

        /// <summary>Starts a swing from Ready only. Returns false in any other phase.</summary>
        public bool TryBegin()
        {
            if (Phase != EnemyAttackPhase.Ready)
            {
                return false;
            }

            SwingId++;
            Phase = EnemyAttackPhase.WindUp;
            ElapsedInPhase = 0f;
            SwingStarted?.Invoke();
            return true;
        }

        /// <summary>Advances by <paramref name="deltaTime"/> seconds. Zero, negative or NaN does nothing (pause).</summary>
        public void Tick(float deltaTime)
        {
            HitOpenThisTick = false;
            if (!(deltaTime > 0f))
            {
                return;
            }

            float remaining = deltaTime;
            for (int guard = 0; guard < MaxTransitionsPerTick && remaining > 0f && Phase != EnemyAttackPhase.Ready; guard++)
            {
                if (Phase == EnemyAttackPhase.Active)
                {
                    HitOpenThisTick = true;
                }

                float toBoundary = Duration(Phase) - ElapsedInPhase;
                if (remaining + BoundaryEpsilon >= toBoundary)
                {
                    remaining -= Math.Max(0f, toBoundary);
                    Advance();
                }
                else
                {
                    ElapsedInPhase += remaining;
                    remaining = 0f;
                }
            }
        }

        /// <summary>
        /// Stops a running swing at once: goes to Ready with no cooldown, closes an open hit window and clears
        /// <see cref="HitOpenThisTick"/>. Does nothing in Ready or Cooldown.
        /// </summary>
        public void Cancel()
        {
            if (!IsSwinging)
            {
                return;
            }

            bool windowWasOpen = Phase == EnemyAttackPhase.Active;
            Phase = EnemyAttackPhase.Ready;
            ElapsedInPhase = 0f;
            HitOpenThisTick = false;

            if (windowWasOpen)
            {
                HitWindowClosed?.Invoke();
            }

            SwingCancelled?.Invoke();
        }

        /// <summary>
        /// Keeps the enemy from starting a swing for at least <paramref name="seconds"/> more (the post-stun
        /// delay): from Ready it starts a cooldown of that length, in Cooldown it extends the remaining time
        /// to <paramref name="seconds"/> when that is longer and never shortens it. Does nothing during a
        /// swing, or for zero, negative or NaN.
        /// </summary>
        public void RaiseCooldown(float seconds)
        {
            if (!(seconds > 0f) || IsSwinging)
            {
                return;
            }

            if (Phase == EnemyAttackPhase.Ready)
            {
                Phase = EnemyAttackPhase.Cooldown;
                ElapsedInPhase = 0f;
                _cooldownLength = seconds;
                return;
            }

            float remaining = _cooldownLength - ElapsedInPhase;
            if (seconds > remaining)
            {
                _cooldownLength = ElapsedInPhase + seconds;
            }
        }

        private void Advance()
        {
            ElapsedInPhase = 0f;
            switch (Phase)
            {
                case EnemyAttackPhase.WindUp:
                    Phase = EnemyAttackPhase.Active;
                    HitOpenThisTick = true;
                    HitWindowOpened?.Invoke();
                    break;

                case EnemyAttackPhase.Active:
                    Phase = EnemyAttackPhase.Recovery;
                    HitWindowClosed?.Invoke();
                    break;

                case EnemyAttackPhase.Recovery:
                    Phase = EnemyAttackPhase.Cooldown;
                    _cooldownLength = _settings.Cooldown;
                    SwingEnded?.Invoke();
                    break;

                case EnemyAttackPhase.Cooldown:
                    Phase = EnemyAttackPhase.Ready;
                    break;
            }
        }

        private float Duration(EnemyAttackPhase phase)
        {
            switch (phase)
            {
                case EnemyAttackPhase.WindUp: return _settings.WindUp;
                case EnemyAttackPhase.Active: return _settings.Active;
                case EnemyAttackPhase.Recovery: return _settings.Recovery;
                case EnemyAttackPhase.Cooldown: return _cooldownLength;
                default: return 0f;
            }
        }
    }
}
