using Game.Combat;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter for an enemy's swing. Owns the plain C# <see cref="EnemyAttackTimeline"/> and a
    /// <see cref="HitScanner"/> (the same hit path as the player's attacks), and drives the animator's
    /// Attacking bool. It never decides when to swing: <see cref="EnemyAi"/> asks with
    /// <see cref="TryStartSwing"/> and stops it with <see cref="Cancel"/>. Death cancels the swing at once.
    /// <para>
    /// Execution order 100 is required: this LateUpdate must run after <see cref="PlayerHitDetector"/>'s
    /// (order 0), so a lethal player hit in the same frame raises Died and cancels the swing before this
    /// enemy's own hit check runs.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class EnemyAttack : MonoBehaviour, IMoveStateSource, IHoldOff
    {
        // Fixed by the enemy-attack spec, not tunables: an enemy is on the Enemy team and damages only the Player team.
        private const Team AttackerTeam = Team.Enemy;
        private const Team TargetTeam = Team.Player;

        [Tooltip("Swing tuning of this enemy type. Required: without it the enemy never swings.")]
        [SerializeField] private EnemyAttackConfig config;

        [Tooltip("This enemy's own health: never hit by its own swing, and its death cancels the swing. Found on this object when empty. Required.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Animator that gets the Attacking bool. Found in the children when empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Animator bool parameter that is true while a swing runs. Belongs to this enemy's animator controller.")]
        [SerializeField] private string attackingParameter = "Attacking";

        [Tooltip("Seconds the animator blends into the swing's first animator state when a swing starts. The state is entered from whatever the animator plays, in the same frame, so the clip starts with the wind-up.")]
        [SerializeField, Min(0f)] private float swingCrossfadeSeconds = 0.05f;

        [Tooltip("Optional. Freezes the swing and the animator while this enemy is in hitstop. Found on this object when empty.")]
        [SerializeField] private HitstopComponent hitstop;

        [SerializeField] private LayerMask hitMask = ~0;

        [Tooltip("Most colliders one overlap query can return. Extra colliders are ignored with a one-time warning.")]
        [SerializeField, Min(1)] private int maxColliders = 8;

        private EnemyAttackSettings _settings;
        private EnemyAttackTimeline _timeline;
        private HitScanner _scanner;
        private int _attackingHash;
        private bool _attacking;
        private int _startedFrame = -1;
        private MoveAnimationMap _animationMap;
        private float _animatedSeconds;
        private float _hitstopTimeScale = 1f;
        private string _swingStateName;
        private int _swingStateHash;
        private bool _swingStateResolved;

        /// <summary>True during wind-up, hit window and recovery.</summary>
        public bool IsSwinging => _timeline != null && _timeline.IsSwinging;

        /// <summary>False when the configuration, the hitbox or the health is missing or invalid.</summary>
        public bool CanSwing => _timeline != null;

        public MovePhase CurrentPhase => _timeline?.CurrentPhase ?? MovePhase.None;

        /// <summary>Wind-up progress of the running swing, 0..1 (see <see cref="EnemyAttackTimeline.WindUpProgress"/>).</summary>
        public float WindUpProgress => _timeline?.WindUpProgress ?? 0f;

        /// <summary>Seconds from the start of a swing to its hit window, or 0 without valid settings.</summary>
        public float WindUpSeconds => _settings?.WindUp ?? 0f;

        /// <summary>Hitbox centre in local space, or zero without valid settings.</summary>
        public Vector3 HitboxCenter => _settings?.HitboxCenter ?? Vector3.zero;

        /// <summary>Full hitbox size in local space, or zero without valid settings.</summary>
        public Vector3 HitboxSize => _settings?.HitboxSize ?? Vector3.zero;

        /// <summary>True between swings once the cooldown is over: a swing request would not be refused for timing.</summary>
        public bool IsReady => _timeline != null && _timeline.Phase == EnemyAttackPhase.Ready;

        public bool IsArmored => _timeline != null && _timeline.IsMoveWindowOpen(MoveWindowType.Armor);

        public bool InHitstop => hitstop != null && hitstop.Clock.IsActive;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (hitstop == null)
            {
                hitstop = GetComponent<HitstopComponent>();
            }

            _attackingHash = Animator.StringToHash(attackingParameter);

            if (config == null)
            {
                Debug.LogError($"{nameof(EnemyAttack)} on '{name}' has no {nameof(EnemyAttackConfig)}; the enemy never swings.", this);
                return;
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(EnemyAttack)} on '{name}' has no {nameof(HealthComponent)}; the enemy never swings.", this);
                return;
            }

            _settings = config.ToSettings().Sanitize(out string error);
            if (error != null)
            {
                string blocked = !_settings.CanSwing && error.IndexOf("not swing", System.StringComparison.Ordinal) < 0
                    ? " The hitbox or the swing's move data is also invalid, so the enemy never swings."
                    : string.Empty;
                Debug.LogError($"{nameof(EnemyAttackConfig)} '{config.name}' used by '{name}': {error}{blocked}", this);
            }

            if (!_settings.CanSwing)
            {
                return;
            }

            MoveAnimationData animation = _settings.Swing.animation;
            _animationMap = MoveAnimationMap.Create(
                EnemyAttackSettings.SwingName, _settings.Swing, animation, animation?.ReadClips());
            if (_animationMap.Error != null)
            {
                Debug.LogError($"{nameof(EnemyAttackConfig)} '{config.name}' used by '{name}': {_animationMap.Error} The Attack animation plays at speed 1.", this);
            }

            if (animation != null && animation.HasSegments)
            {
                _swingStateName = animation.segments[0].animatorState;
            }

            _timeline = new EnemyAttackTimeline(_settings);
            _timeline.SwingStarted += OnSwingStarted;
            _timeline.SwingEnded += OnSwingStopped;
            _timeline.SwingCancelled += OnSwingStopped;
            _scanner = new HitScanner(maxColliders, name, this);
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (_timeline != null)
            {
                _timeline.SwingStarted -= OnSwingStarted;
                _timeline.SwingEnded -= OnSwingStopped;
                _timeline.SwingCancelled -= OnSwingStopped;
            }

            if (health != null)
            {
                health.Died -= OnDied;
            }
        }

        /// <summary>
        /// Starts a swing when this enemy can swing, is alive, is not swinging or cooling down, and
        /// <paramref name="angleToTargetDegrees"/> is within the configured start-facing tolerance.
        /// </summary>
        public bool TryStartSwing(float angleToTargetDegrees)
        {
            if (_timeline == null || !enabled || health.IsDead)
            {
                return false;
            }

            if (!(Mathf.Abs(angleToTargetDegrees) <= _settings.StartFacingToleranceDegrees))
            {
                return false;
            }

            if (!_timeline.TryBegin())
            {
                return false;
            }

            _startedFrame = Time.frameCount;
            return true;
        }

        /// <summary>Cancels a running swing at once (no damage, no cooldown). Does nothing between swings.</summary>
        public void Cancel()
        {
            _timeline?.Cancel();
        }

        /// <summary>
        /// Keeps the enemy from starting a swing for at least <paramref name="seconds"/> (the post-stun delay).
        /// A cooldown that already has more time left is not shortened. Does nothing during a swing.
        /// </summary>
        public void RaiseCooldown(float seconds)
        {
            _timeline?.RaiseCooldown(seconds);
        }

        /// <summary>
        /// The player parried nearby: a swing still in its wind-up is dropped (no damage), and no swing starts for at
        /// least <paramref name="seconds"/>. A swing whose hit window is already open or past carries on.
        /// </summary>
        public void HoldOff(float seconds)
        {
            if (_timeline == null)
            {
                return;
            }

            if (_timeline.Phase == EnemyAttackPhase.WindUp)
            {
                _timeline.Cancel();
            }

            _timeline.RaiseCooldown(seconds);
        }

        private void Update()
        {
            if (_timeline == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            if (hitstop != null)
            {
                float filtered = hitstop.Clock.Filter(deltaTime);
                _hitstopTimeScale = hitstop.Clock.TimeScaleFor(deltaTime, filtered);
                deltaTime = filtered;
            }

            // A swing requested earlier in this frame starts its wind-up now; its time runs from the next frame,
            // so the wind-up is never shortened by the frame in which it was requested.
            if (_startedFrame == Time.frameCount)
            {
                return;
            }

            _timeline.Tick(deltaTime);
            SyncInvulnerability();
            AnimateSwing();
        }

        private void LateUpdate()
        {
            if (_timeline == null || !_timeline.HitOpenThisTick)
            {
                return;
            }

            // Covers a death raised by any source that did not reach OnDied before this check.
            if (health.IsDead)
            {
                _timeline.Cancel();
                return;
            }

            var attacker = new AttackerInfo(AttackerTeam, health.Health, TargetTeam);
            _scanner.Scan(
                transform.TransformPoint(_settings.HitboxCenter),
                _settings.HitboxSize * 0.5f,
                transform.rotation,
                hitMask,
                attacker,
                _timeline.SwingId,
                _settings.Damage,
                gameObject,
                _settings.PlayerStunSeconds,
                _settings.Swing.hitstopFrames,
                hitstop != null ? hitstop.Clock : null);
        }

        private void OnDied()
        {
            _timeline.Cancel();
            SetAttacking(false);
            enabled = false;
        }

        private void OnSwingStarted()
        {
            _animatedSeconds = 0f;
            SyncInvulnerability();
            SetAttacking(true);
            PlaySwingState();

            // The timeline's time runs from the next frame (see Update), so the clip holds its first frame until then.
            SetAnimatorSpeed(0f);
        }

        // Enters the swing's state from its first frame now, even mid-blend or in a state with no transition to it,
        // so the wind-up timer and the clip start together. The Attacking bool still drives the way back to Idle.
        private void PlaySwingState()
        {
            if (animator == null || !ResolveSwingState())
            {
                return;
            }

            animator.CrossFadeInFixedTime(_swingStateHash, swingCrossfadeSeconds, 0, 0f);
        }

        // Lazy, like the taunt states: the animator may not be ready to answer HasState in Awake.
        private bool ResolveSwingState()
        {
            if (_swingStateResolved)
            {
                return _swingStateHash != 0;
            }

            _swingStateResolved = true;
            if (string.IsNullOrEmpty(_swingStateName))
            {
                return false;
            }

            int hash = Animator.StringToHash(_swingStateName);
            if (!animator.HasState(0, hash))
            {
                Debug.LogError($"{nameof(EnemyAttack)} on '{name}': the animator has no state '{_swingStateName}' on its base layer; the swing's animation waits for the {attackingParameter} transition.", this);
                return false;
            }

            _swingStateHash = hash;
            return true;
        }

        private void SyncInvulnerability()
        {
            health.SetInvulnerability(this, _timeline.IsMoveWindowOpen(MoveWindowType.Invulnerability));
        }

        private void OnSwingStopped()
        {
            SyncInvulnerability();
            SetAttacking(false);
            SetAnimatorSpeed(1f);
        }

        // Runs before the animator evaluates, so the speed covers exactly the time the timeline just advanced.
        private void AnimateSwing()
        {
            float seconds = _timeline.SwingSeconds;
            if (!_timeline.IsSwinging)
            {
                // Hitstop also holds an enemy that is hit while not swinging.
                SetAnimatorSpeed(1f);
                return;
            }

            if (!(seconds > _animatedSeconds))
            {
                if (_hitstopTimeScale <= 0f)
                {
                    SetAnimatorSpeed(0f);
                }

                return;
            }

            SetAnimatorSpeed(_animationMap.Sample(_animatedSeconds, seconds).Speed);
            _animatedSeconds = seconds;
        }

        private void SetAnimatorSpeed(float speed)
        {
            if (animator != null)
            {
                animator.speed = speed * _hitstopTimeScale;
            }
        }

        private void SetAttacking(bool attacking)
        {
            if (attacking == _attacking)
            {
                return;
            }

            _attacking = attacking;
            if (animator != null)
            {
                animator.SetBool(_attackingHash, attacking);
            }
        }

#if UNITY_EDITOR
        // Selected, outside or inside Play mode: the outline of the swing's hitbox.
        private void OnDrawGizmosSelected()
        {
            if (config == null)
            {
                return;
            }

            EnemyAttackSettings s = config.ToSettings().Sanitize(out _);
            if (!s.HasValidHitbox)
            {
                return;
            }

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.3f, 0.1f);
            Gizmos.DrawWireCube(s.HitboxCenter, s.HitboxSize);
        }

        // Play mode only: the hitbox filled while its hit window is open, selected or not.
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || _timeline == null || !_timeline.HitOpenThisTick)
            {
                return;
            }

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.4f);
            Gizmos.DrawCube(_settings.HitboxCenter, _settings.HitboxSize);
        }
#endif
    }
}
