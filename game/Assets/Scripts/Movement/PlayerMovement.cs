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

        private CharacterController _controller;
        private InputAction _moveAction;
        private MovementSolver _solver;
        private float _verticalVelocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _solver = new MovementSolver(transform.eulerAngles.y);
            _moveAction = ResolveMoveAction();
        }

        private void OnEnable()
        {
            _moveAction?.actionMap?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.actionMap?.Disable();
        }

        private void Update()
        {
            Vector2 input = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            float deltaTime = Time.deltaTime;

            var settings = new MovementSettings(maxSpeed, turnDegreesPerSecond);
            MovementState state = _solver.Step(input, ResolveCameraYaw(), deltaTime, settings);

            ApplyGravity(deltaTime);

            Vector3 displacement = state.Velocity * deltaTime;
            displacement.y = _verticalVelocity * deltaTime;
            _controller.Move(displacement);

            transform.rotation = Quaternion.Euler(0f, state.YawDegrees, 0f);
        }

        private void ApplyGravity(float deltaTime)
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedVerticalSpeed;
                return;
            }

            _verticalVelocity += gravity * deltaTime;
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
