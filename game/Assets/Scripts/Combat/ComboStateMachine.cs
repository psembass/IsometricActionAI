using System;

namespace Game.Combat
{
    /// <summary>Broad phase of the combo. The attack number is carried separately as a step (1 to 3).</summary>
    public enum ComboPhase
    {
        Idle = 0,
        Attack = 1,
        Recovery = 2,
    }

    /// <summary>A phase plus the attack number it belongs to. Idle has step 0.</summary>
    public readonly struct ComboState : IEquatable<ComboState>
    {
        public readonly ComboPhase Phase;
        public readonly int Step;

        public ComboState(ComboPhase phase, int step)
        {
            Phase = phase;
            Step = step;
        }

        public static ComboState Idle => new ComboState(ComboPhase.Idle, 0);

        public bool Equals(ComboState other) => Phase == other.Phase && Step == other.Step;
        public override bool Equals(object obj) => obj is ComboState other && Equals(other);
        public override int GetHashCode() => ((int)Phase * 397) ^ Step;
        public static bool operator ==(ComboState left, ComboState right) => left.Equals(right);
        public static bool operator !=(ComboState left, ComboState right) => !left.Equals(right);
        public override string ToString() => Phase == ComboPhase.Idle ? "Idle" : $"{Phase}{Step}";
    }

    /// <summary>
    /// The whole attack timeline as plain C#: chain windows, input buffer, recovery, reset, cancel and
    /// the lunge. It is advanced with an explicit delta time so EditMode tests can drive it at any frame
    /// rate. See openspec/changes/player-attack-combo/design.md for the rules it implements.
    /// </summary>
    public sealed class ComboStateMachine
    {
        // Absorbs float rounding when elapsed times are summed from many small ticks, so a boundary
        // at exactly 0.20 s is not missed by one ulp.
        private const float BoundaryEpsilon = 1e-6f;

        // Each loop iteration crosses one boundary and every state has a positive duration, so this
        // is only a guard against a corrupted configuration looping forever.
        private const int MaxTransitionsPerTick = 64;

        private readonly ComboTimings _timings;
        private ComboState _state = ComboState.Idle;
        private float _elapsed;
        private bool _bufferedPress;

        public ComboStateMachine(ComboTimings timings)
        {
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
        }

        /// <summary>Raised on every state change, with the state left and the state entered.</summary>
        public event Action<ComboState, ComboState> StateChanged;

        /// <summary>Raised when an attack starts, with its number (1 to 3). Raised after <see cref="StateChanged"/>.</summary>
        public event Action<int> AttackStarted;

        public ComboState State => _state;

        /// <summary>Seconds spent in the current state.</summary>
        public float Elapsed => _elapsed;

        /// <summary>True while an attack or recovery is active.</summary>
        public bool IsBusy => _state.Phase != ComboPhase.Idle;

        /// <summary>True while one early press is remembered and waiting for a window or a recovery end.</summary>
        public bool HasBufferedPress => _bufferedPress;

        /// <summary>Meters to move along the facing during the last <see cref="Tick"/>.</summary>
        public float LungeDistanceThisTick { get; private set; }

        /// <summary>Advances the timeline. Non-positive values do nothing, so a paused game freezes the combo.</summary>
        public void Tick(float deltaTime)
        {
            LungeDistanceThisTick = 0f;
            if (!(deltaTime > 0f))
            {
                return;
            }

            float remaining = deltaTime;
            for (int guard = 0; guard < MaxTransitionsPerTick && remaining > 0f && _state.Phase != ComboPhase.Idle; guard++)
            {
                float boundary = NextBoundary(out bool isChain);
                float toBoundary = boundary - _elapsed;
                bool crossesBoundary = remaining + BoundaryEpsilon >= toBoundary;
                float consumed = crossesBoundary ? Math.Max(toBoundary, 0f) : remaining;

                if (_state.Phase == ComboPhase.Attack)
                {
                    LungeDistanceThisTick += LungeOverlap(_elapsed, _elapsed + consumed);
                }

                if (!crossesBoundary)
                {
                    _elapsed += consumed;
                    return;
                }

                remaining -= consumed;
                CrossBoundary(isChain);
            }
        }

        /// <summary>Registers one attack press. Call after <see cref="Tick"/> in the same frame.</summary>
        public void PressAttack()
        {
            switch (_state.Phase)
            {
                case ComboPhase.Idle:
                    EnterAttack(1);
                    break;

                case ComboPhase.Attack:
                    if (_state.Step < ComboTimings.StepCount)
                    {
                        PressInChainWindow(_elapsed);
                    }

                    break;

                case ComboPhase.Recovery:
                    PressDuringRecovery();
                    break;
            }
        }

