using Game.Combat;
using TMPro;
using UnityEngine;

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

        [Tooltip("Fill rectangle. Its right anchor is set to the fill fraction, so it needs no sprite.")]
        [SerializeField] private RectTransform fill;

        [Tooltip("Label showing \"current / max\".")]
        [SerializeField] private TMP_Text label;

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

        private void OnDestroy()
        {
            if (_model != null && target != null)
            {
                target.Damaged -= _model.Apply;
            }
        }

        private void Render()
        {
            if (fill != null)
            {
                Vector2 anchor = fill.anchorMax;
                anchor.x = _model.Fill;
                fill.anchorMax = anchor;
            }

            if (label != null)
            {
                label.text = _model.Label;
            }
        }
    }
}
