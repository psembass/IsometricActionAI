namespace Game.Enemies
{
    /// <summary>What an enemy that waits for an attack slot is doing on the ring around the player.</summary>
    public enum CrowdMode
    {
        /// <summary>Walks sideways around the player.</summary>
        Strafe,

        /// <summary>Stands on the ring, still facing the player.</summary>
        Pause,

        /// <summary>Backs away quickly because the player came too close.</summary>
        StepBack,

        /// <summary>The first half of a feint: a short step toward the player.</summary>
        FeintIn,

        /// <summary>The second half of a feint: back out to the ring.</summary>
        FeintOut,

        /// <summary>Stands and plays a taunt.</summary>
        Taunt,
    }
}
