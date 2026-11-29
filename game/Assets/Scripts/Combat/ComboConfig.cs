using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable combo tuning. Every timing, window, buffer, lunge and crossfade value lives
    /// here (never in code). The player's instance is Assets/Data/Combat/PlayerComboConfig.asset.
    /// Defaults are placeholders to be tuned in Play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Combo Config", fileName = "ComboConfig")]
    public sealed class ComboConfig : ScriptableObject
    {
        [Header("Attacks")]
        [Tooltip("Durations should match the clip lengths: Sword_Regular_A is 0.375 s (trimmed in the importer, its original last frame snapped back to the start pose), with recovery clip Sword_Regular_A_Rec at 0.917 s.")]
        [SerializeField] private AttackStepConfig attack1 = new AttackStepConfig(0.375f, 0.20f, 0.90f, 0.917f, 0.3f, 0.10f,
            new AttackHitConfig(0.10f, 0.20f, 10, new Vector3(0f, 1f, 1.0f), new Vector3(1.6f, 1.2f, 1.4f)));

        [Tooltip("Durations should match the clip lengths: Sword_Regular_B is 0.458 s (trimmed in the importer, its original last frame snapped back to the start pose), with recovery clip Sword_Regular_B_Rec at 0.958 s.")]
        [SerializeField] private AttackStepConfig attack2 = new AttackStepConfig(0.458f, 0.25f, 1.00f, 0.958f, 0.3f, 0.10f,
            new AttackHitConfig(0.12f, 0.25f, 10, new Vector3(0f, 1f, 1.0f), new Vector3(1.6f, 1.2f, 1.4f)));

        [Tooltip("Chain window is unused: Attack3 ends the combo. Sword_Regular_C (1.667 s) has no recovery clip, so duration plus recovery duration should add up to 1.667 s.")]
        [SerializeField] private AttackStepConfig attack3 = new AttackStepConfig(0.75f, 0f, 0f, 0.917f, 0.5f, 0.15f,
            new AttackHitConfig(0.25f, 0.45f, 25, new Vector3(0f, 1f, 1.2f), new Vector3(2.4f, 1.2f, 1.8f)));

        [Header("Dash attack")]
        [Tooltip("Entered from a forward dash. Stands alone: the chain window is unused. After a dash the attack carries on the dash's remaining movement, so the lunge fields here only apply without a dash, and duration should be at least the dash duration. Sword_Dash_RM is 1.58 s, so duration plus recovery duration should be fitted to it. Hit values are placeholders to tune against the blade.")]
        [SerializeField] private AttackStepConfig dashAttack = ComboTimings.DefaultDashAttack;

        [Header("Input")]
        [Tooltip("How long before a chain window opens, or before a recovery ends, a press is remembered.")]
        [SerializeField, Min(0f)] private float inputBufferSeconds = 0.25f;

        [Header("Animation crossfades")]
        [SerializeField, Min(0f)] private float attackCrossfadeSeconds = 0.05f;
        [SerializeField, Min(0f)] private float recoveryCrossfadeSeconds = 0.1f;
        [Tooltip("Blend back to idle/run when the combo ends or is cancelled.")]
        [SerializeField, Min(0f)] private float exitCrossfadeSeconds = 0.15f;

        /// <summary>Builds the immutable snapshot the state machine runs on.</summary>
        public ComboTimings ToTimings()
        {
            return new ComboTimings(
                attack1,
                attack2,
                attack3,
                inputBufferSeconds,
                attackCrossfadeSeconds,
                recoveryCrossfadeSeconds,
                exitCrossfadeSeconds,
                dashAttack);
        }
    }
}
