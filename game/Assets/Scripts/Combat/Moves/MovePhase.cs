namespace Game.Combat.Moves
{
    /// <summary>Phase of a running move. <see cref="None"/> means no move is running (before its start or after its end).</summary>
    public enum MovePhase
    {
        None = 0,
        Startup = 1,
        Active = 2,
        Recovery = 3,
    }
}
