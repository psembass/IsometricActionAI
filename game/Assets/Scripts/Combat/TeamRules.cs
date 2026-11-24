namespace Game.Combat
{
    /// <summary>Which teams an attacker may damage. Plain C#, no physics.</summary>
    public static class TeamRules
    {
        /// <summary>A Neutral attacker hits everyone, any other attacker hits every team but its own.</summary>
        public static bool CanHit(Team attacker, Team target)
        {
            return attacker == Team.Neutral || attacker != target;
        }
    }
}
