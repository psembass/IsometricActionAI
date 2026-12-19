namespace Game.Combat
{
    /// <summary>
    /// What a hit does to the target's height (launcher-juggle): lift it, hold an airborne target where it is, or
    /// drive an airborne target down. <see cref="Health"/> ignores it; the target's airborne adapter applies it.
    /// The default value does nothing.
    /// </summary>
    public readonly struct AirHit
    {
        /// <summary>Meters the hit lifts the target, before the target's own launch scale. 0 means no launch.</summary>
        public readonly float LaunchHeight;

        /// <summary>Seconds an airborne target stops falling. 0 means no hold.</summary>
        public readonly float HoldSeconds;

        /// <summary>True when the hit drives an airborne target down.</summary>
        public readonly bool Slam;

        public AirHit(float launchHeight, float holdSeconds, bool slam)
        {
            LaunchHeight = launchHeight;
            HoldSeconds = holdSeconds;
            Slam = slam;
        }

        /// <summary>True when the hit has any air effect.</summary>
        public bool Any => LaunchHeight > 0f || HoldSeconds > 0f || Slam;
    }
}
