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
    /// The whole attack timeline as plain C#: the combo tree's chain windows, input buffer, recovery, reset,
    /// cancel, hit windows, end turn and the lunge. It is advanced with an explicit delta time so EditMode
    /// tests can drive it at any frame rate. See openspec/changes/branching-combo/design.md for the rules.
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

        private readonly ComboTimings _timings;
        private ComboState _state = ComboState.Idle;
        private float _elapsed;
        private bool _bufferedPress;

        // The button of the remembered press: it picks the successor of a buffered chain, or the opener of a
        // buffered restart.
        private AttackButton _bufferedButton;
        private bool _hitOpen;

        // Index, in the running attack's hit windows, of the open window or of the next one to open.
        private int _hitIndex;
        private int _hitWindowId;

        // Set only by StartDashAttack(distance, seconds); replaces the dash attack's configured lunge.
        private bool _carriedLunge;
        private float _carriedLungeDistance;
        private float _carriedLungeSeconds;

        public ComboStateMachine(ComboTimings timings)
        {
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
        }

        /// <summary>Timings of the combo.</summary>
        public ComboTimings Timings => _timings;

        /// <summary>Raised on every state change, with the state left and the state entered.</summary>
        public event Action<ComboState, ComboState> StateChanged;

        /// <summary>
        /// Raised with the configured degrees when a move with an end turn ends: through its recovery, or early
        /// (cancel, stun, death, another move) at or after its turn frame. Raised before <see cref="StateChanged"/>.
        /// </summary>
        public event Action<float> MoveEndTurn;

        /// <summary>
        /// True during the <see cref="StateChanged"/> raised by the transition that applied an end turn, so the
        /// animation can switch with no crossfade. False on every other transition.
        /// </summary>
        public bool EndedWithTurn { get; private set; }

        /// <summary>Raised when an attack starts, with its step number (see <see cref="ComboTimings"/>). Raised after <see cref="StateChanged"/>.</summary>
        public event Action<int> AttackStarted;

        /// <summary>Raised when one of an attack's hit windows opens, with the attack's step number.</summary>
        public event Action<int> HitWindowOpened;

        /// <summary>
        /// Raised when one of an attack's hit windows closes, with the step number. Also raised when a chain
        /// or <see cref="ForceEnd"/> ends the attack while a window is open.
        /// </summary>
        public event Action<int> HitWindowClosed;

        public ComboState State => _state;

        /// <summary>
        /// The attack whose hit window was open at any moment since the start of the last
        /// <see cref="Tick"/>, including one opened by a <see cref="PressAttack()"/> after it, or 0.
        /// If two windows were active, this holds the later one.
        /// </summary>
        public int HitStepThisTick { get; private set; }

        /// <summary>
        /// The attack swing (<see cref="SwingId"/>) that <see cref="HitStepThisTick"/> belongs to. Only meaningful
        /// when that is not 0. Used for the guard's counter bonus, which belongs to the whole attack.
        /// </summary>
        public int HitSwingIdThisTick { get; private set; }

        /// <summary>
        /// Which of the attack's hit windows <see cref="HitStepThisTick"/> refers to (0 is the first), which picks
        /// its hit values with <see cref="AttackStepConfig.GetHit"/>.
        /// </summary>
        public int HitIndexThisTick { get; private set; }

        /// <summary>
        /// A number unique to each opened hit window, so a target is hit at most once per hit window. Only
        /// meaningful when <see cref="HitStepThisTick"/> is not 0.
        /// </summary>
        public int HitWindowIdThisTick { get; private set; }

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

            // Boundaries that fall exactly at the end of the tick are all crossed in this tick, so a buffered
            // chain due on the frame a hit window opens is not put off to the next one.
            float remaining = deltaTime;
            for (int guard = 0; guard < MaxTransitionsPerTick && remaining >= 0f && _state.Phase != ComboPhase.Idle; guard++)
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

                remaining = Math.Max(remaining - consumed, 0f);
                CrossBoundary(kind, boundary);
            }
        }

        /// <summary>Registers one normal attack press. Call after <see cref="Tick"/> in the same frame.</summary>
        public void PressAttack()
        {
            PressAttack(AttackButton.Normal);
        }

        /// <summary>
        /// Registers one press of <paramref name="button"/>. Call after <see cref="Tick"/> in the same frame. From
        /// idle it starts the button's opening move; inside a chain move's Chain window it starts the tree's
        /// successor for the button, at once during the recovery or when the active phase ends during the
        /// attack. A press whose button leads nowhere is dropped.
        /// </summary>
        public void PressAttack(AttackButton button)
        {
            switch (_state.Phase)
            {
                case ComboPhase.Idle:
                    StartOpener(button);
                    break;

                case ComboPhase.Attack:
                    if (_timings.IsChainMove(_state.Step))
                    {
                        PressInChainWindow(_elapsed, button);
                    }

                    // Enders, the dash attack and the plunge have no chain window: a press during them is
                    // dropped, not remembered. Only their recovery takes presses (see PressDuringRecovery).
                    break;

                case ComboPhase.Recovery:
                    PressDuringRecovery(button);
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
                return MoveTimeline.IsWindowOpen(config.move, MoveWindowType.Cancel, MoveSeconds);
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
            EnterAttack(ComboTimings.DashAttackStep);
        }

        /// <summary>
        /// Starts the dash attack as the continuation of a dash: instead of its configured lunge it moves
        /// <paramref name="carriedDistance"/> meters evenly over <paramref name="carriedSeconds"/>, the
        /// dash's remaining movement. The carried lunge only runs while the attack phase lasts. Zero or
        /// negative values mean no lunge.
        /// </summary>
        public void StartDashAttack(float carriedDistance, float carriedSeconds)
        {
            EnterAttack(ComboTimings.DashAttackStep);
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
            EnterAttack(ComboTimings.PlungeStep);
        }

        /// <summary>
        /// Starts AirAttack1 at once from any phase: the first normal press of a jump, routed by mobility. Does
        /// nothing when this combo has no air moves. Call after <see cref="Tick"/> in the same frame.
        /// </summary>
        public void StartAirAttack()
        {
            if (_timings.HasAirCombo)
            {
                EnterAttack(ComboTimings.AirAttack1Step);
            }
        }

        /// <summary>
        /// Raised when an air move chains into the plunge. The combo goes idle right after it: the dive belongs to
        /// mobility, and the slam starts when it lands. Raised before the idle state change.
        /// </summary>
        public event Action PlungeRequested;

        /// <summary>Starts a chain move's successor; a successor of PlungeStep requests the plunge instead.</summary>
        private void ChainTo(int next)
        {
            if (next != ComboTimings.PlungeStep)
            {
                EnterAttack(next);
                return;
            }

            _bufferedPress = false;
            PlungeRequested?.Invoke();
            SetState(ComboState.Idle);
        }

        private void StartOpener(AttackButton button)
        {
            int opener = _timings.Opener(button);
            if (opener != 0)
            {
                EnterAttack(opener);
            }
        }

        private void PressDuringRecovery(AttackButton button)
        {
            int step = _state.Step;
            if (step == ComboTimings.DashAttackStep || step == ComboTimings.PlungeStep)
            {
                // The dash attack and plunge have no chain window, but their long recovery can be cut by a new combo.
                StartOpener(button);
                return;
            }

            AttackStepConfig config = _timings.GetStep(step);
            if (!_timings.IsChainMove(step))
            {
                // An ender. In the linear fallback any press cuts the last recovery; in the tree it always plays,
                // and only a press near its end is remembered.
                if (_timings.EnderRecoveryCuts)
                {
                    StartOpener(button);
                }
                else
                {
                    BufferRestart(config, button);
                }

                return;
            }

            float timeline = config.AttackSeconds + _elapsed;
            if (timeline <= config.ChainEndSeconds + BoundaryEpsilon)
            {
                // Inside or before the window: chain (cutting the recovery), or remember the press.
                PressInChainWindow(timeline, button);
                return;
            }

            // The window has closed: only a press near the end of the recovery restarts the combo. Air moves never
            // restart one, since a ground move must not start in the air: their late presses are dropped.
            if (!ComboTimings.IsAirStep(step))
            {
                BufferRestart(config, button);
            }
        }

        /// <summary>Remembers a restart press made no more than the buffer before the recovery ends.</summary>
        private void BufferRestart(AttackStepConfig config, AttackButton button)
        {
            if (_timings.Opener(button) == 0)
            {
                return;
            }

            float untilEnd = config.RecoverySeconds - _elapsed;
            if (untilEnd <= _timings.InputBufferSeconds + BoundaryEpsilon)
            {
                _bufferedPress = true;
                _bufferedButton = button;
            }
        }

        /// <summary>
        /// Handles a press of a chain move (or its recovery) while the chain window has not closed.
        /// <paramref name="timeline"/> is the time since that attack started, which keeps counting through the
        /// recovery. A button with no successor from this move is dropped.
        /// </summary>
        private void PressInChainWindow(float timeline, AttackButton button)
        {
            int next = _timings.Successor(_state.Step, button);
            if (next == 0)
            {
                return;
            }

            AttackStepConfig config = _timings.GetStep(_state.Step);
            if (timeline + BoundaryEpsilon >= config.ChainStartSeconds)
            {
                if (timeline <= config.ChainEndSeconds + BoundaryEpsilon)
                {
                    if (_state.Phase == ComboPhase.Attack)
                    {
                        // A chain never cuts the active phase: the press is remembered and the next move starts
                        // when the active phase ends (see NextBoundary). The last button pressed wins.
                        _bufferedPress = true;
                        _bufferedButton = button;
                    }
                    else
                    {
                        ChainTo(next);
                    }
                }

                // After the window closed, the press is too late and is dropped.
                return;
            }

            if (config.ChainStartSeconds - timeline <= _timings.InputBufferSeconds + BoundaryEpsilon)
            {
                // A later press replaces an earlier one, so the last button pressed wins.
                _bufferedPress = true;
                _bufferedButton = button;
            }
        }

        /// <summary>
        /// When on the attack's timeline a remembered chain press starts the next move: the Chain window start,
        /// but never before the active phase ends.
        /// </summary>
        private static float ChainFireSeconds(AttackStepConfig config)
        {
            return Math.Max(config.ChainStartSeconds, config.AttackSeconds);
        }

        /// <summary>Time in the current state of its next boundary, and what crossing it does.</summary>
        private float NextBoundary(out BoundaryKind kind)
        {
            AttackStepConfig config = _timings.GetStep(_state.Step);
            float best = _state.Phase == ComboPhase.Recovery ? config.RecoverySeconds : config.AttackSeconds;
            kind = BoundaryKind.StateEnd;

            // A remembered chain press fires at the window start, or at the end of the active phase if that is
            // later, so a chain never cuts the active phase. That moment is at or after the attack's end when
            // the window opens inside the recovery.
            if (_bufferedPress && _timings.IsChainMove(_state.Step))
            {
                float offset = _state.Phase == ComboPhase.Recovery ? config.AttackSeconds : 0f;
                float untilWindow = ChainFireSeconds(config) - offset;

                // At the window start itself (a hit window opened there first, as edges win ties) it still chains.
                if (_elapsed <= untilWindow && untilWindow <= best)
                {
                    kind = BoundaryKind.Chain;
                    best = untilWindow;
                }
            }

            // Hit window edges win ties, so a window ending exactly at a chain or at the attack's end
            // closes first. Only attacks have windows; recoveries never do.
            if (_state.Phase == ComboPhase.Attack)
            {
                (float start, float end)[] windows = _timings.HitWindows(_state.Step);
                if (_hitIndex < windows.Length)
                {
                    if (_hitOpen)
                    {
                        if (windows[_hitIndex].end <= best)
                        {
                            kind = BoundaryKind.HitClose;
                            best = windows[_hitIndex].end;
                        }
                    }
                    else
                    {
                        // A window that starts where the previous one ended opens at once.
                        float open = Math.Max(windows[_hitIndex].start, _elapsed);
                        if (open <= best)
                        {
                            kind = BoundaryKind.HitOpen;
                            best = open;
                        }
                    }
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
                _hitIndex++;
                return;
            }

            if (kind == BoundaryKind.Chain)
            {
                ChainTo(_timings.Successor(_state.Step, _bufferedButton));
                return;
            }

            if (_state.Phase == ComboPhase.Attack)
            {
                SetState(new ComboState(ComboPhase.Recovery, _state.Step));
                return;
            }

            // Recovery ended: a remembered press restarts the combo without passing through idle.
            int opener = _bufferedPress ? _timings.Opener(_bufferedButton) : 0;
            if (opener != 0)
            {
                // Its own elapsed time is the recovery's length, so the end turn sees the move's full length.
                _elapsed = boundary;
                EnterAttack(opener);
            }
            else
            {
                _elapsed = boundary;
                SetState(ComboState.Idle);
            }
        }

        /// <summary>Starts <paramref name="step"/>.</summary>
        private void EnterAttack(int step)
        {
            _bufferedPress = false;
            _carriedLunge = false;
            SwingId++;
            SetState(new ComboState(ComboPhase.Attack, step));

            // A window that starts at 0 is open from the first moment, including for a press after Tick.
            (float start, float end)[] windows = _timings.HitWindows(step);
            if (windows.Length > 0 && windows[0].start <= 0f)
            {
                OpenHitWindow();
            }

            AttackStarted?.Invoke(step);
        }

        private void OpenHitWindow()
        {
            _hitOpen = true;
            _hitWindowId++;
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
            HitIndexThisTick = _hitIndex;
            HitWindowIdThisTick = _hitWindowId;
        }

        private void SetState(ComboState next)
        {
            // Leaving an attack early (chain or cancel) closes its window before the state changes.
            if (_hitOpen)
            {
                CloseHitWindow();
            }

            float turn = EndTurnOnLeaving(next);
            ComboState previous = _state;
            _state = next;
            _elapsed = 0f;
            _hitIndex = 0;
            if (turn != 0f)
            {
                MoveEndTurn?.Invoke(turn);
            }

            EndedWithTurn = turn != 0f;
            StateChanged?.Invoke(previous, next);
            EndedWithTurn = false;
        }

        /// <summary>
        /// The end turn applied by leaving the current state for <paramref name="next"/>: the move's degrees
        /// when the move ends (anything but entering its own recovery) at or after its turn frame, else 0.
        /// </summary>
        private float EndTurnOnLeaving(ComboState next)
        {
            if (_state.Phase == ComboPhase.Idle
                || (next.Phase == ComboPhase.Recovery && next.Step == _state.Step))
            {
                return 0f;
            }

            AttackStepConfig config = _timings.GetStep(_state.Step);
            if (!config.HasEndTurn || MoveSeconds + BoundaryEpsilon < config.EndTurnFromSeconds)
            {
                return 0f;
            }

            return config.endTurnDegrees;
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
