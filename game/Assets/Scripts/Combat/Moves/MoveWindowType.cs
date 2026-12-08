namespace Game.Combat.Moves
{
    /// <summary>
    /// Kind of timed window on a move. Values are explicit and serialized, so new types (Guard, Parry)
    /// are appended with new numbers and never reorder existing data.
    /// </summary>
    public enum MoveWindowType
    {
        /// <summary>The move's hitbox is active.</summary>
        Hit = 0,

        /// <summary>An input for the next move of a sequence is accepted.</summary>
        Chain = 1,

        /// <summary>Another action (dash, jump) may end the move.</summary>
        Cancel = 2,

        /// <summary>The mover ignores damage.</summary>
        Invulnerability = 3,

        /// <summary>A hit still deals damage but does not stun the mover or cancel the move.</summary>
        Armor = 4,
    }
}
