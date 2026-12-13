using Game.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Thin uGUI view of <see cref="HealthBarModel"/>. It builds the model in Start (after
    /// <see cref="HealthComponent"/> has built its Health), feeds it the target's damage results and
    /// renders on change. No Update: the bar changes only when a damage notification arrives.
    /// </summary>
    public sealed class HealthBarView : MonoBehaviour
    {
        [Tooltip("The player's health. Required: without it an error is logged and the bar hides.")]
        [SerializeField] private HealthComponent target;

        [Tooltip("Red fill Image (Filled, Horizontal, origin Left) laid over the empty bar, same rect and sprite size.")]
        [SerializeField] private Image fill;

        [Tooltip("Where the slot starts, as a fraction of the fill sprite's width. 0 HP fills up to here (nothing visible).")]
        [Range(0f, 1f)]
        [SerializeField] private float slotStart = 0.135f;

        [Tooltip("Where the slot ends, as a fraction of the fill sprite's width. Max HP fills up to here.")]
        [Range(0f, 1f)]
        [SerializeField] private float slotEnd = 0.854f;

        private HealthBarModel _model;

        private void Start()
        {
            if (target == null || target.MaxHp < 1)
            {
                Debug.LogError(
                    $"{nameof(HealthBarView)} on '{name}' has no player {nameof(HealthComponent)} with a valid config to show; hiding the bar.",
                    this);
                gameObject.SetActive(false);
                return;
            }

            _model = new HealthBarModel(target.MaxHp, target.CurrentHp);
            _model.Changed += Render;
            target.Damaged += _model.Apply;
            Render();
        }

        // Editor only: lets Slot Start / Slot End be tuned in the Inspector during Play mode
        // without waiting for the next hit. Not called in builds.
        private void OnValidate()
        {
            if (_model != null)
            {
                Render();
            }
        }

        private void OnDestroy()
        {
            if (_model != null && target != null)
            {
                target.Damaged -= _model.Apply;
            }
        }

        private void Render()
        {
            if (fill == null)
            {
                return;
            }

            // The sprite has frame on both sides of the slot: map the HP fraction onto the slot only,
            // so the visible red length is linear in HP. Empty HP shows no red at all.
            fill.fillAmount = _model.IsEmpty ? 0f : Mathf.Lerp(slotStart, slotEnd, _model.Fill);
        }
    }
}
