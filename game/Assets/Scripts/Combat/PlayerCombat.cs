using System;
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
    public sealed class PlayerCombat : MonoBehaviour
    {
        /// <summary>Action path inside the actions asset. Bound to left mouse and gamepad West.</summary>
        private const string AttackActionPath = "Player/Attack";

        [Tooltip("Combo tuning. Required: attacks are disabled and an error is logged when it is missing or invalid.")]
        [SerializeField] private ComboConfig config;

        [Tooltip("Actions asset containing Player/Attack. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        private ComboStateMachine _machine;
        private InputAction _attackAction;
        private IAttackGate _attackGate;

        /// <summary>Raised on every combo state change. Subscribers can rely on this existing before Awake of other components.</summary>
        public event Action<ComboState, ComboState> StateChanged;

        /// <summary>Raised when an attack starts, with its number (1 to 3, or 4 for the dash attack).</summary>
        public event Action<int> AttackStarted;

        /// <summary>The assigned combo config, or null. Used by editor Gizmos before Play mode.</summary>
        public ComboConfig Config => config;

        /// <summary>The validated timings in use, or null when the component is disabled by a bad config.</summary>
        public ComboTimings Timings { get; private set; }

        public ComboState State => _machine?.State ?? ComboState.Idle;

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

            Timings = timings;
            _machine = new ComboStateMachine(timings);
            _machine.StateChanged += (from, to) => StateChanged?.Invoke(from, to);
            _machine.AttackStarted += step => AttackStarted?.Invoke(step);
            _attackAction = ResolveAttackAction();
        }

        private void OnEnable()
        {
            // PlayerMovement.OnDisable turns the whole Player map off, so both components enable it.
            _attackAction?.actionMap?.Enable();
        }

        private void Update()
        {
            _machine.Tick(Time.deltaTime);

            // WasPressedThisFrame fires once per press, so holding the button never repeats.
            if (_attackAction != null && _attackAction.WasPressedThisFrame()
                && (_attackGate == null || !_attackGate.BlocksAttackPress))
            {
                _machine.PressAttack();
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
        public void StartDashAttack(float carriedDistance, float carriedSeconds)
        {
            _machine?.StartDashAttack(carriedDistance, carriedSeconds);
        }

        /// <summary>Ends the combo at once. Dodge and jump call this before starting their own state.</summary>
        [ContextMenu("Cancel Combo")]
        public void Cancel()
        {
            _machine?.Cancel();
        }

        private InputAction ResolveAttackAction()
        {
            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerCombat)} has no input actions: assign one, or set project-wide actions in Project Settings > Input System Package.",
                    this);
                return null;
            }

            InputAction action = asset.FindAction(AttackActionPath, throwIfNotFound: false);
            if (action == null)
            {
                Debug.LogError($"{nameof(PlayerCombat)}: action '{AttackActionPath}' was not found in '{asset.name}'.", this);
            }

            return action;
        }
    }
}
