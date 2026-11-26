using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the flash scenarios of the enemy-hit-feedback spec.</summary>
    public sealed class HitFlashTests
    {
        private const float Tolerance = 0.0001f;

        private static HitFlash Make(float flashSeconds = 0.1f)
        {
            return new HitFlash(new HitFeedbackTimings(flashSeconds, Color.white, 0.15f, 0.05f, 30f, 0.08f));
        }

        [Test]
        public void StartsInactiveWithNoWeight()
        {
            HitFlash flash = Make();

            Assert.IsFalse(flash.IsActive);
            Assert.AreEqual(0f, flash.Weight);
        }

        [Test]
        public void FullStrengthAtTrigger()
        {
            HitFlash flash = Make();

            flash.Trigger();

            Assert.IsTrue(flash.IsActive);
            Assert.AreEqual(1f, flash.Weight, Tolerance);
        }

        [Test]
        public void HalfStrengthAtHalfTheFlashTime()
        {
            HitFlash flash = Make();
            flash.Trigger();

            flash.Tick(0.05f);

            Assert.IsTrue(flash.IsActive);
            Assert.AreEqual(0.5f, flash.Weight, Tolerance);
        }

        [Test]
        public void GoneAtTheFlashTime()
        {
            HitFlash flash = Make();
            flash.Trigger();

            flash.Tick(0.05f);
            flash.Tick(0.05f);

            Assert.IsFalse(flash.IsActive);
            Assert.AreEqual(0f, flash.Weight);
        }

        [Test]
        public void OneLongTickEndsTheFlash()
        {
            HitFlash flash = Make();
            flash.Trigger();

            flash.Tick(5f);

            Assert.IsFalse(flash.IsActive);
            Assert.AreEqual(0f, flash.Weight);
        }

        [Test]
        public void ReTriggerMidFlashRestartsAtFullStrength()
        {
            HitFlash flash = Make();
            flash.Trigger();
            flash.Tick(0.07f);

            flash.Trigger();

            Assert.AreEqual(1f, flash.Weight, Tolerance);
            flash.Tick(0.05f);
            Assert.AreEqual(0.5f, flash.Weight, Tolerance);
        }

        [Test]
        public void ReTriggerAfterTheEndFlashesAgain()
        {
            HitFlash flash = Make();
            flash.Trigger();
            flash.Tick(1f);

            flash.Trigger();

            Assert.IsTrue(flash.IsActive);
            Assert.AreEqual(1f, flash.Weight, Tolerance);
        }

        [Test]
        public void FlashTimeOfZeroNeverActivates()
        {
            HitFlash flash = Make(0f);

            flash.Trigger();

            Assert.IsFalse(flash.IsActive);
            Assert.AreEqual(0f, flash.Weight);
        }

        [Test]
        public void TickBeforeTriggerDoesNothing()
        {
            HitFlash flash = Make();

            flash.Tick(10f);

            Assert.IsFalse(flash.IsActive);
            Assert.AreEqual(0f, flash.Weight);
        }

        [Test]
        public void NegativeDeltaIsIgnored()
        {
            HitFlash flash = Make();
            flash.Trigger();

            flash.Tick(-5f);

            Assert.AreEqual(1f, flash.Weight, Tolerance);
        }
    }
}
