using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter that plays an enemy's death: on <see cref="HealthComponent.Died"/> it turns off the
    /// hurtbox and body colliders, triggers the Death animation, and then sinks and removes the body.
    /// The timeline itself is the plain C# <see cref="DeathSequence"/>. The component is disabled while
    /// the enemy is alive, so <see cref="Update"/> costs nothing until death.
    /// Future AI and movement must stop on <see cref="HealthComponent.IsDead"/>: this component sets the
    /// root position every frame while the body sinks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyDeath : MonoBehaviour
    {
        [Tooltip("Health to listen to. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Hurtbox turned off on death. Found on this object when empty.")]
        [SerializeField] private Hurtbox hurtbox;

        [Tooltip("Body colliders turned off on death. The colliders on this object when empty.")]
        [SerializeField] private Collider[] bodyColliders;

        [Tooltip("Animator that gets the death trigger. Found in the children when empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Animator trigger parameter that enters the Death state. Belongs to this enemy's animator controller.")]
        [SerializeField] private string deathTrigger = "Die";

        [Tooltip("Linger, sink time and sink distance. Required: without it the body is removed right after death.")]
        [SerializeField] private EnemyDeathConfig config;

        [Tooltip("A body killed in the air falls with it before the sink starts. Found on this object when empty. Optional.")]
        [SerializeField] private EnemyAirborne airborne;

        private DeathSequence _sequence;
        private int _triggerHash;
        private Vector3 _startPosition;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(EnemyDeath)} on '{name}' has no {nameof(HealthComponent)}, so it can never start dying.", this);
                enabled = false;
                return;
            }

            if (hurtbox == null)
            {
                hurtbox = GetComponent<Hurtbox>();
            }

            if (bodyColliders == null || bodyColliders.Length == 0)
            {
                bodyColliders = GetComponents<Collider>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (airborne == null)
            {
                airborne = GetComponent<EnemyAirborne>();
            }

            _triggerHash = Animator.StringToHash(deathTrigger);
            _sequence = new DeathSequence(BuildTimings());
            _sequence.Finished += Despawn;
            health.Died += OnDied;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= OnDied;
            }
        }

        private void Update()
        {
            if (_sequence.Phase == DeathPhase.Done)
            {
                return;
            }

            // A body killed in the air falls first; the linger and sink start once it lands.
            if (airborne != null && airborne.IsAirborne)
            {
                transform.position = _startPosition + Vector3.up * airborne.Height;
                return;
            }

            _sequence.Tick(Time.deltaTime);
            transform.position = _startPosition + Vector3.down * _sequence.SinkOffset;
        }

        private DeathTimings BuildTimings()
        {
            if (config == null)
            {
                Debug.LogError($"{nameof(EnemyDeath)} on '{name}' has no {nameof(EnemyDeathConfig)}; the body is removed right after death.", this);
                return new DeathTimings(0f, 0f, 0f);
            }

            DeathTimings timings = config.ToTimings().Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(EnemyDeathConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            return timings;
        }

        private void OnDied()
        {
            if (hurtbox != null)
            {
                hurtbox.enabled = false;
            }

            for (int i = 0; i < bodyColliders.Length; i++)
            {
                if (bodyColliders[i] != null)
                {
                    bodyColliders[i].enabled = false;
                }
            }

            if (airborne != null && airborne.IsAirborne)
            {
                // Killed in the air: it already lies flat in its launched pose, so the death clip is not replayed.
            }
            else if (animator != null)
            {
                animator.SetTrigger(_triggerHash);
            }
            else
            {
                Debug.LogWarning($"{nameof(EnemyDeath)} on '{name}' has no {nameof(Animator)}; no death animation will play.", this);
            }

            // The ground under the body: a body killed in the air is lifted by its height.
            _startPosition = transform.position - Vector3.up * (airborne != null ? airborne.Height : 0f);
            enabled = true;
            _sequence.Begin();
        }

        /// <summary>
        /// The one removal step. A wave or pooling change replaces only this method (and must then also
        /// reset health, turn the hurtbox and colliders back on, and reset the animator).
        /// </summary>
        private void Despawn()
        {
            Destroy(gameObject);
        }
    }
}
