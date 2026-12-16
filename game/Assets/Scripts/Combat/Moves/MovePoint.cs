using System;
using UnityEngine;

namespace Game.Combat.Moves
{
    /// <summary>The phase a <see cref="MovePoint"/> is placed in. Startup is first, so a default point is the move's start.</summary>
    public enum MovePointPhase
    {
        Startup = 0,
        Active = 1,
        Recovery = 2,
    }

    /// <summary>
    /// A position inside a move, authored as a phase plus a 0–1 position within it, so it keeps its place
    /// (and its animation pose) when a phase changes length. Resolved to a whole frame from the move's
    /// current phase lengths: phase start + floor(at × phase length + 0.5). A point in a phase of 0 frames
    /// resolves to that phase's start. A position outside 0–1 is rejected by <see cref="MoveValidator"/>.
    /// </summary>
    [Serializable]
    public struct MovePoint
    {
        [Tooltip("Phase the point is placed in.")]
        public MovePointPhase phase;

        [Tooltip("Position inside the phase: 0 is its first frame, 1 its end (the next phase's first frame).")]
        [Range(0f, 1f)] public float at;

        public MovePoint(MovePointPhase phase, float at)
        {
            this.phase = phase;
            this.at = at;
        }

        /// <summary>The first frame of the move.</summary>
        public static MovePoint MoveStart => new MovePoint(MovePointPhase.Startup, 0f);

        /// <summary>The end of the move (the frame after its last).</summary>
        public static MovePoint MoveEnd => new MovePoint(MovePointPhase.Recovery, 1f);

        /// <summary>True when <see cref="at"/> is a number from 0 to 1.</summary>
        public bool IsValid => at >= 0f && at <= 1f && Enum.IsDefined(typeof(MovePointPhase), phase);

        /// <summary>The frame, from the move's start, this point stands for under the move's current phase lengths.</summary>
        public int Resolve(MoveData move)
        {
            if (move == null)
            {
                return 0;
            }

            PhaseSpan(move, phase, out int start, out int length);
            if (length <= 0)
            {
                return start;
            }

            return start + (int)Math.Floor((double)at * length + 0.5);
        }

        /// <summary>
        /// The point for an absolute frame under the move's current phase lengths, so it resolves back to that
        /// frame. A start point on a phase boundary goes to position 0 of the later phase; an end point
        /// (<paramref name="isEnd"/>) goes to position 1 of the earlier one. A frame outside the move gives a
        /// position outside 0–1, which validation rejects.
        /// </summary>
        public static MovePoint AtFrame(MoveData move, int frame, bool isEnd)
        {
            if (move == null)
            {
                return MoveStart;
            }

            int startup = move.startupFrames;
            int activeEnd = move.ActiveEndFrame;
            MovePointPhase phase;
            if (isEnd ? frame <= startup : frame < startup)
            {
                phase = MovePointPhase.Startup;
            }
            else if (isEnd ? frame <= activeEnd && move.activeFrames > 0 : frame < activeEnd)
            {
                phase = MovePointPhase.Active;
            }
            else
            {
                phase = MovePointPhase.Recovery;
            }

            PhaseSpan(move, phase, out int start, out int length);
            float at = length > 0 ? (frame - start) / (float)length : (frame == start ? 0f : frame - start);
            return new MovePoint(phase, at);
        }

        /// <summary>First frame and length of a phase under the move's current lengths.</summary>
        public static void PhaseSpan(MoveData move, MovePointPhase phase, out int start, out int length)
        {
            switch (phase)
            {
                case MovePointPhase.Active:
                    start = move.startupFrames;
                    length = move.activeFrames;
                    break;
                case MovePointPhase.Recovery:
                    start = move.ActiveEndFrame;
                    length = move.recoveryFrames;
                    break;
                default:
                    start = 0;
                    length = move.startupFrames;
                    break;
            }
        }

        public override string ToString() => $"{phase} {at:0.###}";
    }
}
