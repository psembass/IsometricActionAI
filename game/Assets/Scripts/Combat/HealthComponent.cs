using System;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Combat
{
    /// <summary>
    /// Thin scene adapter over <see cref="Health"/>. Builds the model from a <see cref="HealthConfig"/>,
    /// forwards its events to C# listeners and Inspector-wired UnityEvents, and forwards calls.
    /// All rules live in <see cref="Health"/>.
    /// </summary>
    public sealed class HealthComponent : MonoBehaviour
    {
        [SerializeField] private HealthConfig config;
        [SerializeField] private UnityEvent<DamageResult> onDamaged;
        [SerializeField] private UnityEvent onDied;
#if UNITY_EDITOR
        [SerializeField, Min(1)] private int debugAmount = 10;
#endif

        public event Action<DamageResult> Damaged;
        public event Action Died;

        /// <summary>The underlying model. Null when the config is missing.</summary>
        public Health Health { get; private set; }

        /// <summary>This character's hitstop clock, or null when it has no <see cref="HitstopComponent"/>.</summary>
        public HitstopClock Hitstop { get; private set; }

        public int CurrentHp => Health?.CurrentHp ?? 0;
        public int MaxHp => Health?.MaxHp ?? 0;
        public bool IsDead => Health?.IsDead ?? false;

        public bool IsInvulnerable
        {
            get => Health?.IsInvulnerable ?? false;
            set
            {
                if (Health != null)
                {
                    Health.IsInvulnerable = value;
                }
            }
        }

        public void AddInvulnerability(object source) => Health?.AddInvulnerability(source);

        public void RemoveInvulnerability(object source) => Health?.RemoveInvulnerability(source);

        /// <summary>Adds or removes <paramref name="source"/> according to <paramref name="active"/>.</summary>
        public void SetInvulnerability(object source, bool active)
        {
            if (active)
            {
                AddInvulnerability(source);
            }
            else
            {
                RemoveInvulnerability(source);
            }
        }

        private void Awake()
        {
            Hitstop = TryGetComponent(out HitstopComponent hitstop) ? hitstop.Clock : null;

            if (config == null)
            {
                Debug.LogError($"{nameof(HealthComponent)} on '{name}' has no {nameof(HealthConfig)} assigned.", this);
                enabled = false;
                return;
            }

            Health = new Health(config.MaxHp);
            Health.Damaged += HandleDamaged;
            Health.Died += HandleDied;
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.Damaged -= HandleDamaged;
                Health.Died -= HandleDied;
            }
        }

        public void TakeDamage(DamageInfo info) => Health?.TakeDamage(info);

        public void Heal(int amount) => Health?.Heal(amount);

        private void HandleDamaged(DamageResult result)
        {
            Damaged?.Invoke(result);
            onDamaged?.Invoke(result);
        }

        private void HandleDied()
        {
            Died?.Invoke();
            onDied?.Invoke();
        }

#if UNITY_EDITOR
        [ContextMenu("Debug: Take Damage")]
        private void DebugTakeDamage() => TakeDamage(new DamageInfo(debugAmount));

        [ContextMenu("Debug: Heal")]
        private void DebugHeal() => Heal(debugAmount);
#endif
    }
}
