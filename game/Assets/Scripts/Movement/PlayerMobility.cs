using System;
using Game.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Movement
{
    /// <summary>
    /// Thin adapter between the Input System and <see cref="MobilityStateMachine"/>. Each frame it ticks
    /// the machine, arbitrates this frame's Dash, Jump and Attack presses against the combo, and writes
    /// the invulnerability flag to the player's health. All dash and jump rules live in the machine.
    /// Runs before <see cref="PlayerCombat"/> (-50) and <see cref="PlayerMovement"/> (0), so both see this
    /// frame's decision. It is the attack gate of <see cref="PlayerCombat"/>: attack presses are dropped
    /// during a dash's movement and while airborne; in the air the press starts a plunge instead, and the
    /// plunge's landing starts the combo's plunge slam.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerMobility : MonoBehaviour, IAttackGate
    {
        private const string DashActionPath = "Player/Dash";
        private const string JumpActionPath = "Player/Jump";
        private const string AttackActionPath = "Player/Attack";
        private const string MoveActionPath = "Player/Move";

        [Tooltip("Dash and jump tuning. Required: dash and jump are disabled and an error is logged when it is missing or invalid.")]
        [SerializeField] private MobilityConfig config;

        [Tooltip("Actions asset containing the Player actions. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        [Tooltip("Found on this object when empty.")]
        [SerializeField] private PlayerMovement movement;

        [Tooltip("Found on this object when empty.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("Receives the invulnerability flag. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Optional. While stunned, Dash, Jump and attack presses are dropped. Found on this object when empty.")]
        [SerializeField] private PlayerStun stun;

        private CharacterController _controller;
        private MobilityStateMachine _machine;
        private InputAction _dashAction;
        private InputAction _jumpAction;
        private InputAction _attackAction;
        private InputAction _moveAction;
        private bool _invulnerabilityWritten;

        /// <summary>Raised on every phase change, with the phase left and the phase entered.</summary>
        public event Action<MobilityPhase, MobilityPhase> PhaseChanged;

        /// <summary>The validated timings in use, or null when the component is disabled by a bad config.</summary>
        public MobilityTimings Timings { get; private set; }

        public MobilityPhase Phase => _machine?.Phase ?? MobilityPhase.None;

        public DashKind DashKind => _machine?.DashKind ?? DashKind.Forward;

        /// <summary>World displacement of the dash this frame.</summary>
        public Vector3 DashDisplacementThisTick => _machine?.DashDisplacementThisTick ?? Vector3.zero;

        /// <summary>Vertical launch speed on the takeoff frame, otherwise 0.</summary>
        public float LaunchSpeedThisTick => _machine?.LaunchSpeedThisTick ?? 0f;

        /// <summary>Vertical velocity the plunge imposes this frame, or null outside a plunge.</summary>
        public float? PlungeVerticalVelocity => _machine?.PlungeVerticalVelocity;

        /// <inheritdoc />
        public bool BlocksAttackPress
        {
            get
            {
                MobilityPhase phase = Phase;
                return phase == MobilityPhase.Dash || phase == MobilityPhase.Rising || phase == MobilityPhase.Falling
                    || phase == MobilityPhase.Plunge || (stun != null && stun.IsStunned);
            }
        }

        /// <summary>
        /// Ends a dash recovery or a landing at once because a stun cuts it. Does nothing in any other phase,
        /// so a stunned player in the air keeps its jump phases and falls on.
        /// </summary>
        public void EndForAction()
        {
            _machine?.EndForAction();
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (health == null) health = GetComponent<HealthComponent>();
            if (stun == null) stun = GetComponent<PlayerStun>();

            if (config == null)
            {
                Debug.LogError($"{nameof(PlayerMobility)} on '{name}' has no {nameof(MobilityConfig)} assigned, so dash and jump are disabled.", this);
                enabled = false;
                return;
            }

            if (movement == null)
            {
                Debug.LogError($"{nameof(PlayerMobility)} on '{name}' needs a {nameof(PlayerMovement)}, so dash and jump are disabled.", this);
                enabled = false;
                return;
            }

            MobilityTimings timings = config.ToTimings(movement.Gravity);
            string error = timings.Validate();
            if (error != null)
            {
                Debug.LogError($"{nameof(PlayerMobility)} on '{name}' has an invalid mobility config '{config.name}': {error} Dash and jump are disabled.", this);
                enabled = false;
                return;
            }

            Timings = timings;
            _machine = new MobilityStateMachine(timings);
            _machine.PhaseChanged += (from, to) => PhaseChanged?.Invoke(from, to);

            ResolveActions();
            if (combat != null)
            {
                combat.SetAttackGate(this);
            }
        }

        private void OnEnable()
        {
            // PlayerMovement and PlayerCombat enable the Player map too; whichever is enabled first wins.
            _dashAction?.actionMap?.Enable();
        }

        private void OnDisable()
        {
            ClearInvulnerability();
        }

        private void Update()
        {
            _machine.Tick(Time.deltaTime, _controller.isGrounded, movement.VerticalVelocity);

            // The plunge touched the ground: the slam is a combo attack. A stunned player just lands.
            if (_machine.PlungeLandedThisTick && combat != null && !(stun != null && stun.IsStunned))
            {
                combat.StartPlunge();
            }

            // A Dash press while stunned is dropped, not remembered: the player dashes before a hit or after the stun.
            // The combo's Cancel window can refuse: then the press is dropped and the attack carries on.
            if (WasPressed(_dashAction) && !(stun != null && stun.IsStunned) && _machine.CanDash
                && (combat == null || combat.TryCancel()))
            {
                // Cancel first, then start: the dash's crossfade is then the last one this frame.
                Vector2 input = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
                _machine.TryDash(input, movement.CameraYaw, movement.FacingYaw);
            }

            // A Jump press while stunned is dropped, not remembered.
            if (WasPressed(_jumpAction) && !(stun != null && stun.IsStunned) && _machine.CanJump(_controller.isGrounded)
                && (combat == null || combat.TryCancel()))
            {
                _machine.TryJump(_controller.isGrounded);
            }

            if (WasPressed(_attackAction) && !(stun != null && stun.IsStunned))
            {
                ArbitrateAttackPress();
            }

            WriteInvulnerability(_machine.IsInvulnerable);
        }

        /// <summary>Ends everything at once (death): dash, jump and invulnerability.</summary>
        public void Stop()
        {
            _machine?.Stop();
            ClearInvulnerability();
        }

        private void ArbitrateAttackPress()
        {
            switch (_machine.Phase)
            {
                case MobilityPhase.Dash:
                    // Only a forward dash turns into the dash attack; other dashes drop the press (the gate).
                    if (_machine.EndForDashAttack() && combat != null)
                    {
                        // The attack carries on the dash's remaining distance, so the total matches a plain dash.
                        combat.StartDashAttack(_machine.DashRemainingDistance, _machine.DashRemainingSeconds);
                    }

                    break;

                case MobilityPhase.Rising:
                case MobilityPhase.Falling:
                    // In the air the press becomes a plunge: hang, dive, and slam on landing.
                    _machine.TryPlunge();
                    break;

                case MobilityPhase.DashRecovery:
                case MobilityPhase.Landing:
                    // The press cuts the recovery; PlayerCombat then sees it as a normal Attack1 from idle.
                    _machine.EndForAction();
                    break;
            }
        }

        private void WriteInvulnerability(bool value)
        {
            if (health == null || value == _invulnerabilityWritten)
            {
                return;
            }

            health.IsInvulnerable = value;
            _invulnerabilityWritten = value;
        }

        private void ClearInvulnerability()
        {
            WriteInvulnerability(false);
        }

        private static bool WasPressed(InputAction action)
        {
            return action != null && action.WasPressedThisFrame();
        }

        private void ResolveActions()
        {
            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerMobility)} has no input actions: assign one, or set project-wide actions in Project Settings > Input System Package.",
                    this);
                return;
            }

            _dashAction = Find(asset, DashActionPath);
            _jumpAction = Find(asset, JumpActionPath);
            _attackAction = Find(asset, AttackActionPath);
            _moveAction = Find(asset, MoveActionPath);
        }

        private InputAction Find(InputActionAsset asset, string path)
        {
            InputAction action = asset.FindAction(path, throwIfNotFound: false);
            if (action == null)
            {
                Debug.LogError($"{nameof(PlayerMobility)}: action '{path}' was not found in '{asset.name}'.", this);
            }

            return action;
        }
    }
}
