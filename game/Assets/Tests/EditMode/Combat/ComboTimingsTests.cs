using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for the "Invalid configuration is rejected" requirement.</summary>
    public sealed class ComboTimingsTests
    {
        [Test]
        public void DefaultTimingsAreValid()
        {
            Assert.IsNull(TestTimings.Default().Validate());
        }

        [Test]
        public void WindowEndingAfterItsAttackAndRecoveryIsRejected()
        {
            var attack2 = TestTimings.Attack2;
            attack2.chainWindowEnd = 1.6f; // attack 0.542 + recovery 0.958 = 1.5

            string error = TestTimings.With(attack2: attack2).Validate();

            StringAssert.Contains("Attack2", error);
            StringAssert.Contains("chain window end", error);
        }

        [Test]
        public void WindowReachingIntoRecoveryIsValid()
        {
            var attack2 = TestTimings.Attack2;
            attack2.chainWindowEnd = 1.2f;

            Assert.IsNull(TestTimings.With(attack2: attack2).Validate());
        }

        [Test]
        public void WindowEndingExactlyAtRecoveryEndIsValid()
        {
            var attack2 = TestTimings.Attack2;
            attack2.chainWindowEnd = attack2.duration + attack2.recoveryDuration;

            Assert.IsNull(TestTimings.With(attack2: attack2).Validate());
        }

        [Test]
        public void WindowStartAfterEndIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.chainWindowStart = 0.3f;
            attack1.chainWindowEnd = 0.2f;

            string error = TestTimings.With(attack1: attack1).Validate();

            StringAssert.Contains("Attack1", error);
            StringAssert.Contains("chain window start", error);
        }

        [Test]
        public void NegativeWindowStartIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.chainWindowStart = -0.1f;

            StringAssert.Contains("chain window start", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void ZeroDurationIsRejected()
        {
            var attack3 = TestTimings.Attack3;
            attack3.duration = 0f;

            string error = TestTimings.With(attack3: attack3).Validate();

            StringAssert.Contains("Attack3 duration", error);
        }

        [Test]
        public void ZeroRecoveryDurationIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.recoveryDuration = 0f;

            StringAssert.Contains("Attack1 recovery duration", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void NegativeBufferIsRejected()
        {
            string error = TestTimings.With(buffer: -0.01f).Validate();

            StringAssert.Contains("Input buffer", error);
        }

        [Test]
        public void NegativeLungeDistanceIsRejected()
        {
            var attack2 = TestTimings.Attack2;
            attack2.lungeDistance = -0.1f;

            StringAssert.Contains("Attack2 lunge distance", TestTimings.With(attack2: attack2).Validate());
        }

        [Test]
        public void LungeLongerThanAttackIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.lungeDuration = attack1.duration + 0.1f;

            string error = TestTimings.With(attack1: attack1).Validate();

            StringAssert.Contains("Attack1 lunge duration", error);
        }

        [Test]
        public void LungeDistanceWithoutDurationIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.lungeDuration = 0f;

            StringAssert.Contains("Attack1 lunge duration", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void ZeroLungeIsValid()
        {
            var attack1 = TestTimings.Attack1;
            attack1.lungeDistance = 0f;
            attack1.lungeDuration = 0f;

            Assert.IsNull(TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void Attack3WindowIsNotChecked()
        {
            var attack3 = TestTimings.Attack3;
            attack3.chainWindowStart = 5f;
            attack3.chainWindowEnd = -1f;

            Assert.IsNull(TestTimings.With(attack3: attack3).Validate());
        }

        // ---- hit values ----

        private static AttackStepConfig WithHit(AttackStepConfig step, AttackHitConfig hit)
        {
            step.hit = hit;
            return step;
        }

        private static AttackHitConfig ValidHit()
        {
            return new AttackHitConfig(0.10f, 0.20f, 10, new Vector3(0f, 1f, 1f), new Vector3(1.6f, 1.2f, 1.4f));
        }

        [Test]
        public void ValidHitIsAccepted()
        {
            Assert.IsNull(TestTimings.With(attack1: WithHit(TestTimings.Attack1, ValidHit())).Validate());
        }

        [Test]
        public void NegativeHitWindowStartIsRejected()
        {
            var hit = ValidHit();
            hit.hitWindowStart = -0.1f;

            string error = TestTimings.With(attack1: WithHit(TestTimings.Attack1, hit)).Validate();

            StringAssert.Contains("attack1.hit.hitWindowStart", error);
        }

        [Test]
        public void HitWindowStartAfterEndIsRejected()
        {
            var hit = ValidHit();
            hit.hitWindowStart = 0.3f;

            string error = TestTimings.With(attack2: WithHit(TestTimings.Attack2, hit)).Validate();

            StringAssert.Contains("attack2.hit.hitWindowStart", error);
        }

        [Test]
        public void HitWindowEndPastAttackDurationIsRejected()
        {
            var hit = ValidHit();
            hit.hitWindowEnd = 0.5f; // Attack1 lasts 0.417

            string error = TestTimings.With(attack1: WithHit(TestTimings.Attack1, hit)).Validate();

            StringAssert.Contains("attack1.hit.hitWindowEnd", error);
        }

        [Test]
        public void HitWindowEndingExactlyAtDurationIsValid()
        {
            var hit = ValidHit();
            hit.hitWindowEnd = TestTimings.Attack1.duration;

            Assert.IsNull(TestTimings.With(attack1: WithHit(TestTimings.Attack1, hit)).Validate());
        }

        [Test]
        public void ActiveHitWithZeroDamageIsRejected()
        {
            var hit = new AttackHitConfig(0.12f, 0.25f, 0, new Vector3(0f, 1f, 1f), Vector3.one);

            string error = TestTimings.With(attack2: WithHit(TestTimings.Attack2, hit)).Validate();

            StringAssert.Contains("attack2.hit.damage", error);
        }

        [Test]
        public void ActiveHitWithFlatHitboxIsRejected()
        {
            var hit = ValidHit();
            hit.hitboxSize = new Vector3(1f, 0f, 1f);

            string error = TestTimings.With(attack3: WithHit(TestTimings.Attack3, hit)).Validate();

            StringAssert.Contains("attack3.hit.hitboxSize", error);
        }

        [Test]
        public void NegativeDamageIsRejectedEvenWithEmptyWindow()
        {
            var hit = new AttackHitConfig(0.1f, 0.1f, -5, Vector3.zero, Vector3.zero);

            string error = TestTimings.With(attack1: WithHit(TestTimings.Attack1, hit)).Validate();

            StringAssert.Contains("attack1.hit.damage", error);
        }

        [Test]
        public void EmptyHitWindowWithZeroDamageIsValid()
        {
            var hit = new AttackHitConfig(0.10f, 0.10f, 0, Vector3.zero, Vector3.zero);

            Assert.IsNull(TestTimings.With(attack1: WithHit(TestTimings.Attack1, hit)).Validate());
        }

        // ---- stun ----

        [Test]
        public void NegativeStunIsRejectedByName()
        {
            var attack3 = TestTimings.Attack3;
            attack3.stunSeconds = -0.1f;
            StringAssert.Contains("Attack3 stun seconds", TestTimings.With(attack3: attack3).Validate());

            var dash = TestTimings.DashAttack;
            dash.stunSeconds = -0.1f;
            StringAssert.Contains("DashAttack stun seconds", TestTimings.With(dashAttack: dash).Validate());
        }

        [Test]
        public void NaNStunIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.stunSeconds = float.NaN;

            StringAssert.Contains("Attack1 stun seconds", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void ZeroAndPositiveStunAreAccepted()
        {
            var attack1 = TestTimings.Attack1;
            attack1.stunSeconds = 0f;
            Assert.IsNull(TestTimings.With(attack1: attack1).Validate());

            attack1.stunSeconds = 0.3f;
            Assert.IsNull(TestTimings.With(attack1: attack1).Validate());
        }

        // ---- dash attack ----

        [Test]
        public void DashAttackHitWindowEndingPastItsDurationIsRejectedByName()
        {
            var dash = TestTimings.DashAttack;
            var hit = dash.hit;
            hit.hitWindowEnd = 0.6f; // lasts 0.3
            dash.hit = hit;

            string error = TestTimings.With(dashAttack: dash).Validate();

            StringAssert.Contains("dashattack.hit.hitWindowEnd", error);
        }

        [Test]
        public void DashAttackWithAZeroToZeroChainWindowIsAccepted()
        {
            var dash = TestTimings.DashAttack;
            dash.chainWindowStart = 0f;
            dash.chainWindowEnd = 0f;

            Assert.IsNull(TestTimings.With(dashAttack: dash).Validate());
        }

        [Test]
        public void DashAttackChainWindowIsNotChecked()
        {
            var dash = TestTimings.DashAttack;
            dash.chainWindowStart = 9f;
            dash.chainWindowEnd = -1f;

            Assert.IsNull(TestTimings.With(dashAttack: dash).Validate());
        }

        [Test]
        public void DashAttackIsCheckedByTheOtherRules()
        {
            var dash = TestTimings.DashAttack;
            dash.duration = 0f;
            StringAssert.Contains("DashAttack duration", TestTimings.With(dashAttack: dash).Validate());

            dash = TestTimings.DashAttack;
            dash.recoveryDuration = 0f;
            StringAssert.Contains("DashAttack recovery duration", TestTimings.With(dashAttack: dash).Validate());

            dash = TestTimings.DashAttack;
            dash.lungeDuration = dash.duration + 0.1f;
            StringAssert.Contains("DashAttack lunge duration", TestTimings.With(dashAttack: dash).Validate());
        }

        [Test]
        public void StepFourIsTheDashAttackAndStepFiveIsOutOfRange()
        {
            ComboTimings timings = TestTimings.Default();

            Assert.AreEqual(ComboTimings.DashAttackStep, 4);
            Assert.AreEqual(timings.DashAttack.duration, timings.GetStep(4).duration);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => timings.GetStep(5));
            Assert.AreEqual(3, ComboTimings.StepCount, "the chain still has three attacks");
        }

        [Test]
        public void DefaultDashAttackMatchesTheDesign()
        {
            AttackStepConfig dash = ComboTimings.DefaultDashAttack;

            Assert.AreEqual(0.3f, dash.duration);
            Assert.AreEqual(0.8f, dash.recoveryDuration);
            Assert.AreEqual(1.5f, dash.lungeDistance);
            Assert.AreEqual(0.2f, dash.lungeDuration);
            Assert.AreEqual(0.15f, dash.hit.hitWindowStart);
            Assert.AreEqual(0.30f, dash.hit.hitWindowEnd);
            Assert.AreEqual(20, dash.hit.damage);
        }

        [Test]
        public void NaNIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.duration = float.NaN;

            Assert.IsNotNull(TestTimings.With(attack1: attack1).Validate());
        }
    }

    /// <summary>The spec's example configuration, shared by the combo tests.</summary>
    internal static class TestTimings
    {
        public static readonly AttackStepConfig Attack1 = new AttackStepConfig(0.417f, 0.20f, 0.80f, 0.917f, 0.3f, 0.10f);
        public static readonly AttackStepConfig Attack2 = new AttackStepConfig(0.542f, 0.25f, 0.90f, 0.958f, 0.3f, 0.10f);
        public static readonly AttackStepConfig Attack3 = new AttackStepConfig(0.75f, 0f, 0f, 0.917f, 0.5f, 0.15f);

        public static AttackStepConfig DashAttack => ComboTimings.DefaultDashAttack;

        public static ComboTimings Default()
        {
            return With();
        }

        public static ComboTimings With(
            AttackStepConfig? attack1 = null,
            AttackStepConfig? attack2 = null,
            AttackStepConfig? attack3 = null,
            float buffer = 0.25f,
            AttackStepConfig? dashAttack = null)
        {
            return new ComboTimings(
                attack1 ?? Attack1,
                attack2 ?? Attack2,
                attack3 ?? Attack3,
                buffer,
                0.05f,
                0.1f,
                0.15f,
                dashAttack);
        }
    }
}
