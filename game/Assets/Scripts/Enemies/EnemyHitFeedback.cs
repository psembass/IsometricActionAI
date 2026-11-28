using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Thin adapter that shows a hit on an enemy: it triggers the Hit animation on non-lethal hits,
    /// flashes the whole model through the emission colour and shakes the model child. The envelopes are
    /// the plain C# <see cref="HitFlash"/> and <see cref="HitShake"/>. The component is disabled while
    /// idle, so <see cref="Update"/> costs nothing until a hit.
    /// The shake moves only the model child, never the root or the collider.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyHitFeedback : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Health to listen to. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Animator that gets the hit trigger. Found in the children when empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Swing executor. Found on this object when empty. While it swings the Hit animation is skipped, so a hit never cuts the Attack clip; flash and shake still play.")]
        [SerializeField] private EnemyAttack attack;

        [Tooltip("The model child that is shaken (the object holding the Animator). Taken from the animator when empty.")]
        [SerializeField] private Transform model;

        [Tooltip("Renderers that glow. Every renderer under the model when empty.")]
        [SerializeField] private Renderer[] renderers;

        [Tooltip("Animator trigger parameter that enters the Hit state. Belongs to this enemy's animator controller.")]
        [SerializeField] private string hitTrigger = "Hit";

        [Tooltip("Flash and shake tuning. Required: without it hits play the hit animation only.")]
        [SerializeField] private EnemyHitFeedbackConfig config;

        private HitFlash _flash;
        private HitShake _shake;
        private HitFeedbackTimings _timings;
        private MaterialPropertyBlock _block;
        private int _triggerHash;
        private Vector3 _restLocalPosition;
        private Transform _modelParent;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(EnemyHitFeedback)} on '{name}' has no {nameof(HealthComponent)}, so it can never show a hit.", this);
                enabled = false;
                return;
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (attack == null)
            {
                attack = GetComponent<EnemyAttack>();
            }

            if (model == null && animator != null)
            {
                model = animator.transform;
            }

            if (model != null)
            {
                _restLocalPosition = model.localPosition;
                _modelParent = model.parent;
                if (renderers == null || renderers.Length == 0)
                {
                    renderers = model.GetComponentsInChildren<Renderer>();
                }
            }

            _triggerHash = Animator.StringToHash(hitTrigger);
            _block = new MaterialPropertyBlock();
            _timings = BuildTimings();
            _flash = new HitFlash(_timings);
            _shake = new HitShake(_timings);
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _flash.Tick(deltaTime);
            _shake.Tick(deltaTime);

            ApplyShake();
            ApplyFlash();

            if (!_flash.IsActive && !_shake.IsActive)
            {
                Restore();
                enabled = false;
            }
        }

        private HitFeedbackTimings BuildTimings()
        {
            if (config == null)
            {
                Debug.LogError($"{nameof(EnemyHitFeedback)} on '{name}' has no {nameof(EnemyHitFeedbackConfig)}; hits play the hit animation with no flash and no shake.", this);
                return new HitFeedbackTimings(0f, Color.white, 0f, 0f, 0f, 0f);
            }

            HitFeedbackTimings timings = config.ToTimings().Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(EnemyHitFeedbackConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            return timings;
        }

        private void OnDamaged(DamageResult result)
        {
            // A lethal hit goes straight to Death, so it never sets the hit trigger. A swing cannot be
            // interrupted, so a hit during one skips the Hit animation (flash and shake still play).
            if (result.CurrentHp > 0 && animator != null && (attack == null || !attack.IsSwinging))
            {
                animator.SetTrigger(_triggerHash);
            }

            Vector3 pushDirection = Vector3.zero;
            GameObject source = result.Info.Source;
            if (source != null)
            {
                pushDirection = transform.position - source.transform.position;
            }

            _flash.Trigger();
            _shake.Trigger(pushDirection);

            if (_flash.IsActive || _shake.IsActive)
            {
                enabled = true;
            }
        }

        private void OnDied()
        {
            // Clears a hit trigger set earlier in the same frame, so it cannot pull a dying orc out of Death.
            if (animator != null)
            {
                animator.ResetTrigger(_triggerHash);
            }
        }

        private void ApplyShake()
        {
            if (model == null)
            {
                return;
            }

            Vector3 local = _modelParent != null ? _modelParent.InverseTransformVector(_shake.Offset) : _shake.Offset;
            model.localPosition = _restLocalPosition + local;
        }

        private void ApplyFlash()
        {
            if (!_flash.IsActive)
            {
                return;
            }

            _block.SetColor(EmissionColorId, _timings.FlashColor * _flash.Weight);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(_block);
                }
            }
        }

        private void Restore()
        {
            if (model != null)
            {
                model.localPosition = _restLocalPosition;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(null);
                }
            }
        }
    }
}
