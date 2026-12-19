using Game.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter that sells a parry on the enemy: when <see cref="EnemyStun"/> reports a stagger it plays the
    /// Stagger animation slowed to last the stun, slides the enemy back along the navmesh (the plain C#
    /// <see cref="KnockbackSlide"/>) and flashes it blue (<see cref="HitFlash"/>). When the stun ends it hands the
    /// animator back to Idle. Disabled while idle, so <see cref="Update"/> costs nothing between parries.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyParryReaction : MonoBehaviour
    {
        [Tooltip("Reports staggers and stun ends. Found on this object when empty. Required.")]
        [SerializeField] private EnemyStun stun;

        [Tooltip("Found in the children when empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Moves the enemy back on the navmesh. Found on this object when empty; without it the transform moves.")]
        [SerializeField] private NavMeshAgent agent;

        [Tooltip("Writes the parry flash. Found on this object when empty.")]
        [SerializeField] private CharacterTint tint;

        [Tooltip("The push-back waits for this enemy's hitstop to end. Found on this object when empty.")]
        [SerializeField] private HitstopComponent hitstop;

        [Header("Animation")]
        [Tooltip("Animator state played while staggered. Belongs to this enemy's controller.")]
        [SerializeField] private string staggerState = "Stagger";

        [Tooltip("Animator state the enemy returns to when the stun ends, if it is still staggering.")]
        [SerializeField] private string idleState = "Idle";

        [Tooltip("Float parameter that sets the Stagger state's speed.")]
        [SerializeField] private string staggerSpeedParameter = "StaggerSpeed";

        [Tooltip("The clip of the Stagger state. Its length is read once to fit it to the stun.")]
        [SerializeField] private AnimationClip staggerClip;

        [Tooltip("Slowest and fastest playback of the stagger clip, so it never freezes or flickers.")]
        [SerializeField] private Vector2 staggerSpeedRange = new Vector2(0.35f, 1.2f);

        [Tooltip("Crossfade into the Stagger state, and back to Idle, in seconds.")]
        [SerializeField, Min(0f)] private float crossfadeSeconds = 0.06f;

        [Header("Knockback")]
        [SerializeField, Min(0f)] private float knockbackDistance = 1.4f;
        [SerializeField, Min(0f)] private float knockbackSeconds = 0.3f;

        [Header("Flash")]
        [SerializeField, ColorUsage(false, true)] private Color flashColor = new Color(0.8f, 2f, 3.2f);
        [SerializeField, Min(0f)] private float flashSeconds = 0.45f;

        private readonly KnockbackSlide _slide = new KnockbackSlide();
        private HitFlash _flash;
        private Vector3 _pushDirection;
        private int _staggerHash;
        private int _idleHash;
        private int _speedHash;
        private bool _staggering;
        private bool _flashWritten;

        private void Awake()
        {
            if (stun == null) stun = GetComponent<EnemyStun>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (tint == null) tint = GetComponent<CharacterTint>();
            if (hitstop == null) hitstop = GetComponent<HitstopComponent>();

            _staggerHash = Animator.StringToHash(staggerState);
            _idleHash = Animator.StringToHash(idleState);
            _speedHash = Animator.StringToHash(staggerSpeedParameter);
            _flash = new HitFlash(new HitFeedbackTimings(flashSeconds, flashColor, 0f, 0f, 0f, 0f));
            enabled = false;

            if (stun == null)
            {
                Debug.LogError($"{nameof(EnemyParryReaction)} on '{name}' has no {nameof(EnemyStun)}; parries show no reaction.", this);
                return;
            }

            stun.Staggered += OnStaggered;
            stun.StunEnded += OnStunEnded;
        }

        private void OnDestroy()
        {
            if (stun != null)
            {
                stun.Staggered -= OnStaggered;
                stun.StunEnded -= OnStunEnded;
            }
        }

        private void OnStaggered(float seconds, Vector3 away)
        {
            _pushDirection = away;
            _slide.Start(knockbackDistance, knockbackSeconds);
            _flash.Trigger();

            if (animator != null && animator.isActiveAndEnabled)
            {
                float length = staggerClip != null ? staggerClip.length : 0f;
                float speed = length > 0f && seconds > 0f ? length / seconds : 1f;
                animator.SetFloat(_speedHash, Mathf.Clamp(speed, staggerSpeedRange.x, staggerSpeedRange.y));
                animator.CrossFadeInFixedTime(_staggerHash, crossfadeSeconds, 0, 0f);
                _staggering = true;
            }

            enabled = true;
        }

        private void OnStunEnded()
        {
            if (!_staggering || animator == null || !animator.isActiveAndEnabled)
            {
                return;
            }

            _staggering = false;
            if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == _staggerHash)
            {
                animator.CrossFadeInFixedTime(_idleHash, crossfadeSeconds, 0);
            }
        }

        private void Update()
        {
            // The parry's freeze holds the enemy in place; the push starts when it ends.
            bool frozen = hitstop != null && hitstop.Clock.IsActive;
            float step = frozen ? 0f : _slide.Tick(Time.deltaTime);
            if (step > 0f)
            {
                Vector3 delta = _pushDirection * step;
                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    agent.Move(delta);
                }
                else
                {
                    transform.position += delta;
                }
            }

            _flash.Tick(Time.deltaTime);
            if (tint != null && (_flash.IsActive || _flashWritten))
            {
                // Cleared once when the flash ends, so a hit flash written later is left alone.
                tint.SetEmission(_flash.IsActive ? flashColor * _flash.Weight : (Color?)null);
                _flashWritten = _flash.IsActive;
            }

            if (!_slide.IsActive && !_flash.IsActive)
            {
                enabled = false;
            }
        }
    }
}
