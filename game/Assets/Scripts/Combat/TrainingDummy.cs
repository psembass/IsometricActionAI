using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Static test target: logs every hit its <see cref="HealthComponent"/> takes, and its death.
    /// It does not move or react, and has no Update.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class TrainingDummy : MonoBehaviour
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
