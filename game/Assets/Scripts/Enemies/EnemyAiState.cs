namespace Game.Enemies
{
    /// <summary>The AI state of an enemy. Dead is final. Stunned lasts until its stun ends.</summary>
    public enum EnemyAiState
    {
        Idle,
        Chase,
        Attack,
        Dead,
        Stunned,
    }
}
