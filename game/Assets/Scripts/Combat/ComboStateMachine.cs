using System;
using Game.Combat.Moves;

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

        private enum BoundaryKind
        {
            StateEnd,
            Chain,
            HitOpen,
            HitClose,
        }

        private readonly ComboTimings[] _sets;
        private ComboTimings _timings;
        private int _set;
        private ComboState _state = ComboState.Idle;
        private float _elapsed;
        private bool _bufferedPress;

        // The set a remembered restart press belongs to. A remembered chain press is always the active set's.
        private int _bufferedSet;
        private bool _hitOpen;

        // Set only by StartDashAttack(distance, seconds); replaces the dash attack's configured lunge.
        private bool _carriedLunge;
        private float _carriedLungeDistance;
        private float _carriedLungeSeconds;

        public ComboStateMachine(ComboTimings timings)
            : this(new[] { timings })
        {
        }

        /// <summary>
        /// A machine with several combo sets. Set 0 is the main set: it is active at first, and the dash
        /// attack and plunge always use it. A combo uses the set of the press that started it; see
        /// <see cref="PressAttack(int)"/>.
        /// </summary>
        public ComboStateMachine(params ComboTimings[] sets)
        {
            if (sets == null || sets.Length == 0)
            {
                throw new ArgumentException("At least one combo set is needed.", nameof(sets));
            }

            _sets = new ComboTimings[sets.Length];
            for (int i = 0; i < sets.Length; i++)
            {
                _sets[i] = sets[i] ?? throw new ArgumentNullException(nameof(sets), $"Combo set {i} is null.");
            }

            _timings = _sets[0];
        }

        /// <summary>Number of combo sets.</summary>
        public int SetCount => _sets.Length;

        /// <summary>Index of the set the running (or last) combo uses. 0 is the main set.</summary>
        public int ActiveSet => _set;

        /// <summary>Timings of the set the running (or last) combo uses.</summary>
        public ComboTimings Timings => _timings;

        /// <summary>Raised on every state change, with the state left and the state entered.</summary>
        public event Action<ComboState, ComboState> StateChanged;

        /// <summary>Raised when an attack starts, with its number (1 to 3, or 4 for the dash attack). Raised after <see cref="StateChanged"/>.</summary>
        public event Action<int> AttackStarted;

        /// <summary>Raised when an attack's hit window opens, with the attack number (1 to 3).</summary>
        public event Action<int> HitWindowOpened;

        /// <summary>
        /// Raised when an attack's hit window closes, with the attack number. Also raised when a chain
        /// or <see cref="ForceEnd"/> ends the attack while its window is open.
        /// </summary>
        public event Action<int> HitWindowClosed;

        public ComboState State => _state;

        /// <summary>
        /// The attack whose hit window was open at any moment since the start of the last
        /// <see cref="Tick"/>, including one opened by a <see cref="PressAttack"/> after it, or 0.
        /// If two windows were active, this holds the later one.
        /// </summary>
        public int HitStepThisTick { get; private set; }

        /// <summary>The swing that <see cref="HitStepThisTick"/> belongs to. Only meaningful when that is not 0.</summary>
        public int HitSwingIdThisTick { get; private set; }

        /// <summary>True while an attack's hit window is open.</summary>
        public bool IsHitWindowOpen => _hitOpen;

        /// <summary>Incremented on every attack start, so a restarted Attack1 is a new swing.</summary>
        public int SwingId { get; private set; }

        /// <summary>Seconds spent in the current state.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Seconds since the running attack started, counting through its recovery. 0 while idle.</summary>
        public float MoveSeconds =>
            _state.Phase == ComboPhase.Idle ? 0f
            : _state.Phase == ComboPhase.Recovery ? _timings.GetStep(_state.Step).AttackSeconds + _elapsed
            : _elapsed;

        /// <summary>Phase of the running move, or <see cref="MovePhase.None"/> while idle.</summary>
        public MovePhase CurrentPhase =>
            _state.Phase == ComboPhase.Idle ? MovePhase.None
            : MoveTimeline.PhaseAt(_timings.GetStep(_state.Step).move, MoveSeconds);

        /// <summary>True while the running move has an open window of <paramref name="type"/>. False while idle.</summary>
        public bool IsMoveWindowOpen(MoveWindowType type) =>
            _state.Phase != ComboPhase.Idle
            && MoveTimeline.IsWindowOpen(_timings.GetStep(_state.Step).move, type, MoveSeconds);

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
            HitStepThisTick = 0;
            if (!(deltaTime > 0f))
            {
                return;
            }

            if (_hitOpen)
            {
                MarkHitStep();
            }

            float remaining = deltaTime;
            for (int guard = 0; guard < MaxTransitionsPerTick && remaining > 0f && _state.Phase != ComboPhase.Idle; guard++)
            {
                float boundary = NextBoundary(out BoundaryKind kind);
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
                CrossBoundary(kind, boundary);
            }
        }

        /// <summary>Registers one attack press of the main set. Call after <see cref="Tick"/> in the same frame.</summary>
        public void PressAttack()
        {
            PressAttack(0);
        }

        /// <summary>
        /// Registers one attack press of combo set <paramref name="set"/>. Call after <see cref="Tick"/> in the
        /// same frame. A press that starts a combo (from idle, or by a restart) switches to its set; within a
        /// combo only presses of the active set chain. A press of another set that would not start a new combo
        /// is ignored. An unknown set is ignored.
        /// </summary>
        public void PressAttack(int set)
        {
            if (set < 0 || set >= _sets.Length)
            {
                return;
            }

            switch (_state.Phase)
            {
                case ComboPhase.Idle:
                    EnterAttack(1, set);
                    break;

                case ComboPhase.Attack:
                    if (set == _set && _state.Step < ComboTimings.StepCount)
                    {
                        PressInChainWindow(_elapsed);
                    }

                    // The dash attack (step 4) has no chain window: a press during it is dropped, not
                    // remembered. Only its recovery can be cut (see PressDuringRecovery).
                    break;

                case ComboPhase.Recovery:
                    PressDuringRecovery(set);
                    break;
            }
        }

        /// <summary>
        /// True when another action (dodge, jump) may end the combo now: idle, or the running move has an
        /// open Cancel window. The timeline counts from the start of the move, through its recovery.
        /// </summary>
        public bool CanCancel
        {
            get
            {
                if (_state.Phase == ComboPhase.Idle)
                {
                    return true;
                }

                AttackStepConfig config = _timings.GetStep(_state.Step);
                float timeline = _state.Phase == ComboPhase.Recovery ? config.AttackSeconds + _elapsed : _elapsed;
                return MoveTimeline.IsWindowOpen(config.move, MoveWindowType.Cancel, timeline);
            }
        }

        /// <summary>
        /// Asks to end the combo for dodge or jump. Returns false, and changes nothing, when the move's Cancel
        /// window is closed. Otherwise goes idle, drops any remembered press and resets to Attack1, and
        /// returns true. While idle there is nothing to cancel, so it returns true without effect.
        /// </summary>
        public bool TryCancel()
        {
            if (!CanCancel)
            {
                return false;
            }

            ForceEnd();
            return true;
        }

        /// <summary>
        /// Ends the combo at once whatever its Cancel windows say (death, stun): goes idle, drops any
        /// remembered press and resets to Attack1. Does nothing while idle.
        /// </summary>
        public void ForceEnd()
        {
            if (_state.Phase == ComboPhase.Idle)
            {
                return;
            }

            _bufferedPress = false;
            SetState(ComboState.Idle);
        }

        /// <summary>
        /// Starts the dash attack (step 4) at once from any phase, ending a running attack or recovery.
        /// Raises <see cref="AttackStarted"/> with 4. Call after <see cref="Tick"/> in the same frame.
        /// </summary>
        public void StartDashAttack()
        {
            EnterAttack(ComboTimings.DashAttackStep, 0);
        }

        /// <summary>
        /// Starts the dash attack as the continuation of a dash: instead of its configured lunge it moves
        /// <paramref name="carriedDistance"/> meters evenly over <paramref name="carriedSeconds"/>, the
        /// dash's remaining movement. The carried lunge only runs while the attack phase lasts. Zero or
        /// negative values mean no lunge.
        /// </summary>
        public void StartDashAttack(float carriedDistance, float carriedSeconds)
        {
            EnterAttack(ComboTimings.DashAttackStep, 0);
            _carriedLunge = true;
            _carriedLungeDistance = carriedDistance;
            _carriedLungeSeconds = carriedSeconds;
        }

        /// <summary>
        /// Starts the plunge slam (step 5) at once from any phase: the landing of a downward air attack.
        /// Raises <see cref="AttackStarted"/> with 5. Call after <see cref="Tick"/> in the same frame.
        /// </summary>
        public void StartPlunge()
        {
            EnterAttack(ComboTimings.PlungeStep, 0);
        }

        private void PressDuringRecovery(int set)
        {
            int step = _state.Step;
            if (step == ComboTimings.DashAttackStep || step == ComboTimings.PlungeStep)
            {
                // The dash attack has no chain window, but its long recovery can be cut by a new combo.
                EnterAttack(1, set);
                return;
            }

            if (step >= ComboTimings.StepCount)
            {
                // The last recovery has no window: any press cuts it and starts a new combo.
                EnterAttack(1, set);
                return;
            }

            AttackStepConfig config = _timings.GetStep(step);
            float timeline = config.AttackSeconds + _elapsed;
            if (timeline <= config.ChainEndSeconds + BoundaryEpsilon)
            {
                // Inside or before the window: chain (cutting the recovery), or remember the press. Only the
                // active set chains.
                if (set == _set)
                {
                    PressInChainWindow(timeline);
                }

                return;
            }

            // The window has closed: only a press near the end of the recovery restarts the combo, in its own set.
            float untilEnd = config.RecoverySeconds - _elapsed;
            if (untilEnd <= _timings.InputBufferSeconds + BoundaryEpsilon)
            {
                _bufferedPress = true;
                _bufferedSet = set;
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
            if (timeline + BoundaryEpsilon >= config.ChainStartSeconds)
            {
                if (timeline <= config.ChainEndSeconds + BoundaryEpsilon)
                {
                    EnterAttack(_state.Step + 1);
                }

                // After the window closed, the press is too late and is dropped.
                return;
            }

            if (config.ChainStartSeconds - timeline <= _timings.InputBufferSeconds + BoundaryEpsilon)
            {
                _bufferedPress = true;
                _bufferedSet = _set;
            }
        }

        /// <summary>Time in the current state of its next boundary, and what crossing it does.</summary>
        private float NextBoundary(out BoundaryKind kind)
        {
            AttackStepConfig config = _timings.GetStep(_state.Step);
            float best = _state.Phase == ComboPhase.Recovery ? config.RecoverySeconds : config.AttackSeconds;
            kind = BoundaryKind.StateEnd;

            // A press stored before the window only ever exists while the timeline is before the
            // window start. The start can fall inside the attack or, if later, inside its recovery.
            if (_bufferedPress && _state.Step < ComboTimings.StepCount)
            {
                float offset = _state.Phase == ComboPhase.Recovery ? config.AttackSeconds : 0f;
                float untilWindow = config.ChainStartSeconds - offset;
                if (_elapsed < untilWindow && untilWindow <= best)
                {
                    kind = BoundaryKind.Chain;
                    best = untilWindow;
                }
            }

            // Hit window edges win ties, so a window ending exactly at a chain or at the attack's end
            // closes first. Only attacks have a window; recoveries never do.
            if (_state.Phase == ComboPhase.Attack && config.HasHitWindow)
            {
                if (_hitOpen)
                {
                    if (config.HitEndSeconds <= best)
                    {
                        kind = BoundaryKind.HitClose;
                        best = config.HitEndSeconds;
                    }
                }
                else if (_elapsed < config.HitStartSeconds && config.HitStartSeconds <= best)
                {
                    kind = BoundaryKind.HitOpen;
                    best = config.HitStartSeconds;
                }
            }

            return best;
        }

        private void CrossBoundary(BoundaryKind kind, float boundary)
        {
            if (kind == BoundaryKind.HitOpen)
            {
                _elapsed = boundary;
                OpenHitWindow();
                return;
            }

            if (kind == BoundaryKind.HitClose)
            {
                _elapsed = boundary;
                CloseHitWindow();
                return;
            }

            if (kind == BoundaryKind.Chain)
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
                EnterAttack(1, _bufferedSet);
            }
            else
            {
                SetState(ComboState.Idle);
            }
        }

        /// <summary>Starts a new combo (or the dash attack or plunge) in <paramref name="set"/>.</summary>
        private void EnterAttack(int step, int set)
        {
            // Switched before the state change, so StateChanged listeners already see the new set's timings.
            _set = set;
            _timings = _sets[set];
            EnterAttack(step);
        }

        /// <summary>Starts <paramref name="step"/> in the active set.</summary>
        private void EnterAttack(int step)
        {
            _bufferedPress = false;
            _carriedLunge = false;
            SwingId++;
            SetState(new ComboState(ComboPhase.Attack, step));

            // A window that starts at 0 is open from the first moment, including for a press after Tick.
            AttackStepConfig config = _timings.GetStep(step);
            if (config.HasHitWindow && config.HitStartSeconds <= 0f)
            {
                OpenHitWindow();
            }

            AttackStarted?.Invoke(step);
        }

        private void OpenHitWindow()
        {
            _hitOpen = true;
            MarkHitStep();
            HitWindowOpened?.Invoke(_state.Step);
        }

        private void CloseHitWindow()
        {
            _hitOpen = false;
            HitWindowClosed?.Invoke(_state.Step);
        }

        private void MarkHitStep()
        {
            HitStepThisTick = _state.Step;
            HitSwingIdThisTick = SwingId;
        }

        private void SetState(ComboState next)
        {
            // Leaving an attack early (chain or cancel) closes its window before the state changes.
            if (_hitOpen)
            {
                CloseHitWindow();
            }

            ComboState previous = _state;
            _state = next;
            _elapsed = 0f;
            StateChanged?.Invoke(previous, next);
        }

        /// <summary>Distance of the lunge that falls inside [from, to] of the current attack.</summary>
        private float LungeOverlap(float from, float to)
        {
            AttackStepConfig config = _timings.GetStep(_state.Step);
            float distance = _carriedLunge ? _carriedLungeDistance : config.lungeDistance;
            float duration = _carriedLunge ? _carriedLungeSeconds : config.LungeSeconds;
            if (distance <= 0f || duration <= 0f)
            {
                return 0f;
            }

            float start = Math.Min(from, duration);
            float end = Math.Min(to, duration);
            float overlap = Math.Max(end - start, 0f);
            return overlap * (distance / duration);
        }
    }
}
