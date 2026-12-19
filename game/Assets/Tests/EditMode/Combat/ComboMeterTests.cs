using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for the combo-meter rules.</summary>
    public sealed class ComboMeterTests
    {
        [Test]
        public void ThreeHitsCountThree()
        {
            var meter = new ComboMeter(3f);

            meter.AddHits(1, 0f);
            meter.AddHits(1, 1f);
            meter.AddHits(1, 2f);

            Assert.AreEqual(3, meter.Count);
        }

        [Test]
        public void OneSwingTwoEnemiesAddsTwo()
        {
            var meter = new ComboMeter(3f);
            meter.AddHits(1, 0f);

            meter.AddHits(2, 0.5f);

            Assert.AreEqual(3, meter.Count);
        }

        [Test]
        public void ZeroHitsChangeNothing()
        {
            var meter = new ComboMeter(3f);
            meter.AddHits(1, 0f);
            int changes = 0;
            meter.Changed += _ => changes++;

            meter.AddHits(0, 0.5f);

            Assert.AreEqual(1, meter.Count);
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void BreakResetsToZero()
        {
            var meter = new ComboMeter(3f);
            meter.AddHits(6, 0f);

            meter.Break();

            Assert.AreEqual(0, meter.Count);
        }

        [Test]
        public void HitJustInsideTimeoutContinues()
        {
            var meter = new ComboMeter(3f);
            meter.AddHits(4, 0f);

            meter.Tick(2.9f);
            meter.AddHits(1, 2.9f);

            Assert.AreEqual(5, meter.Count);
        }

        [Test]
        public void TimeoutReachedBreaks()
        {
            var meter = new ComboMeter(3f);
            meter.AddHits(4, 0f);

            meter.Tick(3f);

            Assert.AreEqual(0, meter.Count);
        }

        [Test]
        public void EachHitRestartsTimeout()
        {
            var meter = new ComboMeter(3f);
            meter.AddHits(1, 0f);
            meter.AddHits(1, 2f);

            meter.Tick(4f);

            Assert.AreEqual(2, meter.Count);
        }

        [Test]
        public void ShorterTimeoutBreaksSooner()
        {
            var meter = new ComboMeter(1.5f);
            meter.AddHits(1, 0f);

            meter.Tick(1.5f);

            Assert.AreEqual(0, meter.Count);
        }

        [Test]
        public void HitAfterTimeoutWithoutTickStartsNewCombo()
        {
            var meter = new ComboMeter(3f);
            meter.AddHits(4, 0f);

            meter.AddHits(1, 5f);

            Assert.AreEqual(1, meter.Count);
        }

        [Test]
        public void RulesTestedAlone()
        {
            var meter = new ComboMeter(3f);

            meter.AddHits(1, 0f);
            meter.AddHits(1, 1f);
            Assert.AreEqual(2, meter.Count);

            meter.Tick(4f);
            Assert.AreEqual(0, meter.Count);
        }

        [Test]
        public void ChangedRaisedOnlyOnChange()
        {
            var meter = new ComboMeter(3f);
            int last = -1;
            int changes = 0;
            meter.Changed += c => { last = c; changes++; };

            meter.AddHits(2, 0f);
            meter.Tick(1f);
            meter.Break();
            meter.Break();

            Assert.AreEqual(2, changes);
            Assert.AreEqual(0, last);
        }

        [Test]
        public void NonPositiveTimeoutThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ComboMeter(0f));
        }
    }
}
