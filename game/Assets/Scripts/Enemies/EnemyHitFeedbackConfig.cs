using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Designer-editable hit feedback shared by the orcs (Assets/Data/Combat/EnemyHitFeedbackConfig.asset):
    /// a short glow and a short shake whenever a hit removes HP. Defaults are placeholders to be tuned in Play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy Hit Feedback Config", fileName = "EnemyHitFeedbackConfig")]
    public sealed class EnemyHitFeedbackConfig : ScriptableObject
    {
        [Header("Flash")]
        [Tooltip("Seconds the glow takes to fade from full to none. 0 turns the flash off.")]
        [SerializeField, Min(0f)] private float flashSeconds = 0.1f;

        [Tooltip("Glow colour at full strength. HDR: raise the intensity for a stronger glow.")]
        [SerializeField, ColorUsage(false, true)] private Color flashColor = Color.white;

        [Header("Shake")]
        [Tooltip("Seconds the shake takes to fade out. 0 turns the shake off.")]
        [SerializeField, Min(0f)] private float shakeSeconds = 0.15f;

        [Tooltip("Side-to-side jitter in metres at full strength.")]
        [SerializeField, Min(0f)] private float shakeAmplitude = 0.05f;

        [Tooltip("Jitter cycles per second.")]
        [SerializeField, Min(0f)] private float shakeFrequency = 30f;

        [Tooltip("Push away from the attacker in metres at full strength. 0 means jitter only.")]
        [SerializeField, Min(0f)] private float pushDistance = 0.08f;

        public HitFeedbackTimings ToTimings()
        {
            return new HitFeedbackTimings(flashSeconds, flashColor, shakeSeconds, shakeAmplitude, shakeFrequency, pushDistance);
        }
    }
}
