using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat.Moves
{
    /// <summary>
    /// A move's animation: clip segments played in order and the markers where each phase starts. It never
    /// changes the move's timing; see <see cref="MoveAnimationMap"/>.
    /// </summary>
    [Serializable]
    public sealed class MoveAnimationData
    {
        public List<MoveClipSegment> segments = new List<MoveClipSegment>();

        [Tooltip("Where the startup starts.")]
        public MoveMarker startup;

        [Tooltip("The contact pose: shown on the move's first active frame.")]
        public MoveMarker active;

        [Tooltip("Where the recovery starts. It runs to the end of the last segment.")]
        public MoveMarker recovery;

        public bool HasSegments => segments != null && segments.Count > 0;

        /// <summary>The clip facts <see cref="MoveAnimationMap"/> needs. A missing clip has length 0.</summary>
        public MoveClipInfo[] ReadClips()
        {
            if (!HasSegments)
            {
                return Array.Empty<MoveClipInfo>();
            }

            var clips = new MoveClipInfo[segments.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                MoveClipSegment segment = segments[i];
                clips[i] = segment.clip != null
                    ? new MoveClipInfo(segment.clip.length, segment.clip.frameRate, segment.stateSpeed)
                    : new MoveClipInfo(0f, 0f, segment.stateSpeed);
            }

            return clips;
        }
    }
}
