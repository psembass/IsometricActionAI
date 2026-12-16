using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat.Moves
{
    /// <summary>
    /// Frame data of one move: three phases, typed windows and hitstop, all in 60 fps frames.
    /// Used by the player's attacks and by enemy swings. Check it with <see cref="MoveValidator"/>.
    /// </summary>
    [Serializable]
    public sealed class MoveData
    {
        [Min(0)] public int startupFrames;
        [Min(0)] public int activeFrames;
        [Min(0)] public int recoveryFrames;

        [Tooltip("Typed windows. Each edge is a phase plus a 0-1 position inside it, so windows follow the phase lengths. The end is exclusive.")]
        public List<MoveWindow> windows = new List<MoveWindow>();

        [Tooltip("Frames both characters freeze when this move removes HP. 0 means no hitstop.")]
        [Min(0)] public int hitstopFrames;

        /// <summary>First frame of the active phase.</summary>
        [Tooltip("Clips and phase markers. Never changes the timing above.")]
        public MoveAnimationData animation = new MoveAnimationData();

        public int ActiveStartFrame => startupFrames;

        /// <summary>First frame after the active phase.</summary>
        public int ActiveEndFrame => startupFrames + activeFrames;

        /// <summary>Length of the whole move, in frames.</summary>
        public int TotalFrames => startupFrames + activeFrames + recoveryFrames;

        /// <summary>A deep copy, so a snapshot taken from an asset can't be changed through the asset.</summary>
        public MoveData Clone()
        {
            return new MoveData
            {
                startupFrames = startupFrames,
                activeFrames = activeFrames,
                recoveryFrames = recoveryFrames,
                windows = windows != null ? new List<MoveWindow>(windows) : new List<MoveWindow>(),
                hitstopFrames = hitstopFrames,
                animation = animation, // read-only at run time, so it is shared
            };
        }
    }
}
