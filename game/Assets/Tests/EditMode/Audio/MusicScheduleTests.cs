using Game.Audio;
using NUnit.Framework;

namespace Game.Tests.EditMode.Audio
{
    /// <summary>EditMode coverage for when the music loop starts after the intro.</summary>
    public sealed class MusicScheduleTests
    {
        [Test]
        public void LoopStartsWhenIntroEnds()
        {
            // 10 s intro at 48 kHz, started at DSP time 2.
            Assert.AreEqual(12d, MusicSchedule.LoopStartTime(2d, 480000, 48000), 1e-9);
        }

        [Test]
        public void LengthIsSampleExact()
        {
            // One sample past a whole second must not be rounded away.
            Assert.AreEqual(1d + 1d / 44100d, MusicSchedule.IntroLengthSeconds(44101, 44100), 1e-12);
        }

        [Test]
        public void NoIntroStartsLoopAtIntroStart()
        {
            Assert.AreEqual(5d, MusicSchedule.LoopStartTime(5d, 0, 48000), 1e-9);
        }

        [Test]
        public void InvalidFrequencyGivesZeroLength()
        {
            Assert.AreEqual(0d, MusicSchedule.IntroLengthSeconds(1000, 0));
        }
    }
}
