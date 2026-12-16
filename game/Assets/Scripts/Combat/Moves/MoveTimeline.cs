namespace Game.Combat.Moves
{
    /// <summary>
    /// Stateless queries over a <see cref="MoveData"/> and the seconds elapsed since the move started.
    /// Frame N is N / 60 s. Phases and windows are open from their start frame until their end frame
    /// (exclusive), so a time exactly on a boundary already belongs to the later phase.
    /// </summary>
    public static class MoveTimeline
    {
        /// <summary>Total length of the move, in seconds.</summary>
        public static float TotalSeconds(MoveData move) => FrameTime.ToSeconds(move.TotalFrames);

        /// <summary>Seconds at which the active phase starts (end of startup).</summary>
        public static float ActiveStartSeconds(MoveData move) => FrameTime.ToSeconds(move.ActiveStartFrame);

        /// <summary>Seconds at which the recovery phase starts (end of active).</summary>
        public static float RecoveryStartSeconds(MoveData move) => FrameTime.ToSeconds(move.ActiveEndFrame);

        /// <summary>The phase current at <paramref name="elapsedSeconds"/>, or <see cref="MovePhase.None"/> outside the move.</summary>
        public static MovePhase PhaseAt(MoveData move, float elapsedSeconds)
        {
            double frame = FrameTime.ToFramePosition(elapsedSeconds);
            if (frame < 0.0 || frame >= move.TotalFrames)
            {
                return MovePhase.None;
            }

            if (frame < move.ActiveStartFrame)
            {
                return MovePhase.Startup;
            }

            return frame < move.ActiveEndFrame ? MovePhase.Active : MovePhase.Recovery;
        }

        /// <summary>
        /// True when <paramref name="phase"/> was current at some point during an update from
        /// <paramref name="fromSeconds"/> to <paramref name="toSeconds"/>, even if the update stepped over it.
        /// A phase of 0 frames is never current.
        /// </summary>
        public static bool WasPhaseCurrent(MoveData move, MovePhase phase, float fromSeconds, float toSeconds)
        {
            if (!TryGetPhaseFrames(move, phase, out int start, out int end) || start >= end)
            {
                return false;
            }

            double from = FrameTime.ToFramePosition(fromSeconds);
            double to = FrameTime.ToFramePosition(toSeconds);
            return start <= to && end > from;
        }

        /// <summary>True when a window of <paramref name="type"/> is open at <paramref name="elapsedSeconds"/>.</summary>
        public static bool IsWindowOpen(MoveData move, MoveWindowType type, float elapsedSeconds)
        {
            if (move.windows == null)
            {
                return false;
            }

            double frame = FrameTime.ToFramePosition(elapsedSeconds);
            for (int i = 0; i < move.windows.Count; i++)
            {
                MoveWindow window = move.windows[i];
                if (window.type != type)
                {
                    continue;
                }

                MoveWindowFrames frames = WindowFrames(move, window);
                if (frame >= frames.startFrame && frame < frames.endFrame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Finds the window of <paramref name="type"/> that starts first. Returns false when the move has none.</summary>
        public static bool TryGetFirstWindow(MoveData move, MoveWindowType type, out MoveWindowFrames first)
        {
            first = default;
            bool found = false;
            if (move.windows == null)
            {
                return false;
            }

            for (int i = 0; i < move.windows.Count; i++)
            {
                if (move.windows[i].type != type)
                {
                    continue;
                }

                MoveWindowFrames window = WindowFrames(move, move.windows[i]);
                if (!found || window.startFrame < first.startFrame)
                {
                    first = window;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>The window's points resolved to frames under the move's current phase lengths.</summary>
        public static MoveWindowFrames WindowFrames(MoveData move, MoveWindow window)
        {
            return new MoveWindowFrames(window.type, window.start.Resolve(move), window.end.Resolve(move));
        }

        /// <summary>Start and end of a window in seconds from the move's start.</summary>
        public static (float start, float end) WindowSeconds(MoveWindowFrames window)
        {
            return (FrameTime.ToSeconds(window.startFrame), FrameTime.ToSeconds(window.endFrame));
        }

        private static bool TryGetPhaseFrames(MoveData move, MovePhase phase, out int start, out int end)
        {
            switch (phase)
            {
                case MovePhase.Startup:
                    start = 0;
                    end = move.startupFrames;
                    return true;
                case MovePhase.Active:
                    start = move.ActiveStartFrame;
                    end = move.ActiveEndFrame;
                    return true;
                case MovePhase.Recovery:
                    start = move.ActiveEndFrame;
                    end = move.TotalFrames;
                    return true;
                default:
                    start = 0;
                    end = 0;
                    return false;
            }
        }
    }
}
