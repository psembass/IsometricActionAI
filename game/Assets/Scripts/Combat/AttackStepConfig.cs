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

        public AttackStepConfig(
            float duration,
            float chainWindowStart,
            float chainWindowEnd,
            float recoveryDuration,
            float lungeDistance,
            float lungeDuration)
        {
            this.duration = duration;
            this.chainWindowStart = chainWindowStart;
            this.chainWindowEnd = chainWindowEnd;
            this.recoveryDuration = recoveryDuration;
            this.lungeDistance = lungeDistance;
            this.lungeDuration = lungeDuration;
        }
    }
}
