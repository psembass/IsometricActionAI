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

        /// <summary>
        /// Seconds of stun the hit asks for. <see cref="Health"/> ignores it; listeners decide whether
        /// the hit stuns (it only reaches them through a <see cref="Health.Damaged"/> that removed HP).
        /// 0 means no stun.
        /// </summary>
        public readonly float StunSeconds;

        public DamageInfo(int amount, GameObject source = null, Team sourceTeam = Team.Neutral, float stunSeconds = 0f)
        {
            Amount = amount;
            Source = source;
            SourceTeam = sourceTeam;
            StunSeconds = stunSeconds;
        }
    }
}
