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

        /// <summary>Action path of the test set's attack. Bound to the middle mouse button only.</summary>
        public const string TestAttackActionPath = "Player/TestAttack";

        /// <summary>Index of the test set in the state machine. The main set is 0.</summary>
        private const int TestSet = 1;

        [Tooltip("Combo tuning. Required: attacks are disabled and an error is logged when it is missing or invalid.")]
        [SerializeField] private ComboConfig config;

        [Tooltip("Temporary test combo set, started by Player/TestAttack (middle mouse). Optional: leave empty to turn it off. Validated like the main config.")]
        [SerializeField] private ComboConfig testConfig;

        [Tooltip("Actions asset containing Player/Attack. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        [Tooltip("Optional. Freezes the combo while the player is in hitstop. Found on this object when empty.")]
        [SerializeField] private HitstopComponent hitstop;

        [Tooltip("Optional. Made invulnerable during a move's Invulnerability windows. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        private ComboStateMachine _machine;
        private InputAction _attackAction;
        private InputAction _testAttackAction;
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

        /// <summary>Raised when an attack starts, with its number (1 to 3, or 4 for the dash attack).</summary>
        public event Action<int> AttackStarted;

        /// <summary>The assigned combo config, or null. Used by editor Gizmos before Play mode.</summary>
        public ComboConfig Config => config;

        /// <summary>The optional test combo config, or null.</summary>
        public ComboConfig TestConfig => testConfig;

        /// <summary>
        /// The validated timings of the set the running (or last) combo uses: the main set or the test set. Null
        /// when the component is disabled by a bad config.
        /// </summary>
        public ComboTimings Timings => _machine?.Timings;

        /// <summary>True while the running (or last) combo uses the test set.</summary>
        public bool IsTestSetActive => _machine != null && _machine.ActiveSet == TestSet;

        public ComboState State => _machine?.State ?? ComboState.Idle;

        /// <summary>Seconds since the running attack started. See <see cref="ComboStateMachine.MoveSeconds"/>.</summary>
        public float MoveSeconds => _machine?.MoveSeconds ?? 0f;

        /// <summary>True while an attack or recovery is active.</summary>
        public bool IsBusy => _machine != null && _machine.IsBusy;

        /// <summary>Meters to move along the facing this frame.</summary>
        public float LungeDistanceThisTick => _machine?.LungeDistanceThisTick ?? 0f;

        /// <summary>The attack whose hit window was open this frame (1 to 3), or 0. See <see cref="ComboStateMachine.HitStepThisTick"/>.</summary>
        public int HitStepThisTick => _machine?.HitStepThisTick ?? 0;

        /// <summary>The swing that <see cref="HitStepThisTick"/> belongs to.</summary>
        public int HitSwingIdThisTick => _machine?.HitSwingIdThisTick ?? 0;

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
                Debug.LogError($"{nameof(PlayerCombat)} on '{name}' has no {nameof(ComboConfig)} assigned, so attacks are disabled.", this);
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

            ComboTimings testTimings = null;
            if (testConfig != null)
            {
                testTimings = testConfig.ToTimings();
                string testError = testTimings.Validate();
                if (testError != null)
                {
                    Debug.LogError($"{nameof(PlayerCombat)} on '{name}' has an invalid test combo config '{testConfig.name}': {testError} Attacks are disabled.", this);
                    enabled = false;
                    return;
                }
            }

            _machine = testTimings != null ? new ComboStateMachine(timings, testTimings) : new ComboStateMachine(timings);
            _machine.StateChanged += (from, to) =>
            {
                // Also covers a move cut short from outside Update (cancel, stun, death).
                SyncInvulnerability();
                StateChanged?.Invoke(from, to);
            };
            _machine.AttackStarted += step => AttackStarted?.Invoke(step);
            _attackAction = ResolveAttackAction();
            if (testTimings != null)
            {
                _testAttackAction = ResolveAction(TestAttackActionPath);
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
                _machine.PressAttack();
            }

            // The test set's press, read like the main one. Within a combo only the set that started it chains.
            if (_testAttackAction != null && _testAttackAction.WasPressedThisFrame() && gateOpen)
            {
                _machine.PressAttack(TestSet);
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
