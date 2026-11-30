using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Timing and lunge values for one attack of the combo. Serialized inside <see cref="ComboConfig"/>
    /// and copied into <see cref="ComboTimings"/>, so the state machine never touches a Unity object.
    /// All times are seconds measured from the start of the state they belong to.
    /// </summary>
    [Serializable]
    public struct AttackStepConfig
    {
        [Tooltip("Seconds the attack lasts. Keep equal to its animation clip length, otherwise the clip is cut off or freezes on its last frame.")]
        public float duration;

        [Tooltip("Time since the attack started at which a press chains to the next attack. Unused on Attack3.")]
        public float chainWindowStart;

        [Tooltip("Time since the attack started at which the chain window closes. May be later than the duration, so the window covers part of the recovery. Must not exceed duration + recovery duration. Unused on Attack3.")]
        public float chainWindowEnd;

        [Tooltip("Seconds of recovery that play after this attack when the combo is not chained on.")]
        public float recoveryDuration;

        [Tooltip("Meters moved along the facing over the lunge duration. 0 means no movement.")]
        public float lungeDistance;

        [Tooltip("Seconds, from the start of the attack, over which the lunge is spread. Must not exceed the duration.")]
        public float lungeDuration;

        [Tooltip("When this attack's hit window opens and closes, its damage and its hitbox.")]
        public AttackHitConfig hit;

        [Tooltip("Seconds an enemy hit by this attack is stunned, before the enemy's own stun scale. Must not be negative. 0 means this attack does not stun.")]
        public float stunSeconds;

        public AttackStepConfig(
            float duration,
            float chainWindowStart,
            float chainWindowEnd,
            float recoveryDuration,
            float lungeDistance,
            float lungeDuration)
            : this(duration, chainWindowStart, chainWindowEnd, recoveryDuration, lungeDistance, lungeDuration, default)
        {
        }

        public AttackStepConfig(
            float duration,
            float chainWindowStart,
            float chainWindowEnd,
            float recoveryDuration,
            float lungeDistance,
            float lungeDuration,
            AttackHitConfig hit,
            float stunSeconds = 0f)
        {
            this.duration = duration;
            this.chainWindowStart = chainWindowStart;
            this.chainWindowEnd = chainWindowEnd;
            this.recoveryDuration = recoveryDuration;
            this.lungeDistance = lungeDistance;
            this.lungeDuration = lungeDuration;
            this.hit = hit;
            this.stunSeconds = stunSeconds;
        }
    }

    /// <summary>
    /// Hit values of one attack. Times are seconds from the start of the attack. A window whose start
    /// equals its end is empty: the attack never hits. The hitbox is in the attacker's local space
    /// (x right, y up, z forward) and <see cref="hitboxSize"/> is the full size.
    /// </summary>
    [Serializable]
    public struct AttackHitConfig
    {
        [Tooltip("Seconds after the attack starts at which its hit window opens.")]
        public float hitWindowStart;

        [Tooltip("Seconds after the attack starts at which its hit window closes. Must not exceed the attack's duration. Equal to the start means the attack never hits.")]
        public float hitWindowEnd;

        [Tooltip("Damage dealt to each target once per swing. At least 1 when the hit window is not empty.")]
        public int damage;

        [Tooltip("Center of the hitbox in the attacker's local space: x right, y up, z forward.")]
        public Vector3 hitboxCenter;

        [Tooltip("Full size of the hitbox in meters. Must be greater than zero on every axis when the hit window is not empty.")]
        public Vector3 hitboxSize;

        public AttackHitConfig(float hitWindowStart, float hitWindowEnd, int damage, Vector3 hitboxCenter, Vector3 hitboxSize)
        {
            this.hitWindowStart = hitWindowStart;
            this.hitWindowEnd = hitWindowEnd;
            this.damage = damage;
            this.hitboxCenter = hitboxCenter;
            this.hitboxSize = hitboxSize;
        }

        /// <summary>True when the window has a length, so the attack can hit.</summary>
        public bool HasWindow => hitWindowEnd > hitWindowStart;
    }
}
