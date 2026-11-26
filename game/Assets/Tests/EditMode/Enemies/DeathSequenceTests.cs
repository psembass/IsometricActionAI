using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the death timeline scenarios of the enemy-death spec.</summary>
    public sealed class DeathSequenceTests
    {
        private const float Tolerance = 0.0001f;

        private static DeathSequence Make(float linger = 2.5f, float sink = 1f, float distance = 0.6f)
        {
            return new DeathSequence(new DeathTimings(linger, sink, distance));
        }

        [Test]
        public void StartsAliveWithNoOffset()
        {
            DeathSequence sequence = Make();

            Assert.AreEqual(DeathPhase.Alive, sequence.Phase);
            Assert.AreEqual(0f, sequence.SinkOffset);
        }

        [Test]
        public void DefaultTimelineStaysStillThenSinksThenFinishes()
        {
            DeathSequence sequence = Make();
            sequence.Begin();

            sequence.Tick(2.5f);
            Assert.AreEqual(DeathPhase.Sinking, sequence.Phase);
            Assert.AreEqual(0f, sequence.SinkOffset, Tolerance);

            sequence.Tick(0.5f);
            Assert.AreEqual(0.3f, sequence.SinkOffset, Tolerance);

            sequence.Tick(0.5f);
            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
            Assert.AreEqual(0.6f, sequence.SinkOffset, Tolerance);
        }

        [Test]
        public void StaysInPlaceDuringTheLinger()
        {
            DeathSequence sequence = Make();
            sequence.Begin();

            sequence.Tick(2.4f);

            Assert.AreEqual(DeathPhase.Lingering, sequence.Phase);
            Assert.AreEqual(0f, sequence.SinkOffset);
        }

        [Test]
        public void SinkDistanceZeroFinishesAfterTheLingerWithNoOffset()
        {
            DeathSequence sequence = Make(distance: 0f);
            sequence.Begin();

            sequence.Tick(2.4f);
            Assert.AreEqual(DeathPhase.Lingering, sequence.Phase);

            sequence.Tick(0.1f);
            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
            Assert.AreEqual(0f, sequence.SinkOffset);
        }

        [Test]
        public void SinkTimeZeroFinishesAfterTheLingerWithNoOffset()
        {
            DeathSequence sequence = Make(sink: 0f);
            sequence.Begin();

            sequence.Tick(2.5f);

            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
            Assert.AreEqual(0f, sequence.SinkOffset);
        }

        [Test]
        public void AllZeroTimingsFinishInsideBegin()
        {
            DeathSequence sequence = Make(0f, 0f, 0f);
            int finished = 0;
            sequence.Finished += () => finished++;

            sequence.Begin();

            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void OneLongTickCrossesEveryPhase()
        {
            DeathSequence sequence = Make();
            int finished = 0;
            sequence.Finished += () => finished++;
            sequence.Begin();

            sequence.Tick(100f);

            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
            Assert.AreEqual(0.6f, sequence.SinkOffset, Tolerance);
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void OvershootCarriesIntoTheSink()
        {
            DeathSequence sequence = Make();
            sequence.Begin();

            sequence.Tick(3.0f);

            Assert.AreEqual(DeathPhase.Sinking, sequence.Phase);
            Assert.AreEqual(0.3f, sequence.SinkOffset, Tolerance);
        }

        [Test]
        public void SmallFramesGiveTheSameResultAsOneBigFrame()
        {
            DeathSequence sequence = Make();
            sequence.Begin();

            // 3.5 s of 0.01 s frames; float sums land a hair under 3.5, so one extra frame is allowed.
            for (int i = 0; i < 351; i++)
            {
                sequence.Tick(0.01f);
            }

            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
            Assert.AreEqual(0.6f, sequence.SinkOffset, Tolerance);
        }

        [Test]
        public void BeginTwiceKeepsTheSchedule()
        {
            DeathSequence sequence = Make();
            sequence.Begin();
            sequence.Tick(2.0f);

            sequence.Begin();
            sequence.Tick(0.5f);

            Assert.AreEqual(DeathPhase.Sinking, sequence.Phase);
            sequence.Tick(1.0f);
            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
        }

        [Test]
        public void TickBeforeBeginDoesNothing()
        {
            DeathSequence sequence = Make();

            sequence.Tick(10f);

            Assert.AreEqual(DeathPhase.Alive, sequence.Phase);
            Assert.AreEqual(0f, sequence.SinkOffset);
        }

        [Test]
        public void TickAfterDoneDoesNothing()
        {
            DeathSequence sequence = Make();
            int finished = 0;
            sequence.Finished += () => finished++;
            sequence.Begin();
            sequence.Tick(10f);

            sequence.Tick(10f);
            sequence.Begin();

            Assert.AreEqual(DeathPhase.Done, sequence.Phase);
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void FinishedIsRaisedExactlyOnce()
        {
            DeathSequence sequence = Make();
            int finished = 0;
            sequence.Finished += () => finished++;
            sequence.Begin();

            for (int i = 0; i < 20; i++)
            {
                sequence.Tick(1f);
            }

            Assert.AreEqual(1, finished);
        }

        [Test]
        public void NegativeDeltaIsIgnored()
        {
            DeathSequence sequence = Make();
            sequence.Begin();
            sequence.Tick(1f);

            sequence.Tick(-5f);
            sequence.Tick(1.5f);

            Assert.AreEqual(DeathPhase.Sinking, sequence.Phase);
        }
    }
}
