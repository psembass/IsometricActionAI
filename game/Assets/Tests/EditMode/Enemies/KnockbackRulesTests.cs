using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the knockback of player attacks: distance with resistance, direction, and the stun that covers the slide.</summary>
    public sealed class KnockbackRulesTests
    {
        [TestCase(2f, 0.3f, 1f, 40, false, 2f)]
        [TestCase(2f, 0.3f, 0.5f, 40, false, 1f)]
        [TestCase(2f, 0.3f, 0f, 40, false, 0f)]
        [TestCase(2f, 0.3f, 1f, 0, false, 0f)]
        [TestCase(2f, 0.3f, 1f, 40, true, 0f)]
        [TestCase(2f, 0f, 1f, 40, false, 0f)]
        [TestCase(0f, 0.3f, 1f, 40, false, 0f)]
        [TestCase(-1f, 0.3f, 1f, 40, false, 0f)]
        public void PushIsScaledByResistanceAndSkippedWhenLethalArmoredOrEmpty(
            float distance, float seconds, float scale, int hp, bool armored, float expected)
        {
            Assert.AreEqual(expected, KnockbackRules.DistanceFor(distance, seconds, scale, hp, armored), 1e-5f);
        }

        [Test]
        public void HeavierEnemyIsPushedLess()
        {
            float light = KnockbackRules.DistanceFor(3f, 0.3f, 1f, 50, false);
            float heavy = KnockbackRules.DistanceFor(3f, 0.3f, 0.5f, 50, false);

            Assert.Less(heavy, light);
        }

        [Test]
        public void DirectionPointsAwayFromTheAttackerOnTheGround()
        {
            Vector3 direction = KnockbackRules.Direction(new Vector3(0f, 0f, 0f), Vector3.forward, new Vector3(3f, 2f, 4f));

            Assert.AreEqual(0f, direction.y, 1e-6f);
            Assert.AreEqual(0.6f, direction.x, 1e-5f);
            Assert.AreEqual(0.8f, direction.z, 1e-5f);
        }

        [Test]
        public void OverlappingTargetIsPushedAlongTheAttackerFacing()
        {
            Vector3 direction = KnockbackRules.Direction(Vector3.one, new Vector3(0f, 0.5f, -2f), new Vector3(1f, 3f, 1f));

            Assert.AreEqual(Vector3.back, direction);
        }

        [Test]
        public void OverlapWithNoFacingFallsBackToWorldForward()
        {
            Assert.AreEqual(Vector3.forward, KnockbackRules.Direction(Vector3.zero, Vector3.up, Vector3.zero));
        }

        [TestCase(0.5f, 1f, 0.2f, 0.067f, 0.5f)]
        [TestCase(0.2f, 3f, 0.4f, 0.1f, 0.5f)]
        [TestCase(0f, 3f, 0.4f, 0f, 0.4f)]
        [TestCase(0.3f, 0f, 0.4f, 0.1f, 0.3f)]
        [TestCase(0.3f, 2f, 0f, 0.1f, 0.3f)]
        [TestCase(-1f, 0f, 0f, 0f, 0f)]
        public void StunCoversTheHitstopAndTheSlide(float stun, float push, float slide, float hitstop, float expected)
        {
            Assert.AreEqual(expected, KnockbackRules.StunSecondsWithSlide(stun, push, slide, hitstop), 1e-5f);
        }

        [Test]
        public void KnockbackScaleIsSanitized()
        {
            EnemyStunSettings settings = new EnemyStunSettings(1f, 0f, -2f).Sanitize(out string error);

            StringAssert.Contains("Knockback scale", error);
            Assert.AreEqual(0f, settings.KnockbackScale);
            Assert.AreEqual(1f, new EnemyStunSettings(1f).KnockbackScale, "full push by default");
        }

        [Test]
        public void SlideCoversTheScaledDistanceExactly()
        {
            var slide = new KnockbackSlide();
            float distance = KnockbackRules.DistanceFor(2.5f, 0.33f, 0.5f, 10, false);
            slide.Start(distance, 0.33f);

            float total = 0f;
            float[] steps = { 0.016f, 0.021f, 0.009f };
            for (int i = 0; slide.IsActive && i < 1000; i++)
            {
                total += slide.Tick(steps[i % steps.Length]);
            }

            Assert.AreEqual(1.25f, total, 1e-4f);
        }
    }
}
