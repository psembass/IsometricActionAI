using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>
    /// EditMode coverage for the post-stun delay's mechanism, <see cref="EnemyAttackTimeline.RaiseCooldown"/>,
    /// using the Orc Assassin example values (wind-up 0.35, hit window 0.10, recovery 0.40, cooldown 0.60).
    /// </summary>
    public sealed class EnemyAttackTimelineRaiseCooldownTests
    {
        private EnemyAttackTimeline _timeline;

        [SetUp]
        public void SetUp()
        {
            _timeline = new EnemyAttackTimeline(new EnemyAttackSettings(
                8, 0.35f, 0.10f, 0.40f, 0.60f, new Vector3(0f, 1f, 1f), new Vector3(1.2f, 1.5f, 1.4f), 20f));
        }

        private void TickTo(EnemyAttackPhase phase)
        {
            for (int i = 0; i < 1000 && _timeline.Phase != phase; i++)
            {
                _timeline.Tick(0.01f);
            }

            Assert.AreEqual(phase, _timeline.Phase);
        }

        [Test]
        public void FromReadyItStartsACooldownOfThatLength()
        {
            _timeline.RaiseCooldown(0.5f);

            Assert.AreEqual(EnemyAttackPhase.Cooldown, _timeline.Phase);
            Assert.IsFalse(_timeline.TryBegin());

            _timeline.Tick(0.45f);
            Assert.IsFalse(_timeline.TryBegin(), "0.45 s of a 0.5 s delay has passed");

            _timeline.Tick(0.06f);
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
            Assert.IsTrue(_timeline.TryBegin());
        }

        [Test]
        public void ALongerCooldownIsNotShortened()
        {
            _timeline.TryBegin();
            TickTo(EnemyAttackPhase.Cooldown);
            _timeline.Tick(0.1f); // 0.5 s of the 0.6 s cooldown left

            _timeline.RaiseCooldown(0.3f);

            _timeline.Tick(0.45f);
            Assert.AreEqual(EnemyAttackPhase.Cooldown, _timeline.Phase);
            _timeline.Tick(0.06f);
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
        }

        [Test]
        public void AShorterCooldownIsRaised()
        {
            _timeline.TryBegin();
            TickTo(EnemyAttackPhase.Cooldown);
            _timeline.Tick(0.5f); // 0.1 s of the cooldown left

            _timeline.RaiseCooldown(0.5f);

            _timeline.Tick(0.45f);
            Assert.AreEqual(EnemyAttackPhase.Cooldown, _timeline.Phase);
            _timeline.Tick(0.06f);
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
        }

        [Test]
        public void ARaisedCooldownDoesNotChangeTheNextSwingsCooldown()
        {
            _timeline.RaiseCooldown(2f);
            _timeline.Tick(2.1f);
            _timeline.TryBegin();
            TickTo(EnemyAttackPhase.Cooldown);

            _timeline.Tick(0.61f);

            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
        }

        [TestCase(EnemyAttackPhase.WindUp)]
        [TestCase(EnemyAttackPhase.Active)]
        [TestCase(EnemyAttackPhase.Recovery)]
        public void DuringASwingItDoesNothing(EnemyAttackPhase phase)
        {
            _timeline.TryBegin();
            TickTo(phase);

            _timeline.RaiseCooldown(5f);

            Assert.AreEqual(phase, _timeline.Phase);
            TickTo(EnemyAttackPhase.Cooldown);
            _timeline.Tick(0.61f);
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase, "the cooldown after the swing is the configured one");
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void ZeroNegativeAndNaNDoNothing(float seconds)
        {
            _timeline.RaiseCooldown(seconds);

            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
            Assert.IsTrue(_timeline.TryBegin());
        }

        [Test]
        public void PausesWithTheTimeline()
        {
            _timeline.RaiseCooldown(0.5f);

            _timeline.Tick(0f);
            _timeline.Tick(-1f);

            Assert.AreEqual(EnemyAttackPhase.Cooldown, _timeline.Phase);
        }
    }
}
