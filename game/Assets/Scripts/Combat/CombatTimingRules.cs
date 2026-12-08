using System;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable values of the timing rules, checked by EditMode tests against the real move assets.
    /// The project's instance is Assets/Data/Combat/CombatTimingRules.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "CombatTimingRules", menuName = "Game/Combat/Timing Rules")]
    public sealed class CombatTimingRules : ScriptableObject
    {
        [Tooltip("Frames (60 fps) the player needs to react to a telegraph.")]
        [SerializeField] private int reactionFrames = 18;

        [Tooltip("Safety margin in frames added on top.")]
        [SerializeField] private int marginFrames = 4;

        public int ReactionFrames => reactionFrames;

        public int MarginFrames => marginFrames;

        /// <summary>Returns null when valid, otherwise an error naming the negative field.</summary>
        public string Validate()
        {
            if (reactionFrames < 0)
            {
                return $"{nameof(reactionFrames)} must not be negative (was {reactionFrames}).";
            }

            return marginFrames < 0 ? $"{nameof(marginFrames)} must not be negative (was {marginFrames})." : null;
        }

        /// <summary>
        /// Shortest startup an enemy attack may have to be dodged on reaction. The dodge startup is the time
        /// from the dodge press until its invulnerability starts, rounded up to whole frames.
        /// </summary>
        public int RequiredEnemyStartupFrames(float dodgeStartupSeconds)
        {
            int dodgeFrames = (int)Math.Ceiling(
                (double)dodgeStartupSeconds * FrameTime.Fps - FrameTime.BoundaryEpsilonFrames);
            return reactionFrames + Math.Max(dodgeFrames, 0) + marginFrames;
        }
    }
}
