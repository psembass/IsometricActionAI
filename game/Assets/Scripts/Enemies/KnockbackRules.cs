using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# rules of the push a player attack gives an enemy: how far (the attack's distance scaled by the
    /// enemy's knockback scale), which way (away from the attacker on the ground plane) and how long the enemy
    /// stays stunned so its AI does not fight the slide. The slide itself is <see cref="KnockbackSlide"/>.
    /// </summary>
    public static class KnockbackRules
    {
        // Below this the attacker and the target count as overlapping, so the attacker's facing is used.
        private const float OverlapEpsilon = 1e-3f;

        /// <summary>
        /// Meters this enemy is pushed, or 0 for no push: a lethal hit (the death sequence owns the body), a hit
        /// while an Armor window of its swing is open, or a distance, duration or scale of 0 or less.
        /// </summary>
        public static float DistanceFor(float hitDistance, float hitSeconds, float knockbackScale, int hpAfterHit, bool armored)
        {
            if (hpAfterHit <= 0 || armored || !(hitSeconds > 0f))
            {
                return 0f;
            }

            float distance = hitDistance * knockbackScale;
            return distance > 0f ? distance : 0f;
        }

        /// <summary>
        /// Unit direction on the ground plane from <paramref name="attacker"/> to <paramref name="target"/>. When
        /// the two overlap, the attacker's flat forward; when that is zero too, world forward.
        /// </summary>
        public static Vector3 Direction(Vector3 attacker, Vector3 attackerForward, Vector3 target)
        {
            Vector3 away = target - attacker;
            away.y = 0f;
            if (away.sqrMagnitude > OverlapEpsilon * OverlapEpsilon)
            {
                return away.normalized;
            }

            attackerForward.y = 0f;
            return attackerForward.sqrMagnitude > OverlapEpsilon * OverlapEpsilon ? attackerForward.normalized : Vector3.forward;
        }

        /// <summary>
        /// Seconds the enemy must stay stunned for a hit: its own stun, or the hitstop plus the slide when the push
        /// lasts longer, so the AI never chases or swings while it is still sliding. No push leaves the stun as is.
        /// </summary>
        public static float StunSecondsWithSlide(float stunSeconds, float pushDistance, float slideSeconds, float hitstopSeconds)
        {
            float stun = stunSeconds > 0f ? stunSeconds : 0f;
            if (!(pushDistance > 0f) || !(slideSeconds > 0f))
            {
                return stun;
            }

            float slide = slideSeconds + (hitstopSeconds > 0f ? hitstopSeconds : 0f);
            return slide > stun ? slide : stun;
        }
    }
}
