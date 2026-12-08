using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the player-stun rules, using the spec's example values: maximum stun 0.6 s,
    /// stun immunity 1.0 s.
    /// </summary>
    public sealed class PlayerStunStateTests
    {
        private const float Tolerance = 1e-4f;

        private PlayerStunState _state;
        private int _ended;

        [SetUp]
        public void SetUp()
        {
            _state = new PlayerStunState(new PlayerStunSettings(0.6f, 1.0f, 0.05f));
            _ended = 0;
            _state.Ended += () => _ended++;
        }

        [Test]
        public void StartsFreeAndNotImmune()
        {
            Assert.IsFalse(_state.IsStunned);
            Assert.IsFalse(_state.IsImmune);
        }

        [Test]
        public void AHitDuringAnArmorWindowDoesNotStun()
        {
            Assert.IsFalse(_state.TryStun(0.3f, armored: true));
            Assert.IsFalse(_state.IsStunned);

            Assert.IsTrue(_state.TryStun(0.3f), "after the window the same hit stuns");
        }

        [Test]
        public void AHitStunsForItsTime()
        {
            Assert.IsTrue(_state.TryStun(0.3f));

            Assert.IsTrue(_state.IsStunned);
            Assert.AreEqual(0.3f, _state.StunRemaining, Tolerance);
            Assert.AreEqual(0.3f, _state.LastStunSeconds, Tolerance);
        }

        [Test]
        public void AStunLongerThanTheCapIsCapped()
        {
            Assert.IsTrue(_state.TryStun(2.0f));

            Assert.AreEqual(0.6f, _state.StunRemaining, Tolerance);
        }

        [Test]
        public void TheStunEndsAfterItsTimeAndRaisesEndedOnce()
        {
            _state.TryStun(0.3f);

            _state.Tick(0.2f);
            Assert.IsTrue(_state.IsStunned);
            Assert.AreEqual(0, _ended);

            _state.Tick(0.11f);
            Assert.IsFalse(_state.IsStunned);
            Assert.AreEqual(1, _ended);

            _state.Tick(1f);
            Assert.AreEqual(1, _ended);
        }

        [Test]
        public void AHitDuringAStunNeitherExtendsNorRestartsIt()
        {
            _state.TryStun(0.3f);
            _state.Tick(0.1f);

            bool stunned = _state.TryStun(0.5f);

            Assert.IsFalse(stunned);
            Assert.AreEqual(0.2f, _state.StunRemaining, Tolerance);
            Assert.AreEqual(0.3f, _state.LastStunSeconds, Tolerance);
        }

        [Test]
        public void ImmunityStartsWhenTheStunEnds()
        {
            _state.TryStun(0.3f);
            _state.Tick(0.3f);

            Assert.IsTrue(_state.IsImmune);
            Assert.AreEqual(1.0f, _state.ImmunityRemaining, Tolerance);
        }

        [Test]
        public void AHitDuringTheImmunityDoesNotStun()
        {
            _state.TryStun(0.3f);
            _state.Tick(0.3f);
            _state.Tick(0.5f);

            Assert.IsFalse(_state.TryStun(0.3f));
            Assert.IsFalse(_state.IsStunned);
        }

        [Test]
        public void AHitAfterTheImmunityStunsAgain()
        {
            _state.TryStun(0.3f);
            _state.Tick(0.3f);
            _state.Tick(1.2f);

            Assert.IsFalse(_state.IsImmune);
            Assert.IsTrue(_state.TryStun(0.3f));
        }

        [Test]
        public void StopEndsTheStunWithNoImmunityAndRefusesLaterStuns()
        {
            _state.TryStun(0.5f);

            _state.Stop();

            Assert.IsFalse(_state.IsStunned);
            Assert.IsFalse(_state.IsImmune);
            Assert.AreEqual(0, _ended);
            Assert.IsFalse(_state.TryStun(0.3f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void ZeroNegativeAndNaNSecondsDoNotStun(float seconds)
        {
            Assert.IsFalse(_state.TryStun(seconds));
            Assert.IsFalse(_state.IsStunned);
        }

        [Test]
        public void ACapOfZeroNeverStuns()
        {
            var never = new PlayerStunState(new PlayerStunSettings(0f, 1f, 0.05f));

            Assert.IsFalse(never.TryStun(0.5f));
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        public void NonPositiveDeltaPausesBothTimers(float dt)
        {
            _state.TryStun(0.5f);
            _state.Tick(dt);
            Assert.AreEqual(0.5f, _state.StunRemaining, Tolerance);

            _state.Tick(0.5f);
            _state.Tick(dt);
            Assert.AreEqual(1.0f, _state.ImmunityRemaining, Tolerance);
        }

        [Test]
        public void ALongFrameEndsTheStunAndCountsItsLeftoverIntoTheImmunity()
        {
            _state.TryStun(0.3f);

            _state.Tick(0.5f); // 0.2 s past the end of the stun

            Assert.IsFalse(_state.IsStunned);
            Assert.AreEqual(1, _ended);
            Assert.AreEqual(0.8f, _state.ImmunityRemaining, Tolerance);
        }

        [Test]
        public void AVeryLongFrameLeavesNoImmunity()
        {
            _state.TryStun(0.3f);

            _state.Tick(5f);

            Assert.IsFalse(_state.IsStunned);
            Assert.IsFalse(_state.IsImmune);
        }

        [Test]
        public void TwoOrcsSwingingForTenSecondsNeverStunTheSamePlayerAgainWithinOneSecond()
        {
            // Assassin hits every 1.46 s for 0.3 s of stun, Destroyer every 2.9 s for 0.5 s (the 0.6 s cap is not reached).
            var hits = new List<(float time, float stun)>();
            for (float t = 0.5f; t < 10f; t += 1.46f) hits.Add((t, 0.3f));
            for (float t = 0.9f; t < 10f; t += 2.9f) hits.Add((t, 0.5f));
            hits.Sort((a, b) => a.time.CompareTo(b.time));

            var starts = new List<float>();
            var ends = new List<float>();
            float now = 0f;
            _state.Ended += () => ends.Add(now);

            const float Step = 1f / 60f;
            int next = 0;
            for (int frame = 0; frame < 600; frame++)
            {
                now = frame * Step;
                _state.Tick(Step);
                while (next < hits.Count && hits[next].time <= now)
                {
                    if (_state.TryStun(hits[next].stun))
                    {
                        starts.Add(now);
                    }

                    next++;
                }
            }

            Assert.GreaterOrEqual(starts.Count, 2, "the simulation must stun the player more than once");
            for (int i = 1; i < starts.Count; i++)
            {
                Assert.GreaterOrEqual(starts[i] - ends[i - 1], 1.0f - 0.02f, $"stun {i} started too soon after stun {i - 1} ended");
            }
        }
    }
}
