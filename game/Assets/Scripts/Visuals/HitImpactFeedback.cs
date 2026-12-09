using Game.Combat;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Visual impact of a hit taken by this character: a spark burst at the contact point,
    /// flying away from the attacker, and a camera shake. Listens to its own health only.
    /// The spark is one pooled instance whose particle systems are emitted on demand, so
    /// hits never instantiate anything.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitImpactFeedback : MonoBehaviour
    {
        [SerializeField, Tooltip("Health to listen to. Found on this object when empty.")]
        private HealthComponent health;

        [SerializeField, Tooltip("Spark prefab: a root with child particle systems in world space. Optional.")]
        private GameObject sparkPrefab;

        [SerializeField, Tooltip("Particles emitted per child system per hit, in child order. Missing entries use the last value.")]
        private int[] emitCounts = { 14, 1, 1 };

        [SerializeField, Min(0f), Tooltip("Height of the contact point above this character's origin.")]
        private float contactHeight = 1.1f;

        [SerializeField, Min(0f), Tooltip("Contact point offset from the centre toward the attacker (roughly body radius).")]
        private float contactRadius = 0.35f;

        [SerializeField, Tooltip("Camera shake channel. Optional.")]
        private CameraShakeChannel shakeChannel;

        [SerializeField, Range(0f, 1f), Tooltip("Trauma added by a non-lethal hit.")]
        private float hitTrauma = 0.3f;

        [SerializeField, Range(0f, 1f), Tooltip("Trauma added by the killing hit.")]
        private float killTrauma = 0.5f;

        private Transform _spark;
        private ParticleSystem[] _systems;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(HitImpactFeedback)} on '{name}' has no {nameof(HealthComponent)}.", this);
                enabled = false;
                return;
            }

            if (sparkPrefab != null)
            {
                GameObject instance = Instantiate(sparkPrefab);
                instance.name = $"{sparkPrefab.name} ({name})";
                _spark = instance.transform;
                _systems = instance.GetComponentsInChildren<ParticleSystem>();
            }

            health.Damaged += OnDamaged;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
            }

            if (_spark != null)
            {
                Destroy(_spark.gameObject);
            }
        }

        private void OnDamaged(DamageResult result)
        {
            // Chip damage through the guard has its own feedback (GuardFeedback).
            if (result.Info.Guarded)
            {
                return;
            }

            Vector3 centre = transform.position + Vector3.up * contactHeight;
            Vector3 away = transform.forward * -1f;
            GameObject source = result.Info.Source;
            if (source != null)
            {
                Vector3 flat = transform.position - source.transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f)
                {
                    away = flat.normalized;
                }
            }

            EmitSpark(centre - away * contactRadius, away);

            if (shakeChannel != null)
            {
                shakeChannel.Raise(result.CurrentHp > 0 ? hitTrauma : killTrauma);
            }
        }

        private void EmitSpark(Vector3 position, Vector3 direction)
        {
            if (_spark == null)
            {
                return;
            }

            _spark.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
            for (int i = 0; i < _systems.Length; i++)
            {
                int count = emitCounts.Length == 0 ? 1 : emitCounts[Mathf.Min(i, emitCounts.Length - 1)];
                _systems[i].Emit(count);
            }
        }
    }
}
