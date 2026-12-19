using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for launcher-juggle's player-combat requirement: attacks that launch, hold or slam.</summary>
    public sealed class LauncherJuggleConfigTests
    {
        [Test]
        public void TreeDefaultsLaunchHoldAndSlam()
        {
            var config = ScriptableObject.CreateInstance<ComboTreeConfig>();
            try
            {
                ComboTimings timings = config.ToTimings();
                Assert.IsNull(timings.Validate());

                AttackStepConfig strong = timings.GetStep(ComboTimings.StrongStep);
                Assert.AreEqual(2f, strong.Air.LaunchHeight);
                Assert.AreEqual(0.5f, strong.knockbackDistance);

                Assert.AreEqual(24f / 60f, timings.GetStep(ComboTimings.AirAttack1Step).Air.HoldSeconds, 1e-6f);
                Assert.AreEqual(24f / 60f, timings.GetStep(ComboTimings.AirAttack2Step).Air.HoldSeconds, 1e-6f);

                AttackStepConfig plunge = timings.GetStep(ComboTimings.PlungeStep);
                Assert.IsTrue(plunge.Air.Slam);
                float top = plunge.hit.hitboxCenter.y + plunge.hit.hitboxSize.y * 0.5f;
                float bottom = plunge.hit.hitboxCenter.y - plunge.hit.hitboxSize.y * 0.5f;
                Assert.AreEqual(3.1f, top, 1e-4f);
                Assert.AreEqual(-1.1f, bottom, 1e-4f, "the ground area is unchanged: it only grows upward");

                Assert.IsFalse(timings.GetStep(1).Air.Any, "N1 has no air effect");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void AirEffectReachesTheDamageInfo()
        {
            AttackStepConfig step = TestTimings.Attack1;
            step.launchHeight = 2f;
            step.airHoldFrames = 12;
            step.slamsAirborne = true;

            var info = new DamageInfo(10, air: step.Air);

            Assert.AreEqual(2f, info.Air.LaunchHeight);
            Assert.AreEqual(0.2f, info.Air.HoldSeconds, 1e-6f);
            Assert.IsTrue(info.Air.Slam);
        }

        [Test]
        public void NegativeLaunchHeightIsRejected()
        {
            AttackStepConfig attack1 = TestTimings.Attack1;
            attack1.launchHeight = -1f;

            string error = TestTimings.With(attack1: attack1).Validate();

            StringAssert.Contains("Attack1", error);
            StringAssert.Contains("launch height", error);
        }

        [Test]
        public void NegativeHoldIsRejected()
        {
            AttackStepConfig attack1 = TestTimings.Attack1;
            attack1.airHoldFrames = -5;

            string error = TestTimings.With(attack1: attack1).Validate();

            StringAssert.Contains("Attack1", error);
            StringAssert.Contains("air hold frames", error);
        }

        [Test]
        public void DefaultHitCarriesNoAirEffect()
        {
            Assert.IsFalse(new DamageInfo(10).Air.Any);
        }
    }
}
