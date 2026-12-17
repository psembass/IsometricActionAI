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

        /// <summary>Frames of hitstop for both sides when the hit removes HP. <see cref="Health"/> ignores it.</summary>
        public readonly int HitstopFrames;

        /// <summary>True when the player's guard blocked the hit and only chip damage is left.</summary>
        public readonly bool Guarded;

        /// <summary>
        /// Meters the hit asks to push the target away from <see cref="Source"/>, before the target's own
        /// knockback scale. <see cref="Health"/> ignores it. 0 means no push.
        /// </summary>
        public readonly float KnockbackDistance;

        /// <summary>Seconds the push takes. Only meaningful with a <see cref="KnockbackDistance"/>.</summary>
        public readonly float KnockbackSeconds;

        /// <summary>What the hit does to the target's height: launch, hold or slam. <see cref="Health"/> ignores it.</summary>
        public readonly AirHit Air;

        public DamageInfo(
            int amount, GameObject source = null, Team sourceTeam = Team.Neutral, float stunSeconds = 0f, int hitstopFrames = 0,
            bool guarded = false, float knockbackDistance = 0f, float knockbackSeconds = 0f, AirHit air = default)
        {
            Air = air;
            KnockbackDistance = knockbackDistance;
            KnockbackSeconds = knockbackSeconds;
            Guarded = guarded;
            HitstopFrames = hitstopFrames;
            Amount = amount;
            Source = source;
            SourceTeam = sourceTeam;
            StunSeconds = stunSeconds;
        }
    }
}
