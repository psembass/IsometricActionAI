using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Logs every hit its <see cref="HealthComponent"/> takes, and its death. Used on the Player so enemy
    /// damage is visible without a health bar. Has no Update.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class HealthLogger : MonoBehaviour
    {
        private HealthComponent _health;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
        }

        private void OnDamaged(DamageResult result)
        {
            string source = result.Info.Source != null ? result.Info.Source.name : "none";
            Debug.Log(
                $"{name} took {result.Info.Amount} from {source} ({result.Info.SourceTeam}), HP {result.CurrentHp}/{_health.MaxHp}",
                this);
        }

        private void OnDied()
        {
            Debug.Log($"{name} died", this);
        }
    }
}
