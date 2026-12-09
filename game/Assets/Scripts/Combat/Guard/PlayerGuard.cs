using System;
using Game.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// Thin adapter between the Guard input, the player's health and the plain C# <see cref="GuardStateMachine"/>.
    /// Holding Guard raises the guard when the player is on the ground and free: a fresh press may cut a
    /// combo (through its Cancel windows), a dash recovery or a landing; a held button raises it once the
    /// player is free again. The guard drops on release, on a stun, on death, when a dash or jump starts and
    /// when an attack is pressed (the attack then starts normally, as a counter after a parry).
    /// <para>
    /// As the health's <see cref="IDamageInterceptor"/> it sees every enemy hit: hits from the front are
    /// blocked (chip damage, no stun) or parried (no damage, hitstop on both sides, the attacker staggered
    /// through <see cref="IParryable"/>). Execution order -55 runs after <see cref="PlayerMobility"/> (-60)
    /// and before <see cref="PlayerCombat"/> (-50), so a dash or attack this frame wins over the guard.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-55)]
    [DisallowMultipleComponent]
    public sealed class PlayerGuard : MonoBehaviour, IDamageInterceptor
    {
        private const string GuardActionPath = "Player/Guard";
        private const string AttackActionPath = "Player/Attack";

        [Tooltip("Guard and parry tuning. Required: without it the player cannot guard.")]
        [SerializeField] private GuardConfig config;

        [Tooltip("Actions asset containing Player/Guard. Falls back to the project-wide actions when empty.")]
        [SerializeField] private InputActionAsset inputActions;

        [Tooltip("Health whose hits are guarded. Found on this object when empty. Required.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Combo: cancelled by a guard press, ends the guard when it attacks. Found on this object when empty.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("Dash and jump: the guard is only raised on the ground outside a dash. Found on this object when empty.")]
        [SerializeField] private PlayerMobility mobility;

        [Tooltip("A stun drops the guard. Found on this object when empty.")]
        [SerializeField] private PlayerStun stun;

        [Tooltip("The player's hitstop on a block or a parry. Found on this object when empty.")]
        [SerializeField] private HitstopComponent hitstop;

        private GuardStateMachine _machine;
        private InputAction _guardAction;
        private InputAction _attackAction;

        /// <summary>Raised when the guard goes up.</summary>
        public event Action Started;

        /// <summary>Raised when the guard goes down.</summary>
        public event Action Ended;

        /// <summary>Raised on a blocked hit, with the attacker.</summary>
        public event Action<GameObject> Blocked;

        /// <summary>Raised on a parried hit, with the attacker.</summary>
        public event Action<GameObject> Parried;

        public bool IsGuarding => _machine != null && _machine.IsGuarding;

        public bool IsParryWindowOpen => _machine != null && _machine.IsParryWindowOpen;

        public bool IsCounterWindowOpen => _machine != null && _machine.IsCounterWindowOpen;

        /// <summary>The sanitized settings in use, or null without a config.</summary>
        public GuardSettings Settings => _machine?.Settings;

        /// <summary>Damage of a hit of player swing <paramref name="swingId"/>: raised for a counter.</summary>
        public int DamageFor(int swingId, int baseDamage) => _machine?.DamageFor(swingId, baseDamage) ?? baseDamage;

        private void Awake()
        {
            if (health == null) health = GetComponent<HealthComponent>();
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (mobility == null) mobility = GetComponent<PlayerMobility>();
            if (stun == null) stun = GetComponent<PlayerStun>();
            if (hitstop == null) hitstop = GetComponent<HitstopComponent>();

            if (config == null || health == null)
            {
                Debug.LogError($"{nameof(PlayerGuard)} on '{name}' needs a {nameof(GuardConfig)} and a {nameof(HealthComponent)}; the player cannot guard.", this);
                enabled = false;
                return;
            }

            GuardSettings settings = config.ToSettings().Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(GuardConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            _machine = new GuardStateMachine(settings);
            ResolveActions();
            health.Died += OnDied;
            if (combat != null)
            {
                combat.AttackStarted += OnAttackStarted;
            }
        }

        private void Start()
        {
            // HealthComponent builds its model in Awake, so it exists by now.
            if (_machine != null && health.Health != null)
            {
                health.Health.Interceptor = this;
            }
        }

        private void OnEnable()
        {
            _guardAction?.actionMap?.Enable();
        }

        private void OnDisable()
        {
            Lower();
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= OnDied;
                if (health.Health != null && ReferenceEquals(health.Health.Interceptor, this))
                {
                    health.Health.Interceptor = null;
                }
            }

            if (combat != null)
            {
                combat.AttackStarted -= OnAttackStarted;
            }
        }

        private void Update()
        {
            // Windows count game time, but not the player's hitstop, so a parry's freeze does not eat the counter window.
            _machine.Tick(combat != null && combat.InHitstop ? 0f : Time.deltaTime);

            bool pressed = _guardAction != null && _guardAction.WasPressedThisFrame();
            bool held = _guardAction != null && _guardAction.IsPressed();
            if (pressed)
            {
                _machine.Press();
            }

            if (_machine.IsGuarding)
            {
                bool attackPressed = _attackAction != null && _attackAction.WasPressedThisFrame();
                if (!held || attackPressed || IsStunned || !IsGroundedAndFree())
                {
                    Lower();
                }

                return;
            }

            if (!held || IsStunned)
            {
                return;
            }

            if (pressed)
            {
                // A fresh press cuts what it may: a dash recovery or a landing, and the combo through its Cancel windows.
                MobilityPhase phase = mobility != null ? mobility.Phase : MobilityPhase.None;
                if (phase == MobilityPhase.DashRecovery || phase == MobilityPhase.Landing)
                {
                    mobility.EndForAction();
                }

                if (combat != null && combat.IsBusy)
                {
                    combat.TryCancel();
                }
            }

            if (IsGroundedAndFree() && _machine.Start())
            {
                Started?.Invoke();
            }
        }

        /// <summary>Decides a hit before it is applied. Hits without a source (the environment) are never guarded.</summary>
        public DamageInfo Intercept(in DamageInfo info)
        {
            if (_machine == null || info.Source == null)
            {
                return info;
            }

            Transform source = info.Source.transform;
            float angle = GuardStateMachine.AngleOffFacing(transform.forward, source.position - transform.position);
            GuardOutcome outcome = _machine.Resolve(angle);
            if (outcome == GuardOutcome.Unguarded)
            {
                return info;
            }

            GuardSettings settings = _machine.Settings;
            bool parried = outcome == GuardOutcome.Parried;
            float freeze = parried ? settings.ParryHitstopSeconds : settings.BlockHitstopSeconds;
            if (freeze > 0f)
            {
                if (hitstop != null)
                {
                    hitstop.Clock.Begin(freeze);
                }

                if (info.Source.TryGetComponent(out HitstopComponent attackerHitstop))
                {
                    attackerHitstop.Clock.Begin(freeze);
                }
            }

            if (parried)
            {
                if (settings.ParryStaggerSeconds > 0f && info.Source.TryGetComponent(out IParryable parryable))
                {
                    Vector3 away = source.position - transform.position;
                    away.y = 0f;
                    parryable.Stagger(settings.ParryStaggerSeconds, away.sqrMagnitude > 1e-6f ? away.normalized : transform.forward);
                }

                Parried?.Invoke(info.Source);
            }
            else
            {
                Blocked?.Invoke(info.Source);
            }

            return _machine.GuardedDamage(info, outcome);
        }

        private bool IsStunned => stun != null && stun.IsStunned;

        private bool IsGroundedAndFree()
        {
            return (mobility == null || mobility.Phase == MobilityPhase.None) && (combat == null || !combat.IsBusy);
        }

        private void Lower()
        {
            if (_machine != null && _machine.End())
            {
                Ended?.Invoke();
            }
        }

        private void OnAttackStarted(int step)
        {
            _machine.NotifyAttackStarted(combat.SwingId);
        }

        private void OnDied()
        {
            bool wasGuarding = _machine.IsGuarding;
            _machine.Stop();
            if (wasGuarding)
            {
                Ended?.Invoke();
            }
        }

        private void ResolveActions()
        {
            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerGuard)} has no input actions: assign one, or set project-wide actions in Project Settings > Input System Package.",
                    this);
                return;
            }

            _guardAction = asset.FindAction(GuardActionPath, throwIfNotFound: false);
            if (_guardAction == null)
            {
                Debug.LogError($"{nameof(PlayerGuard)}: action '{GuardActionPath}' was not found in '{asset.name}'.", this);
            }

            _attackAction = asset.FindAction(AttackActionPath, throwIfNotFound: false);
        }
    }
}
