using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Marker on the object enemies chase (the Player). Registers itself, and its optional health, while enabled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AiTarget : MonoBehaviour
    {
        [Tooltip("The target's health. Found on this object when empty. Enemies ignore a target whose health is dead.")]
        [SerializeField] private HealthComponent health;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }
        }

        private void OnEnable() => AiTargetRegistry.Register(transform, health);

        private void OnDisable() => AiTargetRegistry.Unregister(transform);
    }
}
