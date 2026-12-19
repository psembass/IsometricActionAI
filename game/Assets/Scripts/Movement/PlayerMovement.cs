using Game.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Movement
{
    /// <summary>
    /// Thin adapter between the Input System and <see cref="MovementSolver"/>. It reads the move
    /// action, resolves the camera yaw, and applies the solver's result through the
    /// <see cref="CharacterController"/> so future greybox walls stop the player. All movement rules
    /// live in the solver; nothing here decides speed, stopping or facing.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerMovement : MonoBehaviour
    {
        /// <summary>Action path inside the actions asset. Bound to WASD, arrows and the left stick.</summary>
        private const string MoveActionPath = "Player/Move";

        [Header("Movement")]
        [SerializeField, Min(0f)] private float maxSpeed = MovementSettings.DefaultMaxSpeed;
        [SerializeField, Min(0f)] private float turnDegreesPerSecond = MovementSettings.DefaultTurnDegreesPerSecond;

        [Header("Camera")]
        [Tooltip("Yaw source for camera-relative movement. May be left empty until the isometric camera exists.")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField, Range(-180f, 180f)] private float fallbackYawDegrees;

        [Header("Input")]
        [Tooltip("Actions asset containing Player/Move. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Grounding")]
        [SerializeField] private float gravity = -25f;
        [SerializeField] private float groundedVerticalSpeed = -2f;

        [Header("Combat")]
        [Tooltip("Optional. While its combo is active, move input is ignored and the attack lunge moves the player. Found on this object when empty.")]
        [SerializeField] private PlayerCombat combat;

        [Header("Mobility")]
        [Tooltip("Optional. Supplies the dash displacement, the jump launch and the phases that freeze or hold movement. Found on this object when empty.")]
        [SerializeField] private PlayerMobility mobility;

        [Header("Stun")]
        [Tooltip("Optional. While it is stunned, move input is ignored and the player does not turn; gravity still applies. Found on this object when empty.")]
        [SerializeField] private PlayerStun stun;

        [Header("Guard")]
        [Tooltip("Optional. While the guard is up the player stands still but turns toward the move input, to aim the block. Found on this object when empty.")]
        [SerializeField] private PlayerGuard guard;

        private CharacterController _controller;
        private InputAction _moveAction;
        private MovementSolver _solver;
        private float _verticalVelocity;
        private bool _dead;

        /// <summary>Vertical speed in m/s after the last update. Read by <see cref="PlayerMobility"/> to detect the apex.</summary>
        public float VerticalVelocity => _verticalVelocity;

        /// <summary>The player's gravity in m/s² (negative), the single source for the jump's launch speed.</summary>
        public float Gravity => gravity;

        /// <summary>Yaw of the camera the move input is read in.</summary>
        public float CameraYaw => ResolveCameraYaw();

        /// <summary>The player's current facing in degrees, where 0 looks along world +Z.</summary>
        public float FacingYaw => _solver != null ? _solver.YawDegrees : transform.eulerAngles.y;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _solver = new MovementSolver(transform.eulerAngles.y);
            _moveAction = ResolveMoveAction();
            if (combat == null)
            {
                combat = GetComponent<PlayerCombat>();
            }

            if (mobility == null)
            {
                mobility = GetComponent<PlayerMobility>();
            }

            if (stun == null)
            {
                stun = GetComponent<PlayerStun>();
            }

            if (guard == null)
            {
                guard = GetComponent<PlayerGuard>();
            }
        }

        /// <summary>
        /// Death: locks every Player input (the whole action map, as disabling this component used to),
        /// stops all horizontal motion and turning, but keeps applying gravity so an airborne player falls
        /// to the ground instead of floating.
        /// </summary>
        public void EnterDeadMode() => Freeze();

        /// <summary>
        /// Run end (victory): the same lock as death — no Player input, no horizontal motion or turning,
        /// gravity still applies. The animator is left alone, so the player stands in idle locomotion.
        /// </summary>
        public void Freeze()
        {
            _dead = true;
            _moveAction?.actionMap?.Disable();
        }

        private void OnEnable()
        {
            _moveAction?.actionMap?.Enable();
            if (combat != null)
            {
                combat.AttackStarted += OnAttackStarted;
                combat.MoveEndTurn += OnMoveEndTurn;
            }
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.AttackStarted -= OnAttackStarted;
                combat.MoveEndTurn -= OnMoveEndTurn;
            }

            _moveAction?.actionMap?.Disable();
        }

        // Relies on PlayerCombat running first (execution order -50) so its state is this frame's.
        private void Update()
        {
            float deltaTime = Time.deltaTime;
            Vector3 displacement = _dead ? Vector3.zero : HorizontalDisplacement(deltaTime);

            if (mobility != null && mobility.LaunchSpeedThisTick > 0f)
            {
                _verticalVelocity = mobility.LaunchSpeedThisTick;
            }

            float? held = mobility != null ? mobility.HeldVerticalVelocity : null;
            if (held.HasValue)
            {
                // The plunge or an air attack owns the vertical motion: a hang (0) or a constant speed, no gravity.
                _verticalVelocity = held.Value;
                displacement.y = held.Value * deltaTime;
            }
            else
            {
                VerticalStep vertical = VerticalMotion.Step(_verticalVelocity, gravity, deltaTime, _controller.isGrounded, groundedVerticalSpeed);
                _verticalVelocity = vertical.Velocity;
                displacement.y = vertical.Displacement;
            }

            _controller.Move(displacement);
        }

        private Vector3 HorizontalDisplacement(float deltaTime)
        {
            MobilityPhase phase = mobility != null ? mobility.Phase : MobilityPhase.None;
            bool attacking = combat != null && combat.IsBusy;
            Vector3 displacement = Vector3.zero;

            // The dash's last tick moves the player and ends the dash in the same update, so the phase
            // already reads DashRecovery then: check the displacement, not only the phase.
            Vector3 dashDisplacement = mobility != null ? mobility.DashDisplacementThisTick : Vector3.zero;
            if (phase == MobilityPhase.Dash || dashDisplacement != Vector3.zero)
            {
                // Only the dash moves the player, and facing is held: no solver step, no turning.
                displacement = dashDisplacement;
            }
            else if (!attacking && phase != MobilityPhase.DashRecovery && phase != MobilityPhase.Landing
                && phase != MobilityPhase.Plunge && phase != MobilityPhase.AirAttack
                && !(stun != null && stun.IsStunned))
            {
                // Not stunned: a stun skips this step, so the player neither moves nor turns.
                Vector2 input = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
                bool guarding = guard != null && guard.IsGuarding;
                var settings = new MovementSettings(guarding ? 0f : maxSpeed, turnDegreesPerSecond);
                MovementState state = _solver.Step(input, ResolveCameraYaw(), deltaTime, settings);
                displacement = state.Velocity * deltaTime;
                transform.rotation = Quaternion.Euler(0f, state.YawDegrees, 0f);
            }

            // The lunge is applied even on the frame an attack ends, so its distance is never lost.
            if (combat != null)
            {
                displacement += transform.forward * combat.LungeDistanceThisTick;
            }

            return displacement;
        }

        /// <summary>
        /// Turns the player at once to a world direction (ground plane), for the dash magnet. The next movement
        /// step turns from there. Does nothing when dead or for a zero direction.
        /// </summary>
        public void FaceDirection(Vector3 direction)
        {
            if (_dead || _solver == null)
            {
                return;
            }

            _solver.FaceDirection(direction);
            transform.rotation = Quaternion.Euler(0f, _solver.YawDegrees, 0f);
        }

        /// <summary>Snaps facing to the held move direction once, as each attack starts.</summary>
        private void OnAttackStarted(int step)
        {
            if (_dead)
            {
                return;
            }

            Vector2 input = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            _solver.SnapFacing(input, ResolveCameraYaw());
            transform.rotation = Quaternion.Euler(0f, _solver.YawDegrees, 0f);
        }

        /// <summary>
        /// Turns the facing at once by <paramref name="degrees"/> when a move with an end turn ends (NS leaves the
        /// player facing backward). Raised before the combo's state change, so an action that cancelled the move
        /// (a dash) reads the turned facing.
        /// </summary>
        private void OnMoveEndTurn(float degrees)
        {
            if (_dead || _solver == null)
            {
                return;
            }

            float yaw = (_solver.YawDegrees + degrees) * Mathf.Deg2Rad;
            _solver.FaceDirection(new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)));
            transform.rotation = Quaternion.Euler(0f, _solver.YawDegrees, 0f);
        }

        /// <summary>Camera yaw is cached as a reference; the fallback keeps movement usable before the camera exists.</summary>
        private float ResolveCameraYaw()
        {
            return cameraTransform != null ? cameraTransform.eulerAngles.y : fallbackYawDegrees;
        }

        private InputAction ResolveMoveAction()
        {
            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerMovement)} has no input actions: assign one, or set project-wide actions in Project Settings > Input System Package.",
                    this);
                return null;
            }

            InputAction action = asset.FindAction(MoveActionPath, throwIfNotFound: false);
            if (action == null)
            {
                Debug.LogError($"{nameof(PlayerMovement)}: action '{MoveActionPath}' was not found in '{asset.name}'.", this);
            }

            return action;
        }
    }
}
