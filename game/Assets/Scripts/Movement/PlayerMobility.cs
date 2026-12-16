using System;
using System.Collections.Generic;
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
    /// during a dash's movement and while airborne; in the air a normal press starts the jump's air combo
    /// (once per jump) or a plunge, a strong press starts a plunge, and the plunge's landing starts the combo's
    /// plunge slam. During an air attack presses go to the combo, which chains to AirAttack2 or requests the plunge.
    /// <para>
    /// Dash magnet: when a dash with move input starts and an enemy stands in a cone around its direction, the
    /// dash turns straight at it, the player faces it, and the dash stops at attack range in front of it. The dash
    /// attack does the same with its own, wider magnet. The rules live in <see cref="DashMagnet"/>; enemies are
    /// found once per press with an overlap and the hurtbox registry, never per frame.
    /// </para>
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

        [Tooltip("Layers searched for enemies that pull a dash (their hurtboxes).")]
        [SerializeField] private LayerMask magnetMask = ~0;

        [Tooltip("Most colliders one magnet search can return.")]
        [SerializeField, Min(1)] private int maxMagnetColliders = 32;

        private readonly List<Vector3> _magnetTargets = new List<Vector3>();
        private Collider[] _magnetBuffer;
        private DashMagnetSettings _dashMagnet;
        private DashMagnetSettings _dashAttackMagnet;
        private CharacterController _controller;
        private MobilityStateMachine _machine;
        private InputAction _dashAction;
        private InputAction _jumpAction;
        private InputAction _attackAction;

        // The strong attack (PlayerCombat.StrongAttackActionPath). Only read to cut a dash recovery or a landing:
        // the dash attack and plunge stay on the normal attack.
        private InputAction _strongAttackAction;
        private InputAction _moveAction;
        private bool _invulnerabilityWritten;

        // The frame whose attack press this adapter used (to start AirAttack1), so PlayerCombat does not read it too.
        private int _consumedPressFrame = -1;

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

        /// <summary>Vertical velocity the plunge or an air attack imposes this frame, or null when gravity applies.</summary>
        public float? HeldVerticalVelocity => _machine?.HeldVerticalVelocity;

        /// <inheritdoc />
        public bool BlocksAttackPress
        {
            get
            {
                MobilityPhase phase = Phase;
                return phase == MobilityPhase.Dash || phase == MobilityPhase.Rising || phase == MobilityPhase.Falling
                    || phase == MobilityPhase.Plunge || (stun != null && stun.IsStunned)
                    || _consumedPressFrame == Time.frameCount;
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

            _dashMagnet = config.ToDashMagnet();
            _dashAttackMagnet = config.ToDashAttackMagnet();
            string magnetError = _dashMagnet.Validate("Dash magnet") ?? _dashAttackMagnet.Validate("Dash attack magnet");
            if (magnetError != null)
            {
                // The dash still works without its magnet.
                Debug.LogError($"{nameof(PlayerMobility)} on '{name}' has an invalid magnet in '{config.name}': {magnetError} The magnet is off.", this);
                _dashMagnet = null;
                _dashAttackMagnet = null;
            }

            Timings = timings;
            _machine = new MobilityStateMachine(timings);
            _machine.PhaseChanged += (from, to) => PhaseChanged?.Invoke(from, to);

            ResolveActions();
            if (combat != null)
            {
                combat.SetAttackGate(this);
                combat.StateChanged += OnComboStateChanged;
                combat.PlungeRequested += OnPlungeRequested;
            }
        }

        private void OnDestroy()
        {
            if (combat != null)
            {
                combat.StateChanged -= OnComboStateChanged;
                combat.PlungeRequested -= OnPlungeRequested;
            }
        }

        // The air combo ended without a plunge (its move ended, a stun or a forced end): fall on from here.
        private void OnComboStateChanged(ComboState from, ComboState to)
        {
            if (to.Phase == ComboPhase.Idle && _machine != null)
            {
                _machine.EndAirAttack();
            }
        }

        // An air move chained into the plunge: the dive starts from the air attack's height.
        private void OnPlungeRequested()
        {
            _machine?.TryPlunge();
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

            // The ground ended an air attack (only with a fall speed above 0): the jump lands, the combo ends.
            if (_machine.AirAttackLandedThisTick && combat != null)
            {
                combat.ForceEnd();
            }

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
                StartDash(input);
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
            else if (WasPressed(_strongAttackAction) && !(stun != null && stun.IsStunned)
                && combat != null && combat.HasStrongAttack)
            {
                ArbitrateStrongAttackPress();
            }

            WriteInvulnerability(_machine.IsInvulnerable);
        }

        /// <summary>Ends everything at once (death): dash, jump and invulnerability.</summary>
        public void Stop()
        {
            _machine?.Stop();
            ClearInvulnerability();
        }

        /// <summary>
        /// A strong press cuts a dash recovery or a landing like an attack press (PlayerCombat then starts S from
        /// idle). In the air it starts a plunge. During a dash's movement it is dropped: no dash attack from it.
        /// During an air attack it goes to the combo, which may chain it into the plunge.
        /// </summary>
        private void ArbitrateStrongAttackPress()
        {
            MobilityPhase phase = _machine.Phase;
            if (phase == MobilityPhase.DashRecovery || phase == MobilityPhase.Landing)
            {
                _machine.EndForAction();
            }
            else if (phase == MobilityPhase.Rising || phase == MobilityPhase.Falling)
            {
                _machine.TryPlunge();
            }
        }

        private void ArbitrateAttackPress()
        {
            switch (_machine.Phase)
            {
                case MobilityPhase.Dash:
                    // Only a forward dash turns into the dash attack; other dashes drop the press (the gate).
                    Vector3 dashDirection = _machine.DashDirectionVector;
                    if (_machine.EndForDashAttack() && combat != null)
                    {
                        StartDashAttack(dashDirection);
                    }

                    break;

                case MobilityPhase.Rising:
                case MobilityPhase.Falling:
                    // The jump's first press starts the air combo; otherwise (or without air moves) the press
                    // becomes a plunge: hang, dive, and slam on landing.
                    if (combat != null && combat.HasAirCombo && _machine.TryAirAttack())
                    {
                        // The phase change comes first, so the attack's crossfade is the last one this frame.
                        combat.StartAirAttack();
                        _consumedPressFrame = Time.frameCount;
                    }
                    else
                    {
                        _machine.TryPlunge();
                    }

                    break;

                case MobilityPhase.DashRecovery:
                case MobilityPhase.Landing:
                    // The press cuts the recovery; PlayerCombat then sees it as a normal Attack1 from idle.
                    _machine.EndForAction();
                    break;
            }
        }

        // A dash with input pulls toward the enemy closest to its line; with no input (the back dodge) it never does.
        private void StartDash(Vector2 input)
        {
            if (input.magnitude > MovementSolver.InputEpsilon
                && TryMagnet(DashDirection.Resolve(input, movement.CameraYaw, movement.FacingYaw), Timings.DashDistance, _dashMagnet, out DashMagnetPlan plan))
            {
                // Facing the enemy first makes this a forward dash, so an attack press turns it into the dash attack.
                movement.FaceDirection(plan.Direction);
                _machine.TryDash(plan.Direction, plan.Distance, movement.FacingYaw);
                return;
            }

            _machine.TryDash(input, movement.CameraYaw, movement.FacingYaw);
        }

        // The attack carries on the dash's remaining distance, so without a magnet the total matches a plain dash.
        // With one it heads straight at the enemy and may reach a little further, at the dash's speed.
        private void StartDashAttack(Vector3 dashDirection)
        {
            float distance = _machine.DashRemainingDistance;
            float seconds = _machine.DashRemainingSeconds;
            if (!TryMagnet(dashDirection, distance, _dashAttackMagnet, out DashMagnetPlan plan))
            {
                combat.StartDashAttack(distance, seconds);
                return;
            }

            float speed = Timings.DashDistance / Timings.DashDuration;
            float carriedSeconds = speed > 0f ? plan.Distance / speed : 0f;
            // The carried movement only runs during the attack phase, so a long pull is sped up to fit.
            if (combat.Timings != null)
            {
                carriedSeconds = Mathf.Min(carriedSeconds, combat.Timings.DashAttack.AttackSeconds);
            }

            combat.StartDashAttack(plan.Distance, carriedSeconds);
            // After the start: the attack snaps the facing to the held input, the magnet overrides it.
            movement.FaceDirection(plan.Direction);
        }

        private bool TryMagnet(Vector3 aim, float maxDistance, DashMagnetSettings settings, out DashMagnetPlan plan)
        {
            plan = default;
            if (settings == null || !settings.IsEnabled)
            {
                return false;
            }

            Vector3 origin = transform.position;
            CollectMagnetTargets(origin, settings.Range);
            int index = DashMagnet.SelectTarget(origin, aim, _magnetTargets, _magnetTargets.Count, settings);
            if (index < 0)
            {
                return false;
            }

            plan = DashMagnet.Plan(origin, _magnetTargets[index], maxDistance, aim, settings);
            return true;
        }

        // Living enemies' root positions within the range. An enemy with several colliders is listed more than once,
        // which does not change the pick.
        private void CollectMagnetTargets(Vector3 origin, float range)
        {
            _magnetTargets.Clear();
            _magnetBuffer ??= new Collider[Mathf.Max(1, maxMagnetColliders)];
            int count = Physics.OverlapSphereNonAlloc(origin, range, _magnetBuffer, magnetMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (HurtboxRegistry.TryGet(_magnetBuffer[i], out Hurtbox hurtbox)
                    && hurtbox.HealthComponent != null
                    && !hurtbox.HealthComponent.IsDead
                    && TeamRules.CanHit(Team.Player, hurtbox.Team))
                {
                    _magnetTargets.Add(hurtbox.HealthComponent.transform.position);
                }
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
            _strongAttackAction = Find(asset, PlayerCombat.StrongAttackActionPath);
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
