using System.Collections.Generic;
using Game.Combat;
using Game.Combat.Moves;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter for the enemy AI: reads the target, asks the plain C# <see cref="EnemyAiStateMachine"/> for the
    /// state, applies it to the NavMeshAgent, turns the root with <see cref="FacingSolver"/> and drives the
    /// animator's Moving bool. The agent moves the orc; this component does not move or rotate it otherwise.
    /// On death it stops and disables the agent, so <see cref="EnemyDeath"/> owns the transform from then on.
    /// <para>
    /// With attack slots and crowd tuning, an enemy near the player that has no slot circles instead of standing
    /// still: the plain C# <see cref="CrowdCircler"/> picks strafes, pauses, feints, step-backs and taunts, and
    /// <see cref="CrowdSteering"/> turns them into a velocity that moves the agent along the navmesh
    /// (<see cref="NavMeshAgent.Move"/>) while the enemy keeps facing the player. A ready enemy takes a free slot
    /// from the ring, breaks off and attacks as before. A stun (hit, knockback, parry) stops the circling; the enemy
    /// picks it up again when the stun ends. The local velocity goes to the animator's locomotion floats.
    /// </para>
    /// <para>
    /// Pressure stays fair (rules in <see cref="AttackTokenPool"/> and <see cref="CrowdEngageRules"/>): a slot
    /// holder books its hit moment before it swings and waits while that would land too close to another hit;
    /// an enemy behind the player waits longer before it takes a slot and strafes toward the player's front;
    /// and when the player is hit, the pool breathes (no new slots or swings) and a swing still winding up is
    /// dropped.
    /// </para>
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

        [Tooltip("Shared attack slots that limit how many enemies attack at once. Optional: with none every enemy in range may swing.")]
        [SerializeField] private EnemyAttackTokens attackTokens;

        [Tooltip("Metres the target must move from the last destination before a new path is requested.")]
        [SerializeField, Min(0f)] private float repathDistance = 0.25f;

        [Header("Locomotion animation")]
        [Tooltip("Animator float that gets the sideways velocity in m/s (right is positive) for the locomotion blend tree. Skipped when the controller has no such parameter.")]
        [SerializeField] private string moveXParameter = "MoveX";

        [Tooltip("Animator float that gets the forward velocity in m/s (backwards is negative). Skipped when the controller has no such parameter.")]
        [SerializeField] private string moveZParameter = "MoveZ";

        [Tooltip("Damping of the locomotion floats in seconds, so the blend does not snap.")]
        [SerializeField, Min(0f)] private float locomotionDampSeconds = 0.12f;

        [Tooltip("Animator states that can play as a taunt while circling; one is picked at random. States the controller lacks are skipped.")]
        [SerializeField] private string[] tauntStates = { "Taunt1", "Taunt2" };

        [Tooltip("Crossfade into a taunt, in seconds.")]
        [SerializeField, Min(0f)] private float tauntCrossfadeSeconds = 0.2f;

        private EnemyAiSettings _settings;
        private EnemyAiStateMachine _machine;
        private DestinationTracker _tracker;
        private int _movingHash;
        private bool _moving;
        private bool _warnedNoTarget;
        private bool _hasToken;
        private bool _tokenUsed;
        private float _tokenSince;

        private EnemyCrowdSettings _crowd;
        private CrowdCircler _circler;
        private readonly List<Vector3> _neighbours = new List<Vector3>();
        private bool _circling;
        private Vector3 _circleVelocity;
        private bool _hasLocomotionFloats;
        private int _moveXHash;
        private int _moveZHash;
        private readonly List<int> _tauntHashes = new List<int>();
        private bool _tauntsResolved;
        private float _readyWait;
        private HealthComponent _watchedPlayer;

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

            SetUpCrowd();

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

        private void OnEnable()
        {
            EnemyCrowdRegistry.Register(transform);
        }

        private void OnDisable()
        {
            EnemyCrowdRegistry.Unregister(transform);
            WatchPlayer(null);
            ReleaseToken();
        }

        // Follows the registry's player health with a reference check, so a respawned player is picked up.
        private void WatchPlayer(HealthComponent playerHealth)
        {
            if (playerHealth == _watchedPlayer)
            {
                return;
            }

            if (_watchedPlayer != null)
            {
                _watchedPlayer.Damaged -= OnPlayerDamaged;
            }

            _watchedPlayer = playerHealth;
            if (_watchedPlayer != null)
            {
                _watchedPlayer.Damaged += OnPlayerDamaged;
            }
        }

        // The player was hit (by any enemy): the crowd breathes, and this enemy's swing still winding up is dropped
        // and held back for the breather, so the player is not hit twice in a row.
        private void OnPlayerDamaged(DamageResult result)
        {
            if (attackTokens == null || attack == null)
            {
                return;
            }

            float breath = attackTokens.BreathSeconds;
            attackTokens.Pool.Breathe(Time.time, breath);
            if (attack.CurrentPhase == MovePhase.Startup)
            {
                attack.HoldOff(breath);
            }
        }

        private void SetUpCrowd()
        {
            EnemyCrowdSettings crowd = config.Crowd.Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(EnemyAiConfig)} '{config.name}' used by '{name}', crowd: {error}", this);
            }

            if (crowd.Enabled && attackTokens != null && attack != null)
            {
                _crowd = crowd;
                _circler = new CrowdCircler(crowd, () => Random.value);
            }

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            _moveXHash = Animator.StringToHash(moveXParameter);
            _moveZHash = Animator.StringToHash(moveZParameter);
            bool hasX = false;
            bool hasZ = false;
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                hasX |= p.nameHash == _moveXHash && p.type == AnimatorControllerParameterType.Float;
                hasZ |= p.nameHash == _moveZHash && p.type == AnimatorControllerParameterType.Float;
            }

            _hasLocomotionFloats = hasX && hasZ;
        }

        // The animator only knows its states once it is initialised, which is after Awake, so the taunt
        // states are looked up on the first taunt.
        private void ResolveTauntStates()
        {
            _tauntsResolved = true;
            if (tauntStates == null)
            {
                return;
            }

            foreach (string state in tauntStates)
            {
                int hash = Animator.StringToHash(state);
                if (!string.IsNullOrEmpty(state) && animator.HasState(0, hash))
                {
                    _tauntHashes.Add(hash);
                }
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

            WatchPlayer(null);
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
            WatchPlayer(hasTarget ? AiTargetRegistry.CurrentHealth : null);
            Vector3 playerForward = hasTarget ? target.forward : Vector3.zero;

            bool swinging = attack != null && attack.IsSwinging;
            float distance = toTarget.magnitude;
            EnemyAiState state = _machine.Evaluate(hasTarget, distance, swinging);

            SetCircling(ShouldCircle(state, distance, swinging, toTarget, playerForward), state);

            Vector3 facing = Vector3.zero;
            Vector3 velocity = agent.velocity;
            if (_circling)
            {
                // A circling enemy always faces the player, whichever way it moves.
                velocity = Circle(toTarget, distance, playerForward);
                facing = toTarget;
            }
            else if (state == EnemyAiState.Chase)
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
            UpdateToken(state);
            if (state == EnemyAiState.Attack && !_circling && !swinging && attack != null && toTarget != Vector3.zero)
            {
                TryBeginSwing(toTarget);
            }

            bool active = state != EnemyAiState.Dead && state != EnemyAiState.Stunned;
            bool taunting = _circling && _circler.Mode == CrowdMode.Taunt;
            SetMoving(active && !taunting && velocity.sqrMagnitude > MovingSpeedThreshold * MovingSpeedThreshold);
            SetLocomotion(active ? velocity : Vector3.zero);
        }

        // An enemy near the player without a slot circles. A ready one first tries to take a free slot: then it
        // breaks from the ring and attacks through the normal Chase / Attack rules.
        private bool ShouldCircle(EnemyAiState state, float distance, bool swinging, Vector3 toTarget, Vector3 playerForward)
        {
            if (_crowd == null || swinging || _hasToken)
            {
                return false;
            }

            if (state != EnemyAiState.Chase && state != EnemyAiState.Attack)
            {
                return false;
            }

            float ring = CrowdSteering.RingRadius(_settings.AttackRange, _crowd);
            if (!CrowdSteering.InCircleZone(_circling, distance, ring, _crowd))
            {
                return false;
            }

            if (!attack.IsReady)
            {
                return true;
            }

            // Behind the player an enemy waits longer before it commits, so hits from behind stay rare.
            _readyWait += Time.deltaTime;
            bool inFront = CrowdEngageRules.InFrontArc(playerForward, -toTarget, attackTokens.FrontArcDegrees);
            if (CrowdEngageRules.MayEngage(inFront, _readyWait, attackTokens.BehindEngageDelay)
                && attackTokens.Pool.TryAcquire(this, Time.time))
            {
                _hasToken = true;
                _tokenUsed = false;
                _tokenSince = Time.time;
                _readyWait = 0f;
                return false;
            }

            return true;
        }

        private void SetCircling(bool circling, EnemyAiState state)
        {
            if (circling == _circling)
            {
                return;
            }

            _circling = circling;
            _tracker.Reset();
            _readyWait = 0f;
            if (circling)
            {
                // The agent no longer follows a path: the circling moves it with Move, which keeps it on the navmesh.
                Vector3 v = agent.velocity;
                v.y = 0f;
                _circleVelocity = v;
                agent.ResetPath();
                agent.isStopped = true;
                _circler.Reset();
                return;
            }

            _circleVelocity = Vector3.zero;
            agent.isStopped = state != EnemyAiState.Chase;
        }

        private Vector3 Circle(Vector3 toTarget, float distance, Vector3 playerForward)
        {
            float dt = Time.deltaTime;
            Vector3 self = transform.position;
            Vector3 fromPlayer = -toTarget;
            float ring = CrowdSteering.RingRadius(_settings.AttackRange, _crowd);

            // Outside the player's front arc the enemy works its way round into view.
            bool inFront = CrowdEngageRules.InFrontArc(playerForward, fromPlayer, attackTokens.FrontArcDegrees);
            _circler.PreferredSign = inFront ? 0 : CrowdEngageRules.TowardFrontSign(fromPlayer, playerForward);

            EnemyCrowdRegistry.CollectOthers(transform, _neighbours);
            bool blocked = CrowdSteering.IsBlockedAhead(self, fromPlayer, _circler.StrafeSign, _neighbours, _crowd);
            _circler.Tick(dt, distance, ring, blocked);
            if (_circler.TauntStarted)
            {
                // A taunt is played standing: drop the strafe at once so the locomotion does not cut it short.
                _circleVelocity = Vector3.zero;
                PlayTaunt();
            }

            Vector3 separation = CrowdSteering.Separation(self, _neighbours, _crowd);
            Vector3 desired = CrowdSteering.Compose(fromPlayer, ring, _circler.Mode, _circler.StrafeSign, _crowd, separation);
            _circleVelocity = Vector3.MoveTowards(_circleVelocity, desired, _crowd.Acceleration * dt);
            if (_circleVelocity.sqrMagnitude > 0f)
            {
                agent.Move(_circleVelocity * dt);
            }

            return _circleVelocity;
        }

        private void PlayTaunt()
        {
            if (animator == null || !animator.isActiveAndEnabled)
            {
                return;
            }

            if (!_tauntsResolved)
            {
                ResolveTauntStates();
            }

            if (_tauntHashes.Count == 0)
            {
                return;
            }

            int hash = _tauntHashes[Random.Range(0, _tauntHashes.Count)];
            animator.CrossFadeInFixedTime(hash, tauntCrossfadeSeconds, 0);
        }

        private void SetLocomotion(Vector3 worldVelocity)
        {
            if (!_hasLocomotionFloats)
            {
                return;
            }

            Vector3 local = transform.InverseTransformDirection(worldVelocity);
            animator.SetFloat(_moveXHash, local.x, locomotionDampSeconds, Time.deltaTime);
            animator.SetFloat(_moveZHash, local.z, locomotionDampSeconds, Time.deltaTime);
        }

        private void OnStateChanged(EnemyAiState oldState, EnemyAiState newState)
        {
            if (newState == EnemyAiState.Attack && _hasToken && !_tokenUsed)
            {
                // The unused-slot timer starts when the enemy arrives in range, not when it left the ring.
                _tokenSince = Time.time;
            }

            if (newState != EnemyAiState.Chase && newState != EnemyAiState.Attack && _circling)
            {
                // Stunned, idle or dead: circling stops and starts afresh when the enemy comes back.
                _circling = false;
                _circleVelocity = Vector3.zero;
            }

            if (newState == EnemyAiState.Chase)
            {
                _tracker.Reset();
                agent.isStopped = _circling;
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

        // Keeps a slot while the swing threatens (wind-up and hit window) and frees it as soon as the hit window
        // closes, so the next enemy can start during this one's recovery. A slot that was granted but never
        // used (facing, cooldown) or that outlived the Attack state is freed too.
        private void UpdateToken(EnemyAiState state)
        {
            if (!_hasToken || attack == null)
            {
                return;
            }

            MovePhase phase = attack.CurrentPhase;
            if (phase == MovePhase.Startup || phase == MovePhase.Active)
            {
                _tokenUsed = true;
                return;
            }

            // With circling, a slot taken on the ring is kept while the enemy closes in (Chase), up to the engage timeout.
            bool approaching = state == EnemyAiState.Chase && _crowd != null;
            float unusedLimit = approaching ? _crowd.EngageTimeout : attackTokens.UnusedSlotSeconds;
            bool unusedTooLong = !_tokenUsed && Time.time - _tokenSince > unusedLimit;
            if (_tokenUsed || unusedTooLong || (state != EnemyAiState.Attack && !approaching))
            {
                ReleaseToken();
            }
        }

        // With slots, a holder books its hit moment first and waits (keeping its slot) while it would land too
        // close to another hit or during a breather.
        private void TryBeginSwing(Vector3 toTarget)
        {
            float angle = Vector3.SignedAngle(transform.forward, toTarget, Vector3.up);
            if (attackTokens == null)
            {
                attack.TryStartSwing(angle);
                return;
            }

            if (!MayStartSwing())
            {
                return;
            }

            AttackTokenPool pool = attackTokens.Pool;
            if (!pool.IsHolding(this))
            {
                // The slot expired in the pool; take part again from scratch.
                _hasToken = false;
                _tokenUsed = false;
                return;
            }

            if (!attack.IsReady)
            {
                return;
            }

            float now = Time.time;
            if (!pool.TryScheduleHit(this, now, attack.WindUpSeconds))
            {
                _tokenSince = now;
                return;
            }

            if (!attack.TryStartSwing(angle))
            {
                pool.Unschedule(this);
            }
        }

        private bool MayStartSwing()
        {
            if (attackTokens == null)
            {
                return true;
            }

            if (_hasToken)
            {
                return !_tokenUsed;
            }

            if (!attack.IsReady || !attackTokens.Pool.TryAcquire(this, Time.time))
            {
                return false;
            }

            _hasToken = true;
            _tokenUsed = false;
            _tokenSince = Time.time;
            return true;
        }

        private void ReleaseToken()
        {
            if (_hasToken && attackTokens != null)
            {
                attackTokens.Pool.Release(this, Time.time);
            }

            _hasToken = false;
            _tokenUsed = false;
        }

        private void OnDied()
        {
            ReleaseToken();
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
