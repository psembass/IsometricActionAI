using Game.Combat.Moves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat.Moves
{
    /// <summary>EditMode coverage for the "Moves are authored in 60 fps frames" requirement.</summary>
    public sealed class FrameTimeTests
    {
        [Test]
        public void EighteenFramesAreThreeTenthsOfASecond()
        {
            Assert.AreEqual(0.3f, FrameTime.ToSeconds(18), 1e-6f);
        }

        [Test]
        public void ZeroFramesAreZeroSeconds()
        {
            Assert.AreEqual(0f, FrameTime.ToSeconds(0));
        }

        [Test]
        public void ExactHalfFrameRoundsUp()
        {
            Assert.AreEqual(23, FrameTime.FromSeconds(0.375f)); // 22.5 frames
        }

        [Test]
        public void NearestFrameIsChosen()
        {
            Assert.AreEqual(29, FrameTime.FromSeconds(0.48f));  // 28.8
            Assert.AreEqual(14, FrameTime.FromSeconds(0.23f));  // 13.8
            Assert.AreEqual(20, FrameTime.FromSeconds(0.3416f)); // 20.496, just under the half
        }

        [Test]
        public void WholeFramesRoundTrip()
        {
            for (int frame = 0; frame <= 200; frame++)
            {
                Assert.AreEqual(frame, FrameTime.FromSeconds(FrameTime.ToSeconds(frame)), $"frame {frame}");
            }
        }

        [TestCase(0.23f, 14)]
        [TestCase(0.24f, 14)]
        [TestCase(0.655f, 39)]
        [TestCase(0.57f, 34)]
        [TestCase(0.85f, 51)]
        [TestCase(2.38f, 143)]
        public void RecordedLegacyValuesMigrateToTheDesignTable(float seconds, int frames)
        {
            Assert.AreEqual(frames, FrameTime.FromSeconds(seconds));
        }
    }
}
