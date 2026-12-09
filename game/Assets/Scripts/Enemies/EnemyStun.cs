using System;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter that stuns an enemy. It listens to <see cref="HealthComponent.Damaged"/>: a hit that
    /// leaves the enemy alive and carries a stun (scaled by this enemy's <see cref="EnemyStunConfig"/>)
    /// cancels the running swing, starts the stun on the plain C# <see cref="EnemyStunTimer"/> and puts
    /// <see cref="EnemyAi"/> into Stunned. When the stun ends it raises the swing cooldown to the post-stun
    /// delay, so the orc does not swing at once. The component is disabled while the enemy is not stunned,
    /// so <see cref="Update"/> costs nothing until a stun.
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

        private readonly EnemyStunTimer _timer = new EnemyStunTimer();
        private EnemyStunSettings _settings;

        /// <summary>Raised when a parry staggers this enemy, with the stun seconds and the direction away from the player.</summary>
        public event Action<float, Vector3> Staggered;

        /// <summary>Raised when a stun runs out (not on death).</summary>
        public event Action StunEnded;

        /// <summary>True while the enemy is stunned.</summary>
        public bool IsStunned => _timer.IsStunned;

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
            _timer.Tick(Time.deltaTime);
            if (!_timer.IsStunned)
            {
                enabled = false;
            }
        }

        private void OnDamaged(DamageResult result)
        {
            // A lethal hit goes to Death, never to a stun; an armored swing is not cut short.
            float seconds = _settings.StunSecondsFor(
                result.Info.StunSeconds, result.CurrentHp, attack != null && attack.IsArmored);
            if (!(seconds > 0f))
            {
                return;
            }

            StartStun(seconds);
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
            _timer.Stop();
            enabled = false;
        }
    }
}
