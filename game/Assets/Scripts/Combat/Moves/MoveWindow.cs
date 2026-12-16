using System;
using UnityEngine;

namespace Game.Combat.Moves
{
    /// <summary>
    /// A typed window on a move, from its <see cref="start"/> point until its <see cref="end"/> point (exclusive).
    /// The points are phase positions, so the window follows the phases when their lengths change. Resolve it to
    /// frames with <see cref="MoveTimeline.WindowFrames"/>.
    /// </summary>
    [Serializable]
    public struct MoveWindow
    {
        public MoveWindowType type;

        [Tooltip("Where the window opens: a phase and a 0–1 position inside it.")]
        public MovePoint start;

        [Tooltip("Where the window closes (exclusive): a phase and a 0–1 position inside it.")]
        public MovePoint end;

        public MoveWindow(MoveWindowType type, MovePoint start, MovePoint end)
        {
            this.type = type;
            this.start = start;
            this.end = end;
        }

        /// <summary>A window over one whole phase.</summary>
        public static MoveWindow Phase(MoveWindowType type, MovePointPhase phase) =>
            new MoveWindow(type, new MovePoint(phase, 0f), new MovePoint(phase, 1f));

        /// <summary>A window between two points.</summary>
        public static MoveWindow Between(MoveWindowType type, MovePoint start, MovePoint end) =>
            new MoveWindow(type, start, end);

        /// <summary>A window over the whole move.</summary>
        public static MoveWindow WholeMove(MoveWindowType type) =>
            new MoveWindow(type, MovePoint.MoveStart, MovePoint.MoveEnd);

        /// <summary>
        /// The window that resolves to <paramref name="startFrame"/>–<paramref name="endFrame"/> under the move's
        /// current phase lengths (see <see cref="MovePoint.AtFrame"/>). Frames outside the move give an invalid window.
        /// </summary>
        public static MoveWindow FromFrames(MoveData move, MoveWindowType type, int startFrame, int endFrame) =>
            new MoveWindow(type, MovePoint.AtFrame(move, startFrame, false), MovePoint.AtFrame(move, endFrame, true));
    }

    /// <summary>A window resolved to frames from the move's start: open from <see cref="startFrame"/> until <see cref="endFrame"/> (exclusive).</summary>
    public readonly struct MoveWindowFrames
    {
        public readonly MoveWindowType type;
        public readonly int startFrame;
        public readonly int endFrame;

        public MoveWindowFrames(MoveWindowType type, int startFrame, int endFrame)
        {
            this.type = type;
            this.startFrame = startFrame;
            this.endFrame = endFrame;
        }
    }
}
