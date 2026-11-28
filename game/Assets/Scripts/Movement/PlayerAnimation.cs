using Game.Combat;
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

        // Animator states added to Player.controller by the player-attack-combo change. They have no
        // transitions: this script is the only thing that moves between them.
        private static readonly int LocomotionHash = Animator.StringToHash("Locomotion");
        private static readonly int Attack1Hash = Animator.StringToHash("Attack1");
        private static readonly int Attack1RecoveryHash = Animator.StringToHash("Attack1_Recovery");
        private static readonly int Attack2Hash = Animator.StringToHash("Attack2");
        private static readonly int Attack2RecoveryHash = Animator.StringToHash("Attack2_Recovery");
        private static readonly int Attack3Hash = Animator.StringToHash("Attack3");

        // Added by the player-death-and-hud change. Entered only from PlayDeath.
        private static readonly int DeathHash = Animator.StringToHash("Death");

        [Tooltip("Optional. Its combo state changes crossfade the attack animations. Found on this object when empty.")]
        [SerializeField] private PlayerCombat combat;

        private CharacterController _controller;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (combat == null)
            {
                combat = GetComponent<PlayerCombat>();
            }

            if (animator == null)
            {
                Debug.LogError($"{nameof(PlayerAnimation)} found no Animator on the player or its children.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (combat != null)
            {
                combat.StateChanged += OnComboStateChanged;
            }
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.StateChanged -= OnComboStateChanged;
            }
        }

        private void OnComboStateChanged(ComboState from, ComboState to)
        {
            ComboTimings timings = combat.Timings;
            if (timings == null)
            {
                return;
            }

            switch (to.Phase)
            {
                case ComboPhase.Idle:
                    CrossFade(LocomotionHash, timings.ExitCrossfadeSeconds);
                    break;

                case ComboPhase.Attack:
                    CrossFade(AttackHash(to.Step), timings.AttackCrossfadeSeconds);
                    break;

                case ComboPhase.Recovery:
                    // Sword_Regular_C includes its own recovery, so Attack3's recovery keeps it playing.
                    if (to.Step < ComboTimings.StepCount)
                    {
                        CrossFade(RecoveryHash(to.Step), timings.RecoveryCrossfadeSeconds);
                    }

                    break;
            }
        }

        /// <summary>
        /// Crossfades to the one-shot Death state and then disables this component, so neither combo
        /// state changes nor the Speed write can replace the death animation. The last pose is held.
        /// </summary>
        public void PlayDeath(float crossfadeSeconds)
        {
            if (animator != null)
            {
                CrossFade(DeathHash, crossfadeSeconds);
            }

            enabled = false;
        }

        // Time offset 0 restarts a state even when it is entered again, such as a buffered Attack1.
        private void CrossFade(int stateHash, float fadeSeconds)
        {
            animator.CrossFadeInFixedTime(stateHash, fadeSeconds, 0, 0f);
        }

        private static int AttackHash(int step)
        {
            return step == 1 ? Attack1Hash : step == 2 ? Attack2Hash : Attack3Hash;
        }

        private static int RecoveryHash(int step)
        {
            return step == 1 ? Attack1RecoveryHash : Attack2RecoveryHash;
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