        /// <summary>
        /// Ends the combo at once for dodge or jump: goes idle, drops any remembered press and resets
        /// to Attack1. Does nothing while idle.
        /// </summary>
        public void Cancel()
        {
            if (_state.Phase == ComboPhase.Idle)
            {
                return;
            }

            _bufferedPress = false;
            SetState(ComboState.Idle);
        }

        private void PressDuringRecovery()
        {
            int step = _state.Step;
            if (step >= ComboTimings.StepCount)
            {
                // The last recovery has no window: any press cuts it and starts a new combo.
                EnterAttack(1);
                return;
            }

            AttackStepConfig config = _timings.GetStep(step);
            float timeline = config.duration + _elapsed;
            if (timeline <= config.chainWindowEnd + BoundaryEpsilon)
            {
                // Inside or before the window: chain (cutting the recovery), or remember the press.
                PressInChainWindow(timeline);
                return;
            }

            // The window has closed: only a press near the end of the recovery restarts the combo.
            float untilEnd = config.recoveryDuration - _elapsed;
            if (untilEnd <= _timings.InputBufferSeconds + BoundaryEpsilon)
            {
                _bufferedPress = true;
            }
        }

        /// <summary>
        /// Handles a press of Attack1 or Attack2 (or their recovery) while the chain window has not
        /// closed. <paramref name="timeline"/> is the time since that attack started, which keeps
        /// counting through the recovery.
        /// </summary>
        private void PressInChainWindow(float timeline)
        {
            AttackStepConfig config = _timings.GetStep(_state.Step);
            if (timeline + BoundaryEpsilon >= config.chainWindowStart)
            {
                if (timeline <= config.chainWindowEnd + BoundaryEpsilon)
                {
                    EnterAttack(_state.Step + 1);
                }

                // After the window closed, the press is too late and is dropped.
                return;
            }

            if (config.chainWindowStart - timeline <= _timings.InputBufferSeconds + BoundaryEpsilon)
            {
                _bufferedPress = true;
            }
        }

        /// <summary>Time in the current state of its next boundary, and whether crossing it chains to the next attack.</summary>
        private float NextBoundary(out bool isChain)
        {
            AttackStepConfig config = _timings.GetStep(_state.Step);
            isChain = false;

            // A press stored before the window only ever exists while the timeline is before the
            // window start. The start can fall inside the attack or, if later, inside its recovery.
            if (_bufferedPress && _state.Step < ComboTimings.StepCount)
            {
                float offset = _state.Phase == ComboPhase.Recovery ? config.duration : 0f;
                float untilWindow = config.chainWindowStart - offset;
                float stateEnd = _state.Phase == ComboPhase.Recovery ? config.recoveryDuration : config.duration;
                if (_elapsed < untilWindow && untilWindow <= stateEnd)
                {
                    isChain = true;
                    return untilWindow;
                }
            }

            return _state.Phase == ComboPhase.Recovery ? config.recoveryDuration : config.duration;
        }

        private void CrossBoundary(bool isChain)
        {
            if (isChain)
            {
                EnterAttack(_state.Step + 1);
                return;
            }

            if (_state.Phase == ComboPhase.Attack)
            {
                SetState(new ComboState(ComboPhase.Recovery, _state.Step));
                return;
            }

            // Recovery ended: a remembered press restarts the combo without passing through idle.
            if (_bufferedPress)
            {
                EnterAttack(1);
            }
            else
            {
                SetState(ComboState.Idle);
            }
        }

        private void EnterAttack(int step)
        {
            _bufferedPress = false;
            SetState(new ComboState(ComboPhase.Attack, step));
            AttackStarted?.Invoke(step);
        }

        private void SetState(ComboState next)
        {
            ComboState previous = _state;
            _state = next;
            _elapsed = 0f;
            StateChanged?.Invoke(previous, next);
        }

        /// <summary>Distance of the lunge that falls inside [from, to] of the current attack.</summary>
        private float LungeOverlap(float from, float to)
        {
            AttackStepConfig config = _timings.GetStep(_state.Step);
            if (config.lungeDistance <= 0f || config.lungeDuration <= 0f)
            {
                return 0f;
            }

            float start = Math.Min(from, config.lungeDuration);
            float end = Math.Min(to, config.lungeDuration);
            float overlap = Math.Max(end - start, 0f);
            return overlap * (config.lungeDistance / config.lungeDuration);
        }
    }
}
