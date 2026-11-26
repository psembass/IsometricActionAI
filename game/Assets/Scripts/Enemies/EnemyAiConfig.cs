using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Designer-editable AI tuning of one enemy type (Assets/Data/Combat/Orc*AiConfig.asset).
    /// Speed, acceleration and attack range are copied to the NavMeshAgent at startup.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy AI Config", fileName = "EnemyAiConfig")]
    public sealed class EnemyAiConfig : ScriptableObject
    {
        [Tooltip("Top speed in metres per second. Copied to the NavMeshAgent at startup.")]
        [SerializeField, Min(0f)] private float moveSpeed = 4f;

        [Tooltip("Metres per second squared. Copied to the NavMeshAgent at startup.")]
        [SerializeField, Min(0f)] private float acceleration = 30f;

        [Tooltip("Maximum turn rate in degrees per second.")]
        [SerializeField, Min(0f)] private float turnSpeedDegrees = 400f;

        [Tooltip("An idle enemy notices the player at or inside this distance (metres).")]
        [SerializeField, Min(0f)] private float aggroRadius = 8f;

        [Tooltip("A chasing or attacking enemy gives up beyond this distance (metres). Must be at least the aggro radius, or it is raised to it.")]
        [SerializeField, Min(0f)] private float loseAggroRadius = 12f;

        [Tooltip("The enemy stops and attacks at or inside this distance (metres). Must not exceed the aggro radius. Used as the agent's stopping distance.")]
        [SerializeField, Min(0f)] private float attackRange = 1.8f;

        [Tooltip("Extra metres beyond the attack range before an attacking enemy resumes the chase. Stops flicker at the edge.")]
        [SerializeField, Min(0f)] private float attackExitMargin = 0.3f;

        public EnemyAiSettings ToSettings() => new EnemyAiSettings(
            moveSpeed, acceleration, turnSpeedDegrees, aggroRadius, loseAggroRadius, attackRange, attackExitMargin);
    }
}
