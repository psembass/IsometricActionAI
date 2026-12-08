using System;
using UnityEngine;

namespace Game.Combat.Moves
{
    /// <summary>A point in a move's animation: a segment and a (possibly fractional) frame of that segment's clip.</summary>
    [Serializable]
    public struct MoveMarker
    {
        [Min(0)] public int segmentIndex;

        [Tooltip("In the clip's own frames (its frame rate), not 60 fps move frames.")]
        [Min(0f)] public float sourceFrame;

        public MoveMarker(int segmentIndex, float sourceFrame)
        {
            this.segmentIndex = segmentIndex;
            this.sourceFrame = sourceFrame;
        }
    }
}
