using System;
using Game.Combat;
using Game.Combat.Moves;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter that stuns an enemy. It listens to <see cref="HealthComponent.Damaged"/>: a hit that
    /// leaves the enemy alive and carries a stun (scaled by this enemy's <see cref="EnemyStunConfig"/>)
    /// cancels the running swing, starts the stun on the plain C# <see cref="EnemyStunTimer"/> and puts
    /// <see cref="EnemyAi"/> into Stunned. When the stun ends it raises the swing cooldown to the post-stun
    /// delay, so the orc does not swing at once. A hit with a knockback also pushes the enemy away from the
    /// attacker (<see cref="KnockbackRules"/>, scaled by this type's knockback scale) with the plain C#
    /// <see cref="KnockbackSlide"/>: through the NavMeshAgent, so it stays on the navmesh, after the hit's
    /// hitstop, and with the stun stretched to cover the slide so the AI never fights it. The component is
    /// disabled while the enemy is not stunned, so <see cref="Update"/> costs nothing until a stun.
    /// <para>
    /// Execution order -10 lets a stun that ends this frame hand control back to <see cref="EnemyAi"/>
    /// before its own Update. The stun arrives in the player's LateUpdate, before
    /// <see cref="EnemyAttack"/>'s LateUpdate (order 100), and <see cref="EnemyAttack.Cancel"/> clears the
    /// open hit window, so a stun in the frame the window opens deals no damage.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [DisallowMultipleComponent]
    public sealed class EnemyStun : MonoBehaviour, IParryable
    {
        [Tooltip("Stun tuning of this enemy type. Required: without it the enemy is never stunned.")]
        [SerializeField] private EnemyStunConfig config;

        [Tooltip("Health to listen to. Found on this object when empty. Required.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Swing executor, cancelled when a stun starts. Found on this object when empty. Optional.")]
        [SerializeField] private EnemyAttack attack;

        [Tooltip("AI that is put into Stunned. Found on this object when empty. Optional.")]
        [SerializeField] private EnemyAi ai;

        [Tooltip("Moves the enemy during a knockback, staying on the navmesh. Found on this object when empty; without it the transform moves.")]
        [SerializeField] private NavMeshAgent agent;

        [Tooltip("The knockback waits for this enemy's hitstop to end. Found on this object when empty. Optional.")]
        [SerializeField] private HitstopComponent hitstop;

        private readonly EnemyStunTimer _timer = new EnemyStunTimer();
        private readonly KnockbackSlide _slide = new KnockbackSlide();
        private Vector3 _pushDirection;
        private EnemyStunSettings _settings;

        /// <summary>Raised when a parry staggers this enemy, with the stun seconds and the direction away from the player.</summary>
        public event Action<float, Vector3> Staggered;

        /// <summary>Raised when a stun runs out (not on death).</summary>
        public event Action StunEnded;

        /// <summary>True while the enemy is stunned.</summary>
        public bool IsStunned => _timer.IsStunned;

        /// <summary>This type's sanitized stun tuning, or null when unconfigured.</summary>
        public EnemyStunSettings Settings => _settings;

        /// <summary>
        /// Keeps the enemy stunned for at least <paramref name="seconds"/> from now, whatever its stun scale (an
        /// airborne enemy is helpless). Starts a stun when none runs. Does nothing when dead or unconfigured.
        /// </summary>
        public void HoldStun(float seconds)
        {
            if (_settings == null || health == null || health.IsDead || !(seconds > 0f))
            {
                return;
            }

            if (_timer.IsStunned)
            {
                _timer.Apply(seconds);
            }
            else
            {
                StartStun(seconds);
            }
        }

        private void Awake()
        {
            enabled = false;

            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (attack == null)
            {
                attack = GetComponent<EnemyAttack>();
            }

            if (ai == null)
            {
                ai = GetComponent<EnemyAi>();
            }

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (hitstop == null)
            {
                hitstop = GetComponent<HitstopComponent>();
            }

            if (config == null)
            {
                Debug.LogError($"{nameof(EnemyStun)} on '{name}' has no {nameof(EnemyStunConfig)}; the enemy is never stunned.", this);
                return;
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(EnemyStun)} on '{name}' has no {nameof(HealthComponent)}; the enemy is never stunned.", this);
                return;
            }

            _settings = config.ToSettings().Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(EnemyStunConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            _timer.Ended += OnStunEnded;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            _timer.Ended -= OnStunEnded;
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }

        private void Update()
        {
            // The hit's freeze holds the enemy in place; the push starts when it ends.
            bool frozen = hitstop != null && hitstop.Clock.IsActive;
            float step = frozen ? 0f : _slide.Tick(Time.deltaTime);
            if (step > 0f)
            {
                Push(_pushDirection * step);
            }

            _timer.Tick(Time.deltaTime);
            if (!_timer.IsStunned)
            {
                _slide.Stop();
                enabled = false;
            }
        }

        private void OnDamaged(DamageResult result)
        {
            // A lethal hit goes to Death, never to a stun or a push; an armored swing is neither cut short nor pushed.
            DamageInfo info = result.Info;
            bool armored = attack != null && attack.IsArmored;
            float seconds = _settings.StunSecondsFor(info.StunSeconds, result.CurrentHp, armored);
            float push = KnockbackRules.DistanceFor(
                info.KnockbackDistance, info.KnockbackSeconds, _settings.KnockbackScale, result.CurrentHp, armored);
            if (push > 0f)
            {
                // Without a source the attacker is taken to stand in front, so the enemy is pushed backwards.
                Transform source = info.Source != null ? info.Source.transform : null;
                _pushDirection = source != null
                    ? KnockbackRules.Direction(source.position, source.forward, transform.position)
                    : KnockbackRules.Direction(transform.position + transform.forward, -transform.forward, transform.position);
                _slide.Start(push, info.KnockbackSeconds);

                // The hit's hitstop starts right after this event, and the slide waits for it.
                float freeze = hitstop != null ? FrameTime.ToSeconds(info.HitstopFrames) : 0f;
                seconds = KnockbackRules.StunSecondsWithSlide(seconds, push, info.KnockbackSeconds, freeze);
            }

            if (!(seconds > 0f))
            {
                return;
            }

            StartStun(seconds);
        }

        private void Push(Vector3 delta)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                // Move keeps the agent on the navmesh, so walls and navmesh edges stop the slide.
                agent.Move(delta);
            }
            else
            {
                transform.position += delta;
            }
        }

        /// <summary>
        /// The player parried this enemy's swing: cancels it and stuns the enemy for <paramref name="seconds"/>
        /// scaled by this type's stun scale, even through an Armor window. Does nothing when dead or unconfigured.
        /// </summary>
        public void Stagger(float seconds, Vector3 awayFromParrier)
        {
            if (_settings == null || health == null || health.IsDead)
            {
                return;
            }

            float scaled = _settings.StunSecondsFor(seconds, health.CurrentHp, armored: false);
            if (scaled > 0f)
            {
                StartStun(scaled);
                Staggered?.Invoke(scaled, awayFromParrier);
            }
        }

        private void StartStun(float seconds)
        {
            if (attack != null)
            {
                attack.Cancel();
            }

            if (ai != null)
            {
                ai.EnterStun();
            }

            _timer.Apply(seconds);
            enabled = true;
        }

        private void OnStunEnded()
        {
            if (ai != null)
            {
                ai.ExitStun();
            }

            // The orc may be in Attack again now, so keep it from swinging until the delay has passed.
            if (attack != null)
            {
                attack.RaiseCooldown(_settings.PostStunDelaySeconds);
            }

            StunEnded?.Invoke();
        }

        private void OnDied()
        {
            _slide.Stop();
            _timer.Stop();
            enabled = false;
        }
    }
}
