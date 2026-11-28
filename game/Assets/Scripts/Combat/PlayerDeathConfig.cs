using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable player death tuning (Assets/Data/Combat/PlayerDeathConfig.asset).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Player Death Config", fileName = "PlayerDeathConfig")]
    public sealed class PlayerDeathConfig : ScriptableObject
    {
        [Tooltip("Seconds of game time between death and the \"You died\" prompt. Keep it a little longer than the Death_D clip (2.167 s measured), so the default is clip length + 0.2 s.")]
        [SerializeField, Min(0f)] private float promptDelaySeconds = 2.37f;

        [Tooltip("Seconds the crossfade into the death animation takes.")]
        [SerializeField, Min(0f)] private float deathCrossfadeSeconds = 0.1f;

        public PlayerDeathTimings ToTimings() => new PlayerDeathTimings(promptDelaySeconds, deathCrossfadeSeconds);
    }
}
