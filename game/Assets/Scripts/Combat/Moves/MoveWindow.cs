using System;

namespace Game.Combat.Moves
{
    /// <summary>A typed window on a move: open from <see cref="startFrame"/> until <see cref="endFrame"/> (exclusive), measured from the move's start.</summary>
    [Serializable]
    public struct MoveWindow
    {
        public MoveWindowType type;
        public int startFrame;
        public int endFrame;

        public MoveWindow(MoveWindowType type, int startFrame, int endFrame)
        {
            this.type = type;
            this.startFrame = startFrame;
            this.endFrame = endFrame;
        }
    }
}
