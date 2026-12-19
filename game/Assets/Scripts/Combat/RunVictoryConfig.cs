using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable run victory tuning (Assets/Data/Combat/RunVictoryConfig.asset).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Run Victory Config", fileName = "RunVictoryConfig")]
    public sealed class RunVictoryConfig : ScriptableObject
    {
        [Tooltip("Seconds of game time between the last wave being cleared and the \"Thank you for playing\" screen, so the last enemy's death plays out.")]
        [SerializeField, Min(0f)] private float delaySeconds = 2f;

        public float DelaySeconds => delaySeconds;

        /// <summary>
        /// Returns a usable delay: a negative or NaN value becomes 0, and <paramref name="error"/> says why.
        /// <paramref name="error"/> is null when the value is valid.
        /// </summary>
        public static float SanitizeDelay(float delaySeconds, out string error)
        {
            if (delaySeconds >= 0f)
            {
                error = null;
                return delaySeconds;
            }

            error = $"Delay seconds must not be negative or NaN (was {delaySeconds}); using 0.";
            return 0f;
        }
    }
}
