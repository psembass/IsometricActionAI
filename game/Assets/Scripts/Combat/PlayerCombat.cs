using System;
using Game.Combat.Moves;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// Thin adapter between the Input System and <see cref="ComboStateMachine"/>. It ticks the combo
    /// with game time, then forwards this frame's attack press. All combo rules live in the state
    /// machine. Runs before <see cref="Game.Movement.PlayerMovement"/> and
    /// <see cref="Game.Movement.PlayerAnimation"/> (execution order -50) so both see this frame's state.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class PlayerCombat : MonoBehaviour, IMoveStateSource
    {
        /// <summary>Action path inside the actions asset. Bound to left mouse and gamepad West.</summary>
        private const string AttackActionPath = "Player/Attack";

        /// <summary>Action path of the strong attack. Bound to the middle mouse button only.</summary>
        public const string StrongAttackActionPath = "Player/StrongAttack";

        [Tooltip("Combo tuning: the two-button tree (ComboTreeConfig) or the linear three-attack fallback (ComboConfig). Required: attacks are disabled and an error is logged when it is missing or invalid.")]
        [SerializeField] private ComboConfigBase config;

        [Tooltip("Actions asset containing Player/Attack. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        [Tooltip("Optional. Freezes the combo while the player is in hitstop. Found on this object when empty.")]
        [SerializeField] private HitstopComponent hitstop;

        [Tooltip("Optional. Made invulnerable during a move's Invulnerability windows. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        private ComboStateMachine _machine;
        private InputAction _attackAction;
        private InputAction _strongAttackAction;
        private IAttackGate _attackGate;

        /// <summary>Raised on every combo state change. Subscribers can rely on this existing before Awake of other components.</summary>
        public event Action<ComboState, ComboState> StateChanged;

        /// <summary>The player's hitstop clock, or null without a <see cref="HitstopComponent"/>.</summary>
        public HitstopClock Hitstop => hitstop != null ? hitstop.Clock : null;

        /// <summary>Share of this frame the player's animator may play: below 1 during hitstop.</summary>
        public float HitstopTimeScale { get; private set; } = 1f;

        public MovePhase CurrentPhase => _machine?.CurrentPhase ?? MovePhase.None;

        public bool IsArmored => _machine != null && _machine.IsMoveWindowOpen(MoveWindowType.Armor);

        public bool InHitstop => hitstop != null && hitstop.Clock.IsActive;

        /// <summary>Raised when an attack starts, with its step number (see <see cref="ComboTimings"/>).</summary>
        public event Action<int> AttackStarted;

        /// <summary>
        /// Raised with the configured degrees when a move with an end turn ends (see
        /// <see cref="ComboStateMachine.MoveEndTurn"/>). Raised before <see cref="StateChanged"/>.
        /// </summary>
        public event Action<float> MoveEndTurn;

        /// <summary>True during the <see cref="StateChanged"/> of a transition that applied an end turn.</summary>
        public bool EndedWithTurn => _machine != null && _machine.EndedWithTurn;

        /// <summary>The assigned combo config, or null. Used by editor Gizmos before Play mode.</summary>
        public ComboConfigBase Config => config;

        /// <summary>The validated combo timings. Null when the component is disabled by a bad config.</summary>
        public ComboTimings Timings => _machine?.Timings;

        /// <summary>True when the combo has strong attacks (the tree), so a strong press can start one.</summary>
        public bool HasStrongAttack => Timings != null && Timings.StrongOpener != 0;

        /// <summary>True when the combo has the air attacks, so the first normal press of a jump starts AirAttack1.</summary>
        public bool HasAirCombo => Timings != null && Timings.HasAirCombo;

        /// <summary>
        /// Raised when an air move chains into the plunge, just before the combo goes idle. The mobility adapter
        /// starts the dive.
        /// </summary>
        public event Action PlungeRequested;

        public ComboState State => _machine?.State ?? ComboState.Idle;

        /// <summary>Seconds since the running attack started. See <see cref="ComboStateMachine.MoveSeconds"/>.</summary>
        public float MoveSeconds => _machine?.MoveSeconds ?? 0f;

        /// <summary>True while an attack or recovery is active.</summary>
        public bool IsBusy => _machine != null && _machine.IsBusy;

        /// <summary>Meters to move along the facing this frame.</summary>
        public float LungeDistanceThisTick => _machine?.LungeDistanceThisTick ?? 0f;

        /// <summary>The attack whose hit window was open this frame, or 0. See <see cref="ComboStateMachine.HitStepThisTick"/>.</summary>
        public int HitStepThisTick => _machine?.HitStepThisTick ?? 0;

        /// <summary>The attack swing that <see cref="HitStepThisTick"/> belongs to (for the guard's counter bonus).</summary>
        public int HitSwingIdThisTick => _machine?.HitSwingIdThisTick ?? 0;

        /// <summary>Which of the attack's hit windows was open this frame (0 is the first).</summary>
        public int HitIndexThisTick => _machine?.HitIndexThisTick ?? 0;

        /// <summary>A number unique to the hit window open this frame: a target is hit once per hit window.</summary>
        public int HitWindowIdThisTick => _machine?.HitWindowIdThisTick ?? 0;

        /// <summary>True while an attack's hit window is open.</summary>
        public bool IsHitWindowOpen => _machine != null && _machine.IsHitWindowOpen;

        /// <summary>Incremented on every attack start.</summary>
        public int SwingId => _machine?.SwingId ?? 0;

        private void Awake()
        {
            if (hitstop == null)
            {
                hitstop = GetComponent<HitstopComponent>();
            }

            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (config == null)
            {
                Debug.LogError($"{nameof(PlayerCombat)} on '{name}' has no combo config assigned, so attacks are disabled.", this);
                enabled = false;
                return;
            }

            ComboTimings timings = config.ToTimings();
            string error = timings.Validate();
            if (error != null)
            {
                Debug.LogError($"{nameof(PlayerCombat)} on '{name}' has an invalid combo config '{config.name}': {error} Attacks are disabled.", this);
                enabled = false;
                return;
            }

            _machine = new ComboStateMachine(timings);
            _machine.MoveEndTurn += degrees => MoveEndTurn?.Invoke(degrees);
            _machine.StateChanged += (from, to) =>
            {
                // Also covers a move cut short from outside Update (cancel, stun, death).
                SyncInvulnerability();
                StateChanged?.Invoke(from, to);
            };
            _machine.AttackStarted += step => AttackStarted?.Invoke(step);
            _machine.PlungeRequested += () => PlungeRequested?.Invoke();
            _attackAction = ResolveAttackAction();
            if (timings.StrongOpener != 0)
            {
                _strongAttackAction = ResolveAction(StrongAttackActionPath);
            }
        }

        private void OnEnable()
        {
            // PlayerMovement.OnDisable turns the whole Player map off, so both components enable it.
            _attackAction?.actionMap?.Enable();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (hitstop != null)
            {
                float filtered = hitstop.Clock.Filter(deltaTime);
                HitstopTimeScale = hitstop.Clock.TimeScaleFor(deltaTime, filtered);
                deltaTime = filtered;
            }

            _machine.Tick(deltaTime);
            SyncInvulnerability();

            // WasPressedThisFrame fires once per press, so holding the button never repeats.
            bool gateOpen = _attackGate == null || !_attackGate.BlocksAttackPress;
            if (_attackAction != null && _attackAction.WasPressedThisFrame() && gateOpen)
            {
                _machine.PressAttack(AttackButton.Normal);
            }

            // The strong press, read like the normal one. The combo tree decides what it starts.
            if (_strongAttackAction != null && _strongAttackAction.WasPressedThisFrame() && gateOpen)
            {
                _machine.PressAttack(AttackButton.Strong);
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.RemoveInvulnerability(this);
            }
        }

        private void SyncInvulnerability()
        {
            if (health != null)
            {
                health.SetInvulnerability(this, _machine.IsMoveWindowOpen(MoveWindowType.Invulnerability));
            }
        }

        /// <summary>Registers the component that may veto attack presses (dash and jump). Pass null to clear it.</summary>
        public void SetAttackGate(IAttackGate gate)
        {
            _attackGate = gate;
        }

        /// <summary>
        /// Starts the dash attack (step 4) at once, ending any attack or recovery. Called by the mobility
        /// adapter when an attack press arrives during a forward dash. Does nothing while attacks are disabled.
        /// </summary>
        public void StartDashAttack()
        {
            _machine?.StartDashAttack();
        }

        /// <summary>
        /// As <see cref="StartDashAttack()"/>, but the attack carries on the dash's remaining movement
        /// (<paramref name="carriedDistance"/> m over <paramref name="carriedSeconds"/>) instead of its own lunge.
        /// </summary>
        /// <summary>Starts AirAttack1 at once, for the first normal press of a jump. Does nothing without air moves.</summary>
        public void StartAirAttack()
        {
            _machine?.StartAirAttack();
        }

        /// <summary>Starts the plunge slam at once: the landing of a downward air attack.</summary>
        public void StartPlunge()
        {
            _machine?.StartPlunge();
        }

        public void StartDashAttack(float carriedDistance, float carriedSeconds)
        {
            _machine?.StartDashAttack(carriedDistance, carriedSeconds);
        }

        /// <summary>
        /// Asks to end the combo for dodge or jump, which call this before starting their own state. Returns
        /// false, and the combo continues, when the running move's Cancel window is closed. Returns true when
        /// the combo ended or there was nothing to cancel (idle, or attacks disabled).
        /// </summary>
        public bool TryCancel()
        {
            return _machine == null || _machine.TryCancel();
        }

        /// <summary>Ends the combo at once, whatever its Cancel windows say. For death and stun.</summary>
        [ContextMenu("Force End Combo")]
        public void ForceEnd()
        {
            _machine?.ForceEnd();
        }

        private InputAction ResolveAttackAction()
        {
            return ResolveAction(AttackActionPath);
        }

        private InputAction ResolveAction(string path)
        {
            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerCombat)} has no input actions: assign one, or set project-wide actions in Project Settings > Input System Package.",
                    this);
                return null;
            }

            InputAction action = asset.FindAction(path, throwIfNotFound: false);
            if (action == null)
            {
                Debug.LogError($"{nameof(PlayerCombat)}: action '{path}' was not found in '{asset.name}'.", this);
            }

            return action;
        }
    }
}
