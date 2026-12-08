using Game.Combat.Moves;

namespace Game.Combat
{
    /// <summary>What a character's running move is doing right now. Read by stun rules and the debug view.</summary>
    public interface IMoveStateSource
    {
        /// <summary>Phase of the running move, or <see cref="MovePhase.None"/> between moves.</summary>
        MovePhase CurrentPhase { get; }

        /// <summary>True while one of the running move's Armor windows is open.</summary>
        bool IsArmored { get; }

        /// <summary>True while the character is frozen by hitstop.</summary>
        bool InHitstop { get; }
    }
}
