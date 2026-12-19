using Game.Combat.Moves;

namespace Game.Combat
{
    /// <summary>The step of the hit path that deals the damage and starts the hitstop of both sides.</summary>
    public static class HitstopHit
    {
        /// <summary>
        /// Damages <paramref name="target"/>. Only when HP was removed do both clocks begin the hit's
        /// hitstop. Either clock may be null. Several targets in one frame leave the attacker with one
        /// hitstop, because a clock keeps the longest instead of adding up.
        /// </summary>
        /// <returns>True when the hit removed HP from <paramref name="target"/>.</returns>
        public static bool Apply(Health target, in DamageInfo info, HitstopClock attacker, HitstopClock targetClock)
        {
            int before = target.CurrentHp;
            target.TakeDamage(info);
            bool removedHp = target.CurrentHp < before;
            if (!removedHp || info.HitstopFrames <= 0)
            {
                return removedHp;
            }

            float seconds = FrameTime.ToSeconds(info.HitstopFrames);
            attacker?.Begin(seconds);
            targetClock?.Begin(seconds);
            return true;
        }
    }
}
