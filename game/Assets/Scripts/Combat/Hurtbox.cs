using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Makes an object hittable: links its colliders to a health and a team. Colliders without a
    /// hurtbox are ignored by hit detection. Thin adapter: the hit rules live in <see cref="HitResolver"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Enemy;

        [Tooltip("Health this hurtbox damages. Found on this object or its parents when empty. Required.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Colliders that belong to this hurtbox. The colliders on this object when empty.")]
        [SerializeField] private Collider[] colliders;

        /// <summary>The team hit detection checks. Settable so tests and tools can change it in Play mode.</summary>
        public Team Team
        {
            get => team;
            set => team = value;
        }

        /// <summary>The health adapter, or null when it is missing.</summary>
        public HealthComponent HealthComponent => health;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponentInParent<HealthComponent>();
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(Hurtbox)} on '{name}' has no {nameof(HealthComponent)} on its object or parents, so it can never be hit.", this);
                enabled = false;
                return;
            }

            if (colliders == null || colliders.Length == 0)
            {
                colliders = GetComponents<Collider>();
            }
        }

        private void OnEnable()
        {
            if (colliders == null)
            {
                return;
            }

            for (int i = 0; i < colliders.Length; i++)
            {
                HurtboxRegistry.Register(colliders[i], this);
            }
        }

        private void OnDisable()
        {
            if (colliders == null)
            {
                return;
            }

            for (int i = 0; i < colliders.Length; i++)
            {
                HurtboxRegistry.Unregister(colliders[i], this);
            }
        }
    }
}
