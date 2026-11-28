using System;
using Game.Combat;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.UI
{
    /// <summary>EditMode coverage for the player-hud display rules.</summary>
    public sealed class HealthBarModelTests
    {
        private static DamageResult Result(int amount, int hpLeft) =>
            new DamageResult(new DamageInfo(amount), amount, hpLeft);

        [Test]
        public void FullAtStart()
        {
            var model = new HealthBarModel(100, 100);

            Assert.AreEqual(1f, model.Fill, 1e-5f);
            Assert.AreEqual("100 / 100", model.Label);
            Assert.IsFalse(model.IsEmpty);
        }

        [Test]
        public void OneHitOf8Gives92()
        {
            var model = new HealthBarModel(100, 100);

            model.Apply(Result(8, 92));

            Assert.AreEqual(0.92f, model.Fill, 1e-5f);
            Assert.AreEqual("92 / 100", model.Label);
        }

        [Test]
        public void SeveralHitsGive59()
        {
            var model = new HealthBarModel(100, 100);

            model.Apply(Result(8, 92));
            model.Apply(Result(25, 67));
            model.Apply(Result(8, 59));

            Assert.AreEqual(0.59f, model.Fill, 1e-5f);
            Assert.AreEqual("59 / 100", model.Label);
        }

        [Test]
        public void OverkillShowsZeroNotNegative()
        {
            var model = new HealthBarModel(100, 10);

            model.Apply(new DamageResult(new DamageInfo(25), 10, 0));

            Assert.AreEqual(0f, model.Fill);
            Assert.AreEqual("0 / 100", model.Label);
            Assert.IsTrue(model.IsEmpty);
        }

        [Test]
        public void ResultAfterDeathKeepsZero()
        {
            var model = new HealthBarModel(100, 10);
            model.Apply(Result(10, 0));
            int changed = 0;
            model.Changed += () => changed++;

            model.Apply(Result(8, 0));

            Assert.AreEqual("0 / 100", model.Label);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void ChangedFiresOnlyWhenTheValueChanges()
        {
            var model = new HealthBarModel(100, 100);
            int changed = 0;
            model.Changed += () => changed++;

            model.Apply(Result(8, 92));
            model.Apply(Result(0, 92));

            Assert.AreEqual(1, changed);
        }

        [Test]
        public void MaxBelowOneThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthBarModel(0, 0));
        }

        [Test]
        public void MaxOf80ReadsEightyOfEighty()
        {
            var model = new HealthBarModel(80, 80);

            Assert.AreEqual("80 / 80", model.Label);
            Assert.AreEqual(1f, model.Fill, 1e-5f);
        }

        [Test]
        public void RulesAloneGiveFillAndLabelFor37()
        {
            var model = new HealthBarModel(100, 100);

            model.Apply(Result(63, 37));

            Assert.AreEqual(0.37f, model.Fill, 1e-5f);
            Assert.AreEqual("37 / 100", model.Label);
        }
    }
}
