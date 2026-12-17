using System;
using Game.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter that launches, holds and slams an enemy (launcher-juggle D4). It listens to
    /// <see cref="HealthComponent.Damaged"/>, applies the hit's <see cref="AirHit"/> to the plain C#
    /// <see cref="AirborneMotion"/>, and lifts the enemy by its NavMeshAgent's base offset, so the agent stays on
    /// the navmesh while the body and hurtbox rise (without an agent the transform moves). The motion freezes
    /// during the enemy's hitstop. While airborne the enemy is kept stunned until it lands plus its landing stun.
    /// The tuning is this type's <see cref="EnemyStunConfig"/>. The component is disabled while grounded.
    /// <para>
    /// Pose (launcher-juggle D5a): a launch from the ground crossfades the animator into the Launched state (the
    /// death clip, held on its flat last frame); landing alive jumps to the GetUp state (the same clip played
    /// backwards from its last frame, so the pose matches) and the end of the stun crossfades back to Idle.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyAirborne : MonoBehaviour
    {
        [Tooltip("Health to listen to. Found on this object when empty. Required.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Stun that is held while airborne; its config holds the airborne tuning. Found on this object when empty. Required.")]
        [SerializeField] private EnemyStun stun;

        [Tooltip("An open Armor window of its swing blocks a launch. Found on this object when empty. Optional.")]
        [SerializeField] private EnemyAttack attack;

        [Tooltip("Lifted through its base offset. Found on this object when empty; without it the transform moves.")]
        [SerializeField] private NavMeshAgent agent;

        [Tooltip("The motion waits for this enemy's hitstop to end. Found on this object when empty. Optional.")]
        [SerializeField] private HitstopComponent hitstop;

        [Header("Pose")]
        [Tooltip("Animator that shows the airborne pose. Found in the children when empty; without it the pose does not change.")]
        [SerializeField] private Animator animator;

        [Tooltip("State that plays the death clip forward once and holds its lying-flat last frame while airborne.")]
        [SerializeField] private string launchedState = "Launched";

        [Tooltip("State that plays the death clip backwards to stand the enemy up after it lands. Its speed sets how long the get-up takes.")]
        [SerializeField] private string getUpState = "GetUp";

        [Tooltip("State entered when the stun after the landing ends.")]
        [SerializeField] private string idleState = "Idle";

        [Tooltip("Trigger of the standing hit reaction, cleared when the launched pose starts so the reaction does not replace it.")]
        [SerializeField] private string hitTrigger = "Hit";

        [Tooltip("Seconds of the blend into the launched pose.")]
        [SerializeField, Min(0f)] private float launchCrossfadeSeconds = 0.1f;

        [Tooltip("Seconds of the blend from the end of the get-up back to Idle.")]
        [SerializeField, Min(0f)] private float idleCrossfadeSeconds = 0.15f;

        private readonly AirborneMotion _motion = new AirborneMotion();
        private float _restBaseOffset;
        private float _appliedHeight;
        private bool _ready;
        private bool _gettingUp;
        private int _launchedHash;
        private int _getUpHash;
        private int _idleHash;
        private int _hitTriggerHash;

        /// <summary>Meters above the ground.</summary>
        public float Height => _motion.Height;

        /// <summary>True while off the ground.</summary>
        public bool IsAirborne => _motion.IsAirborne;

        /// <summary>True while airborne or getting up after the landing: the enemy is down and shows no hit reaction.</summary>
        public bool IsDown => _motion.IsAirborne || _gettingUp;

        /// <summary>Raised when an airborne enemy reaches the ground.</summary>
        public event Action Landed;

        private void Awake()
        {
            enabled = false;

            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (stun == null)
            {
                stun = GetComponent<EnemyStun>();
            }

            if (attack == null)
            {
                attack = GetComponent<EnemyAttack>();
            }

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (hitstop == null)
            {
                hitstop = GetComponent<HitstopComponent>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            _launchedHash = Animator.StringToHash(launchedState);
            _getUpHash = Animator.StringToHash(getUpState);
            _idleHash = Animator.StringToHash(idleState);
            _hitTriggerHash = Animator.StringToHash(hitTrigger);

            if (health == null || stun == null)
            {
                Debug.LogError($"{nameof(EnemyAirborne)} on '{name}' needs a {nameof(HealthComponent)} and an {nameof(EnemyStun)}; it is never launched.", this);
                return;
            }

            _restBaseOffset = agent != null ? agent.baseOffset : 0f;
            _motion.Landed += OnLanded;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            stun.StunEnded += OnStunEnded;
            _ready = true;
        }

        private void OnDestroy()
        {
            if (!_ready)
            {
                return;
            }

            _motion.Landed -= OnLanded;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
            stun.StunEnded -= OnStunEnded;
        }

        private void Update()
        {
            AirborneSettings settings = Settings;
            // A dead enemy's hitstop is never counted down (EnemyAttack, which advances the clock, turns off on
            // death), so a corpse falls through it.
            bool frozen = MotionFrozen(health.IsDead, hitstop != null && hitstop.Clock.IsActive);
            if (!frozen && settings != null)
            {
                ApplyHeight(_motion.Tick(Time.deltaTime));
            }

            if (_motion.IsAirborne)
            {
                if (settings != null)
                {
                    stun.HoldStun(settings.LandingStunSeconds);
                }
            }
            else
            {
                enabled = false;
            }
        }

        /// <summary>
        /// True when the airborne motion waits: during the enemy's hitstop, but never once it is dead (its hitstop
        /// clock is no longer counted down, so a corpse would hang in the air).
        /// </summary>
        public static bool MotionFrozen(bool isDead, bool inHitstop) => !isDead && inHitstop;

        private AirborneSettings Settings => stun.Settings?.Airborne;

        private void OnDamaged(DamageResult result)
        {
            AirborneSettings settings = Settings;
            if (settings == null)
            {
                return;
            }

            AirHit air = result.Info.Air;
            if (result.CurrentHp <= 0)
            {
                // A killing blow in the air: the body falls, and EnemyDeath waits for it to land.
                _motion.Drop(settings.FallGravity);
                return;
            }

            bool wasAirborne = _motion.IsAirborne;
            bool armored = attack != null && attack.IsArmored;
            float launch = settings.LaunchHeightFor(air.LaunchHeight, result.CurrentHp, armored);
            if (launch > 0f)
            {
                _motion.Launch(launch, settings.RiseSeconds, settings.HangSeconds, settings.FallGravity);
            }
            else if (air.Slam)
            {
                _motion.Slam(settings.SlamSpeed);
            }
            else if (air.HoldSeconds > 0f)
            {
                _motion.Hold(air.HoldSeconds);
            }

            if (_motion.IsAirborne)
            {
                if (!wasAirborne)
                {
                    PlayLaunchedPose();
                }

                stun.HoldStun(settings.LandingStunSeconds);
                enabled = true;
            }
        }

        private void PlayLaunchedPose()
        {
            _gettingUp = false;
            if (animator == null)
            {
                return;
            }

            animator.ResetTrigger(_hitTriggerHash);
            animator.CrossFadeInFixedTime(_launchedHash, launchCrossfadeSeconds);
        }

        private void OnDied()
        {
            _gettingUp = false;
            AirborneSettings settings = Settings;
            if (settings != null)
            {
                _motion.Drop(settings.FallGravity);
            }
        }

        private void OnLanded()
        {
            if (!health.IsDead)
            {
                // With a negative speed the state's normalized time counts in playback order: 0 is the clip's last
                // frame, the launched pose, so no blend is needed.
                _gettingUp = true;
                if (animator != null)
                {
                    animator.Play(_getUpHash, 0, 0f);
                }
            }

            Landed?.Invoke();
        }

        private void OnStunEnded()
        {
            if (!_gettingUp)
            {
                return;
            }

            _gettingUp = false;
            if (animator != null)
            {
                animator.CrossFadeInFixedTime(_idleHash, idleCrossfadeSeconds);
            }
        }

        private void ApplyHeight(float height)
        {
            // After death the agent is off and EnemyDeath places the body from Height.
            if (health.IsDead)
            {
                return;
            }

            if (agent != null && agent.enabled)
            {
                agent.baseOffset = _restBaseOffset + height;
            }
            else
            {
                transform.position += Vector3.up * (height - _appliedHeight);
            }

            _appliedHeight = height;
        }
    }
}
