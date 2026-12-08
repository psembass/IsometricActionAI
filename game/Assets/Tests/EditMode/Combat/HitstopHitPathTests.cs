using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    public sealed class HitstopHitPathTests
    {
        private const float SixFrames = 6f / 60f;

        private static DamageInfo Hit(int hitstopFrames) => new DamageInfo(10, hitstopFrames: hitstopFrames);

        [Test]
        public void AHitThatRemovesHpStartsBothSides()
        {
            var attacker = new HitstopClock();
            var target = new HitstopClock();

            HitstopHit.Apply(new Health(100), Hit(6), attacker, target);

            Assert.AreEqual(SixFrames, attacker.Remaining, 1e-5f);
            Assert.AreEqual(SixFrames, target.Remaining, 1e-5f);
        }

        [Test]
        public void AnInvulnerableTargetStartsNothing()
        {
            var attacker = new HitstopClock();
            var target = new HitstopClock();

            HitstopHit.Apply(new Health(100) { IsInvulnerable = true }, Hit(6), attacker, target);

            Assert.IsFalse(attacker.IsActive);
            Assert.IsFalse(target.IsActive);
        }

        [Test]
        public void ZeroHitstopFramesPauseNeitherSide()
        {
            var attacker = new HitstopClock();
            var target = new HitstopClock();
            var health = new Health(100);

            HitstopHit.Apply(health, Hit(0), attacker, target);

            Assert.AreEqual(90, health.CurrentHp);
            Assert.IsFalse(attacker.IsActive);
            Assert.IsFalse(target.IsActive);
        }

        [Test]
        public void ThreeTargetsStartOneAttackerHitstop()
        {
            var attacker = new HitstopClock();
            var targets = new[] { new HitstopClock(), new HitstopClock(), new HitstopClock() };

            foreach (HitstopClock target in targets)
            {
                HitstopHit.Apply(new Health(100), Hit(6), attacker, target);
            }

            Assert.AreEqual(SixFrames, attacker.Remaining, 1e-5f);
            foreach (HitstopClock target in targets)
            {
                Assert.AreEqual(SixFrames, target.Remaining, 1e-5f);
            }
        }

        [Test]
        public void MissingClocksAreAllowed()
        {
            var health = new Health(100);

            HitstopHit.Apply(health, Hit(6), null, null);

            Assert.AreEqual(90, health.CurrentHp);
        }
    }
}
