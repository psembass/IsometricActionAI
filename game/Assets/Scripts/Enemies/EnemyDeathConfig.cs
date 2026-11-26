using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Designer-editable death timing shared by the orcs (Assets/Data/Combat/EnemyDeathConfig.asset).
    /// Defaults are placeholders to be tuned in Play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy Death Config", fileName = "EnemyDeathConfig")]
    public sealed class EnemyDeathConfig : ScriptableObject
    {
        [Tooltip("Seconds the body stays in place after death. Keep it longer than the Death clip (death1 is 1.63 s), or the body starts sinking while it is still falling.")]
        [SerializeField, Min(0f)] private float lingerSeconds = 2.5f;

        [Tooltip("Seconds the body takes to sink after the linger. 0 removes it right after the linger.")]
        [SerializeField, Min(0f)] private float sinkSeconds = 1f;

        [Tooltip("Metres the body sinks straight down. 0 removes it right after the linger.")]
        [SerializeField, Min(0f)] private float sinkDistance = 0.6f;

        public DeathTimings ToTimings() => new DeathTimings(lingerSeconds, sinkSeconds, sinkDistance);
    }
}
