using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    public sealed class HitstopClockTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void ASecondHitstopDoesNotStack()
        {
            var clock = new HitstopClock();
            clock.Begin(6 * Frame);
            clock.Begin(4 * Frame);
            Assert.AreEqual(6 * Frame, clock.Remaining, 1e-5f);

            clock.Begin(8 * Frame);
            Assert.AreEqual(8 * Frame, clock.Remaining, 1e-5f);
        }

        [Test]
        public void TimeLeftOverAfterTheHitstopPassesThrough()
        {
            var clock = new HitstopClock();
            clock.Begin(4 * Frame);

            Assert.AreEqual(0f, clock.Filter(3 * Frame));
            Assert.AreEqual(2 * Frame, clock.Filter(3 * Frame), 1e-5f);
            Assert.IsFalse(clock.IsActive);
            Assert.AreEqual(Frame, clock.Filter(Frame));
        }

        [Test]
        public void FrameSizedTicksEndExactlyOnTime()
        {
            var clock = new HitstopClock();
            clock.Begin(4 * Frame);

            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(0f, clock.Filter(Frame));
            }

            Assert.IsFalse(clock.IsActive);
        }

        [Test]
        public void APausedGameDoesNotCountDown()
        {
            var clock = new HitstopClock();
            clock.Begin(6 * Frame);
            clock.Filter(2 * Frame);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(0f, clock.Filter(0f));
            }

            Assert.AreEqual(4 * Frame, clock.Remaining, 1e-5f);
        }

        [Test]
        public void ZeroLengthDoesNothing()
        {
            var clock = new HitstopClock();
            clock.Begin(0f);

            Assert.IsFalse(clock.IsActive);
            Assert.AreEqual(Frame, clock.Filter(Frame));
        }

        [Test]
        public void TheAnimatorTimeScaleFollowsTheFilteredTime()
        {
            var clock = new HitstopClock();
            Assert.AreEqual(1f, clock.TimeScaleFor(0f, 0f));

            clock.Begin(Frame);
            Assert.AreEqual(0f, clock.TimeScaleFor(0f, 0f));
            Assert.AreEqual(0.5f, clock.TimeScaleFor(2 * Frame, clock.Filter(2 * Frame)), 1e-4f);
        }
    }
}
