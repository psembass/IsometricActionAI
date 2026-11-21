using UnityEngine;

namespace Game.Movement
{
    /// <summary>
    /// Feeds the character's idle/run blend tree from the player's actual horizontal speed. It reads
    /// the <see cref="CharacterController"/> displacement from the move that <see cref="PlayerMovement"/>
    /// applied this frame, so pushing into a wall or releasing the keys yields zero and the character
    /// idles. No movement or gameplay rules live here.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerAnimation : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        [Tooltip("Animator on the character model. Found in children when left empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Horizontal speed that maps to the full run animation. Keep equal to PlayerMovement max speed.")]
        [SerializeField, Min(0.01f)] private float maxSpeed = MovementSettings.DefaultMaxSpeed;

        private CharacterController _controller;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (animator == null)
            {
                Debug.LogError($"{nameof(PlayerAnimation)} found no Animator on the player or its children.", this);
                enabled = false;
            }
        }

        // LateUpdate runs after PlayerMovement.Update, so velocity reflects this frame's move.
        private void LateUpdate()
        {
            Vector3 velocity = _controller.velocity;
            float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            animator.SetFloat(SpeedHash, Mathf.Clamp01(horizontalSpeed / maxSpeed));
        }
    }
}
