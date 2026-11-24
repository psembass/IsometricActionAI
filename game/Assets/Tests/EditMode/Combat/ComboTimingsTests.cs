using Game.Combat;
using NUnit.Framework;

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

        public static ComboTimings Default()
        {
            return With();
        }

        public static ComboTimings With(
            AttackStepConfig? attack1 = null,
            AttackStepConfig? attack2 = null,
            AttackStepConfig? attack3 = null,
            float buffer = 0.25f)
        {
            return new ComboTimings(
                attack1 ?? Attack1,
                attack2 ?? Attack2,
                attack3 ?? Attack3,
                buffer,
                0.05f,
                0.1f,
                0.15f);
        }
    }
}
