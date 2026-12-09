using Game.Combat;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Weight of the plunge's landing even when it hits nothing: a camera shake and a burst of the impact
    /// particles at the player's feet as the slam starts.
    /// </summary>
    public sealed class PlungeImpactFeedback : MonoBehaviour
    {
        [SerializeField, Tooltip("Found on this object when empty.")]
        private PlayerCombat combat;

        [SerializeField] private CameraShakeChannel shakeChannel;

        [SerializeField, Range(0f, 1f)] private float trauma = 0.6f;

        [SerializeField, Tooltip("Optional particle prefab burst at the feet (child systems emit their own counts).")]
        private GameObject impactPrefab;

        [SerializeField, Min(1)] private int particlesPerSystem = 24;

        private float _feetOffset;
        private GameObject _impact;
        private ParticleSystem[] _systems;

        private void Awake()
        {
            if (combat == null)
            {
                combat = GetComponent<PlayerCombat>();
            }

            // The player's pivot is the controller's centre, not its feet.
            var controller = GetComponent<CharacterController>();
            _feetOffset = controller != null ? controller.center.y - controller.height * 0.5f : 0f;

            if (impactPrefab != null)
            {
                _impact = Instantiate(impactPrefab);
                _impact.name = impactPrefab.name + " (plunge)";
                _systems = _impact.GetComponentsInChildren<ParticleSystem>();
            }
        }

        private void OnEnable()
        {
            if (combat != null)
            {
                combat.AttackStarted += OnAttackStarted;
            }
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.AttackStarted -= OnAttackStarted;
            }
        }

        private void OnDestroy()
        {
            if (_impact != null)
            {
                Destroy(_impact);
            }
        }

        private void OnAttackStarted(int step)
        {
            if (step != ComboTimings.PlungeStep)
            {
                return;
            }

            if (shakeChannel != null)
            {
                shakeChannel.Raise(trauma);
            }

            if (_impact != null)
            {
                _impact.transform.SetPositionAndRotation(
                    transform.position + Vector3.up * (_feetOffset + 0.05f), Quaternion.LookRotation(Vector3.up));
                foreach (ParticleSystem system in _systems)
                {
                    system.Emit(particlesPerSystem);
                }
            }
        }
    }
}
