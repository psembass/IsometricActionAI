using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the enemy-stun timer rules: extension, pause, end and stop.</summary>
    public sealed class EnemyStunTimerTests
    {
        private EnemyStunTimer _timer;
        private int _ended;

        [SetUp]
        public void SetUp()
        {
            _timer = new EnemyStunTimer();
            _ended = 0;
            _timer.Ended += () => _ended++;
        }

        [Test]
        public void StartsNotStunned()
        {
            Assert.IsFalse(_timer.IsStunned);
            Assert.AreEqual(0f, _timer.Remaining);
        }

        [Test]
        public void SingleStunRunsOutAndEndsOnce()
        {
            _timer.Apply(0.3f);
            Assert.IsTrue(_timer.IsStunned);

            _timer.Tick(0.2f);
            Assert.IsTrue(_timer.IsStunned);
            Assert.AreEqual(0.1f, _timer.Remaining, 1e-5f);
            Assert.AreEqual(0, _ended);

            _timer.Tick(0.11f); // a hair over the remaining 0.1, so float rounding cannot leave a sliver
            Assert.IsFalse(_timer.IsStunned);
            Assert.AreEqual(1, _ended);

            _timer.Tick(1f);
            Assert.AreEqual(1, _ended);
        }

        [Test]
        public void LongerHitExtendsTheStun()
        {
            _timer.Apply(0.3f);
            _timer.Tick(0.2f);

            _timer.Apply(0.3f);

            Assert.AreEqual(0.3f, _timer.Remaining, 1e-5f);
        }

        [Test]
        public void ShorterHitDoesNotShortenTheStun()
        {
            _timer.Apply(0.6f);
            _timer.Tick(0.1f);

            _timer.Apply(0.3f);

            Assert.AreEqual(0.5f, _timer.Remaining, 1e-5f);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void ZeroNegativeAndNaNDoNotStun(float seconds)
        {
            _timer.Apply(seconds);

            Assert.IsFalse(_timer.IsStunned);
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        public void NonPositiveDeltaPausesTheStun(float dt)
        {
            _timer.Apply(0.3f);

            _timer.Tick(dt);

            Assert.AreEqual(0.3f, _timer.Remaining, 1e-5f);
            Assert.AreEqual(0, _ended);
        }

        [Test]
        public void LongFrameEndsTheStunOnce()
        {
            _timer.Apply(0.3f);

            _timer.Tick(5f);

            Assert.IsFalse(_timer.IsStunned);
            Assert.AreEqual(0f, _timer.Remaining);
            Assert.AreEqual(1, _ended);
        }

        [Test]
        public void StopEndsTheStunWithoutAnEvent()
        {
            _timer.Apply(0.3f);

            _timer.Stop();
            _timer.Tick(1f);

            Assert.IsFalse(_timer.IsStunned);
            Assert.AreEqual(0, _ended);
        }

        [Test]
        public void CanBeStunnedAgainAfterItEnds()
        {
            _timer.Apply(0.3f);
            _timer.Tick(0.3f);

            _timer.Apply(0.3f);

            Assert.IsTrue(_timer.IsStunned);
            Assert.AreEqual(0.3f, _timer.Remaining, 1e-5f);
        }
    }
}
