using Game.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter for the enemy AI: reads the target, asks the plain C# <see cref="EnemyAiStateMachine"/> for the
    /// state, applies it to the NavMeshAgent, turns the root with <see cref="FacingSolver"/> and drives the
    /// animator's Moving bool. The agent moves the orc; this component does not move or rotate it otherwise.
    /// On death it stops and disables the agent, so <see cref="EnemyDeath"/> owns the transform from then on.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyAi : MonoBehaviour
    {
        private const float MovingSpeedThreshold = 0.1f;

        [Tooltip("AI tuning of this enemy type. Required: without it the enemy stays idle. Speed, acceleration and attack range overwrite the NavMeshAgent's values at startup, so tune them here, not on the agent.")]
        [SerializeField] private EnemyAiConfig config;

        [Tooltip("Health to listen to. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Agent that moves this enemy. Found on this object when empty.")]
        [SerializeField] private NavMeshAgent agent;

        [Tooltip("Swing executor. Found on this object when empty. With none the Attack state does nothing, as before the enemy-attack change.")]
        [SerializeField] private EnemyAttack attack;

        [Tooltip("Animator that gets the Moving bool. Found in the children when empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Animator bool parameter that is true while the enemy moves. Belongs to this enemy's animator controller.")]
        [SerializeField] private string movingParameter = "Moving";

        [Tooltip("Metres the target must move from the last destination before a new path is requested.")]
        [SerializeField, Min(0f)] private float repathDistance = 0.25f;

        private EnemyAiSettings _settings;
        private EnemyAiStateMachine _machine;
        private DestinationTracker _tracker;
        private int _movingHash;
        private bool _moving;
        private bool _warnedNoTarget;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (attack == null)
            {
                attack = GetComponent<EnemyAttack>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            _movingHash = Animator.StringToHash(movingParameter);
            _tracker = new DestinationTracker(repathDistance);

            if (config == null)
            {
                Debug.LogError($"{nameof(EnemyAi)} on '{name}' has no {nameof(EnemyAiConfig)}; the enemy stays idle.", this);
                DisableAgentAndSelf();
                return;
            }

            _settings = config.ToSettings().Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(EnemyAiConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            AgentParameters p = AgentParameters.From(_settings);
            agent.speed = p.Speed;
            agent.acceleration = p.Acceleration;
            agent.stoppingDistance = p.StoppingDistance;
            agent.angularSpeed = p.AngularSpeed;
            agent.updateRotation = false;

            _machine = new EnemyAiStateMachine(_settings);
            _machine.StateChanged += OnStateChanged;

            if (health != null)
            {
                health.Died += OnDied;
            }
        }

        private void Start()
        {
            if (agent != null && agent.enabled && !agent.isOnNavMesh)
            {
                Debug.LogError($"{nameof(EnemyAi)} on '{name}' is not on a NavMesh; bake the scene's NavMeshSurface. The enemy stays idle.", this);
                DisableAgentAndSelf();
                return;
            }

            if (agent != null && agent.enabled)
            {
                agent.isStopped = true;
            }
        }

        private void OnDestroy()
        {
            if (_machine != null)
            {
                _machine.StateChanged -= OnStateChanged;
            }

            if (health != null)
            {
                health.Died -= OnDied;
            }
        }

        /// <summary>True while the enemy is in the Stunned state.</summary>
        public bool IsStunned => _machine != null && _machine.State == EnemyAiState.Stunned;

        /// <summary>
        /// Puts the enemy into Stunned in this frame: the agent stops, and it no longer turns or swings
        /// until <see cref="ExitStun"/>. Does nothing when the AI is not running or the enemy is dead.
        /// </summary>
        public void EnterStun()
        {
            if (_machine != null && enabled)
            {
                _machine.Stun();
            }
        }

        /// <summary>Leaves Stunned and applies the normal AI rules at once from the current distance to the target.</summary>
        public void ExitStun()
        {
            if (_machine == null || !enabled)
            {
                return;
            }

            bool hasTarget = ReadTarget(out _, out Vector3 toTarget);
            _machine.EndStun(hasTarget, toTarget.magnitude);
        }

        // A dead target counts as no target, so the enemy stops swinging and goes idle.
        private bool ReadTarget(out Transform target, out Vector3 toTarget)
        {
            target = AiTargetRegistry.Current;
            HealthComponent targetHealth = AiTargetRegistry.CurrentHealth;
            bool hasTarget = target != null && (targetHealth == null || !targetHealth.IsDead);
            toTarget = hasTarget ? target.position - transform.position : Vector3.zero;
            toTarget.y = 0f;
            return hasTarget;
        }

        private void Update()
        {
            bool hasTarget = ReadTarget(out Transform target, out Vector3 toTarget);
            if (target == null && !_warnedNoTarget)
            {
                _warnedNoTarget = true;
                Debug.LogWarning($"{nameof(EnemyAi)} on '{name}' has no target; add an {nameof(AiTarget)} to the player. The enemy stays idle.", this);
            }

            Vector3 position = transform.position;

            bool swinging = attack != null && attack.IsSwinging;
            EnemyAiState state = _machine.Evaluate(hasTarget, toTarget.magnitude, swinging);

            Vector3 facing = Vector3.zero;
            if (state == EnemyAiState.Chase)
            {
                if (_tracker.ShouldRepath(new Vector3(target.position.x, position.y, target.position.z)))
                {
                    agent.SetDestination(new Vector3(target.position.x, position.y, target.position.z));
                }

                facing = agent.desiredVelocity;
                if (facing.sqrMagnitude < 1e-4f)
                {
                    facing = toTarget;
                }
            }
            else if (state == EnemyAiState.Attack && !swinging)
            {
                // A running swing locks the facing: the hitbox keeps the direction it had when the swing started.
                facing = toTarget;
            }

            if (facing != Vector3.zero)
            {
                float yaw = FacingSolver.Step(transform.eulerAngles.y, facing, _settings.TurnSpeedDegrees, Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            // Ask for a swing after turning, so the angle is the one the swing will start with. The attack
            // ignores the request while cooling down or outside its start-facing tolerance.
            if (state == EnemyAiState.Attack && !swinging && attack != null && toTarget != Vector3.zero)
            {
                attack.TryStartSwing(Vector3.SignedAngle(transform.forward, toTarget, Vector3.up));
            }

            SetMoving(state != EnemyAiState.Dead && state != EnemyAiState.Stunned && agent.velocity.sqrMagnitude > MovingSpeedThreshold * MovingSpeedThreshold);
        }

        private void OnStateChanged(EnemyAiState oldState, EnemyAiState newState)
        {
            if (newState == EnemyAiState.Chase)
            {
                _tracker.Reset();
                agent.isStopped = false;
                return;
            }

            if (oldState == EnemyAiState.Chase)
            {
                _tracker.Reset();
            }

            if (newState == EnemyAiState.Idle && attack != null)
            {
                attack.Cancel();
            }

            if (newState == EnemyAiState.Idle || newState == EnemyAiState.Attack || newState == EnemyAiState.Stunned)
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
        }

        private void OnDied()
        {
            _machine.Kill();
            if (attack != null)
            {
                attack.Cancel();
            }

            SetMoving(false);
            if (agent != null && agent.enabled)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }

                agent.enabled = false;
            }

            enabled = false;
        }

        private void SetMoving(bool moving)
        {
            if (moving == _moving)
            {
                return;
            }

            _moving = moving;
            if (animator != null)
            {
                animator.SetBool(_movingHash, moving);
            }
        }

        private void DisableAgentAndSelf()
        {
            if (agent != null)
            {
                agent.enabled = false;
            }

            enabled = false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (config == null)
            {
                return;
            }

            EnemyAiSettings s = config.ToSettings().Sanitize(out _);
            Vector3 c = transform.position;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(c, s.AggroRadius);
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(c, s.LoseAggroRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(c, s.AttackRange);
        }
#endif
    }
}
