namespace Game.Enemies
{
    /// <summary>The AI state of an enemy. Dead is final.</summary>
    public enum EnemyAiState
    {
        Idle,
        Chase,
        Attack,
        Dead,
    }
}
