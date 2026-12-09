using Game.Enemies;
using Game.Visuals;
using NUnit.Framework;

namespace Game.Tests.EditMode.Visuals
{
    /// <summary>EditMode coverage for the parry's slow-motion envelope and the enemy's knockback slide.</summary>
    public sealed class SlowMotionPulseTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void IdlePulseIsFullSpeed()
        {
            var pulse = new SlowMotionPulse();
            Assert.IsFalse(pulse.IsActive);
            Assert.AreEqual(1f, pulse.Tick(0.1f));
        }

        [Test]
        public void DelayRunsAtFullSpeedThenHoldIsSlow()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0.2f, 0.25f, 0.3f, 0.4f);
            Assert.IsTrue(pulse.IsActive);
            Assert.AreEqual(1f, pulse.Scale);
            Assert.AreEqual(1f, pulse.Tick(0.15f));
            Assert.AreEqual(0.25f, pulse.Tick(0.1f), Tolerance);
            Assert.AreEqual(0.25f, pulse.Tick(0.2f), Tolerance);
        }

        [Test]
        public void RecoveryEasesBackToOneAndEnds()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0f, 0.2f, 0.1f, 0.4f);
            pulse.Tick(0.1f);
            float half = pulse.Tick(0.2f);
            Assert.AreEqual(0.6f, half, Tolerance, "smoothstep at the middle is halfway");
            pulse.Tick(0.19f);
            Assert.IsTrue(pulse.IsActive);
            Assert.AreEqual(1f, pulse.Tick(0.02f));
            Assert.IsFalse(pulse.IsActive);
        }

        [Test]
        public void RecoveryIsMonotonic()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0f, 0.1f, 0f, 0.5f);
            float last = pulse.Scale;
            for (int i = 0; i < 40; i++)
            {
                float now = pulse.Tick(1f / 60f);
                Assert.GreaterOrEqual(now, last - Tolerance);
                last = now;
            }

            Assert.AreEqual(1f, last);
        }

        [Test]
        public void RetriggerDuringSlowSkipsTheDelay()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0.1f, 0.25f, 0.3f, 0.3f);
            pulse.Tick(0.2f);
            pulse.Trigger(0.1f, 0.25f, 0.3f, 0.3f);
            Assert.AreEqual(0.25f, pulse.Scale, Tolerance);
            Assert.AreEqual(0.25f, pulse.Tick(0.05f), Tolerance);
        }

        [Test]
        public void RetriggerDuringRecoveryNeverSpeedsUp()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0f, 0.25f, 0.1f, 0.4f);
            pulse.Tick(0.3f);
            float before = pulse.Scale;
            pulse.Trigger(0.1f, 0.5f, 0.2f, 0.2f);
            Assert.LessOrEqual(pulse.Scale, before + Tolerance);
        }

        [Test]
        public void RetriggerDuringDelayRestartsTheDelay()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0.2f, 0.25f, 0.3f, 0.3f);
            pulse.Tick(0.1f);
            pulse.Trigger(0.2f, 0.25f, 0.3f, 0.3f);
            Assert.AreEqual(1f, pulse.Tick(0.15f));
        }

        [TestCase(1f, 0.3f, 0.3f)]
        [TestCase(0.5f, 0f, 0f)]
        public void PulseThatChangesNothingDoesNotStart(float scale, float hold, float recover)
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0f, scale, hold, recover);
            Assert.IsFalse(pulse.IsActive);
        }

        [Test]
        public void BadValuesAreClamped()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(float.NaN, -1f, 0.1f, -3f);
            Assert.IsTrue(pulse.IsActive);
            Assert.AreEqual(0f, pulse.Scale);
            Assert.AreEqual(1f, pulse.Tick(0.2f));
        }

        [Test]
        public void NonPositiveTickHoldsTheScale()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0f, 0.3f, 0.1f, 0.1f);
            Assert.AreEqual(0.3f, pulse.Tick(0f), Tolerance);
            Assert.AreEqual(0.3f, pulse.Tick(-1f), Tolerance);
            Assert.IsTrue(pulse.IsActive);
        }

        [Test]
        public void StopReturnsToFullSpeed()
        {
            var pulse = new SlowMotionPulse();
            pulse.Trigger(0f, 0.3f, 1f, 1f);
            pulse.Stop();
            Assert.IsFalse(pulse.IsActive);
            Assert.AreEqual(1f, pulse.Scale);
        }

        [Test]
        public void KnockbackCoversExactlyTheDistance()
        {
            var slide = new KnockbackSlide();
            slide.Start(1.4f, 0.3f);
            float total = 0f;
            float[] frames = { 0.016f, 0.05f, 0.033f, 0.1f, 0.2f };
            foreach (float dt in frames)
            {
                total += slide.Tick(dt);
            }

            Assert.AreEqual(1.4f, total, Tolerance);
            Assert.IsFalse(slide.IsActive);
            Assert.AreEqual(0f, slide.Tick(0.1f));
        }

        [Test]
        public void KnockbackEasesOut()
        {
            var slide = new KnockbackSlide();
            slide.Start(1f, 0.3f);
            float first = slide.Tick(0.1f);
            float second = slide.Tick(0.1f);
            float third = slide.Tick(0.1f);
            Assert.Greater(first, second);
            Assert.Greater(second, third);
            Assert.AreEqual(1f, first + second + third, Tolerance);
        }

        [Test]
        public void KnockbackPausesOnNonPositiveDelta()
        {
            var slide = new KnockbackSlide();
            slide.Start(1f, 0.3f);
            Assert.AreEqual(0f, slide.Tick(0f));
            Assert.AreEqual(0f, slide.Tick(float.NaN));
            Assert.IsTrue(slide.IsActive);
        }

        [TestCase(0f, 0.3f)]
        [TestCase(1f, 0f)]
        [TestCase(-1f, 0.3f)]
        public void KnockbackWithNothingToDoDoesNotStart(float distance, float seconds)
        {
            var slide = new KnockbackSlide();
            slide.Start(distance, seconds);
            Assert.IsFalse(slide.IsActive);
            Assert.AreEqual(0f, slide.Tick(0.1f));
        }

        [Test]
        public void NewKnockbackReplacesTheOld()
        {
            var slide = new KnockbackSlide();
            slide.Start(1f, 0.2f);
            float total = slide.Tick(0.1f);
            slide.Start(2f, 0.2f);
            total = slide.Tick(0.1f) + slide.Tick(0.1f);
            Assert.AreEqual(2f, total, Tolerance);
        }
    }
}
