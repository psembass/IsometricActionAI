namespace Game.Audio
{
    /// <summary>
    /// When the loop starts after the intro, on the DSP clock. Plain C# so it is tested without audio.
    /// </summary>
    public static class MusicSchedule
    {
        /// <summary>Exact length of a clip in seconds from its sample count; 0 for an empty or invalid clip.</summary>
        public static double IntroLengthSeconds(int samples, int frequency)
        {
            if (samples <= 0 || frequency <= 0)
            {
                return 0d;
            }

            return (double)samples / frequency;
        }

        /// <summary>DSP time at which the loop starts: the intro's start plus its exact length.</summary>
        public static double LoopStartTime(double introStart, int introSamples, int introFrequency)
        {
            return introStart + IntroLengthSeconds(introSamples, introFrequency);
        }
    }
}
