namespace Game.Combat
{
    /// <summary>
    /// Lets another component veto attack presses without Combat knowing about it. While
    /// <see cref="BlocksAttackPress"/> is true, <see cref="PlayerCombat"/> drops the press: it is not
    /// remembered and starts nothing later. Implemented by the mobility adapter for dashes and jumps.
    /// </summary>
    public interface IAttackGate
    {
        bool BlocksAttackPress { get; }
    }
}
