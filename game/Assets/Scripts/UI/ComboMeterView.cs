using Game.Combat;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Thin view of <see cref="ComboMeter"/>: feeds it the player's damaged-enemy counts and the player's
    /// damage, ticks its timeout and writes "Combo N" into a label in the top-right of the HUD. The text
    /// is rewritten only when the count changes.
    /// </summary>
    public sealed class ComboMeterView : MonoBehaviour
    {
        [Tooltip("The player's hit detector. Its damaged enemies add to the combo. Required.")]
        [SerializeField] private PlayerHitDetector hits;

        [Tooltip("The player's health. Losing HP breaks the combo. Required.")]
        [SerializeField] private HealthComponent playerHealth;

        [Tooltip("Label that shows \"Combo N\". Required.")]
        [SerializeField] private TMP_Text label;

        [Tooltip("Seconds without damaging an enemy after which the combo breaks.")]
        [SerializeField, Min(0.1f)] private float timeoutSeconds = 3f;

        [Tooltip("The label is shown only from this count on.")]
        [SerializeField, Min(1)] private int minimumShown = 2;

        [Tooltip("Text before the count.")]
        [SerializeField] private string prefix = "Combo ";

        private ComboMeter _meter;

        private void Start()
        {
            if (hits == null || playerHealth == null || label == null)
            {
                Debug.LogError(
                    $"{nameof(ComboMeterView)} on '{name}' needs a {nameof(PlayerHitDetector)}, a player {nameof(HealthComponent)} and a label; hiding the combo label.",
                    this);
                gameObject.SetActive(false);
                return;
            }

            _meter = new ComboMeter(timeoutSeconds);
            _meter.Changed += Render;
            hits.EnemiesDamaged += OnEnemiesDamaged;
            playerHealth.Damaged += OnPlayerDamaged;
            Render(0);
        }

        private void Update() => _meter?.Tick(Time.time);

        private void OnDestroy()
        {
            if (_meter == null)
            {
                return;
            }

            if (hits != null)
            {
                hits.EnemiesDamaged -= OnEnemiesDamaged;
            }

            if (playerHealth != null)
            {
                playerHealth.Damaged -= OnPlayerDamaged;
            }
        }

        private void OnEnemiesDamaged(int count) => _meter.AddHits(count, Time.time);

        private void OnPlayerDamaged(DamageResult result) => _meter.Break();

        private void Render(int count)
        {
            bool shown = count >= minimumShown;
            label.enabled = shown;
            if (shown)
            {
                label.SetText(prefix + count);
            }
        }
    }
}
