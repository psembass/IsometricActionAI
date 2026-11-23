using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Describes one damage application: how much, who caused it (may be null, e.g. environmental
    /// damage) and which team that source belongs to. Fields are set only through the constructor.
    /// Future descriptive fields (knockback, hit direction) are added as optional constructor
    /// parameters so existing callers keep compiling.
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly GameObject Source;
        public readonly Team SourceTeam;

        public DamageInfo(int amount, GameObject source = null, Team sourceTeam = Team.Neutral)
        {
            Amount = amount;
            Source = source;
            SourceTeam = sourceTeam;
        }
    }
}
