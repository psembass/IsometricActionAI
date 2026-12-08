using System;
using UnityEngine;

namespace Game.Combat.Moves
{
    /// <summary>One clip of a move's animation and the animator state that plays it.</summary>
    [Serializable]
    public struct MoveClipSegment
    {
        public AnimationClip clip;

        [Tooltip("Name of the animator state that plays the clip.")]
        public string animatorState;

        [Tooltip("The Speed value of that animator state in the controller, so the playback speed can allow for it. 0 counts as 1.")]
        public float stateSpeed;
    }
}
