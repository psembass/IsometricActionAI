using System;

namespace Game.Combat.Moves
{
    /// <summary>
    /// Converts between authored 60 fps frames and runtime seconds. Frames are only the authoring unit:
    /// timelines still advance with the real frame delta, so timing is the same at any render rate.
    /// </summary>
    public static class FrameTime
    {
        /// <summary>Authoring frame rate. A unit definition, not a tunable.</summary>
        public const int Fps = 60;

        /// <summary>
        /// Float noise allowance, in frames. Applied when a time is rounded to or compared with a frame
        /// boundary, so 0.375 s counts as exactly frame 22.5 and a timeline sitting on a boundary is past it.
        /// </summary>
        public const double BoundaryEpsilonFrames = 1e-4;

        /// <summary>Frame N lasts N / 60 seconds.</summary>
        public static float ToSeconds(int frames)
        {
            return frames / (float)Fps;
        }

        /// <summary>Converts seconds to the nearest whole frame. Exact halves round up (0.375 s is 23).</summary>
        public static int FromSeconds(float seconds)
        {
            return (int)Math.Floor((double)seconds * Fps + 0.5 + BoundaryEpsilonFrames);
        }

        /// <summary>The fractional frame position of a time, with the boundary allowance added.</summary>
        internal static double ToFramePosition(float seconds)
        {
            return (double)seconds * Fps + BoundaryEpsilonFrames;
        }
    }
}
