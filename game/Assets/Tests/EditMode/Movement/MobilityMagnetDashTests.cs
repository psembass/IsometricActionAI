using Game.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>EditMode coverage for a dash the magnet aims and shortens: same speed and timeline, stops early, carries the rest into a dash attack.</summary>
    public sealed class MobilityMagnetDashTests
    {
        // 4 m in 0.3 s: 13.33 m/s.
        private static MobilityStateMachine Create() => new MobilityStateMachine(new MobilityTimings());

        private static Vector3 Run(MobilityStateMachine machine, float seconds)
        {
            float[] steps = { 0.013f, 0.021f, 0.007f, 0.016f, 0.005f };
            Vector3 total = Vector3.zero;
            float left = seconds;
            for (int i = 0; left > 1e-7f; i++)
            {
                float dt = Mathf.Min(steps[i % steps.Length], left);
                machine.Tick(dt, true, 0f);
                total += machine.DashDisplacementThisTick;
                left -= dt;
            }

            return total;
        }

        [Test]
        public void ShortenedDashCoversItsDistanceAlongTheGivenDirection()
        {
            var machine = Create();
            Assert.IsTrue(machine.TryDash(new Vector3(3f, 0f, 4f), 2f, 37f));

            Vector3 total = Run(machine, 0.3f);

            Assert.AreEqual(2f, total.magnitude, 1e-4f);
            Assert.AreEqual(0.6f, total.normalized.x, 1e-4f);
            Assert.AreEqual(DashKind.Forward, machine.DashKind);
            Assert.AreEqual(MobilityPhase.DashRecovery, machine.Phase, "the timeline is unchanged");
        }

        [Test]
        public void ShortenedDashMovesAtTheNormalSpeedThenHolds()
        {
            var machine = Create();
            machine.TryDash(Vector3.forward, 2f, 0f);

            Vector3 early = Run(machine, 0.075f);
            Vector3 rest = Run(machine, 0.2f);

            Assert.AreEqual(1f, early.magnitude, 1e-3f, "13.33 m/s for 0.075 s");
            Assert.AreEqual(1f, rest.magnitude, 1e-3f, "only the 1 m left, then nothing");
            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);
        }

        [Test]
        public void DistanceIsClampedToTheDashDistance()
        {
            var machine = Create();
            machine.TryDash(Vector3.forward, 9f, 0f);

            Assert.AreEqual(4f, machine.DashTotalDistance);
            Assert.AreEqual(4f, Run(machine, 0.3f).magnitude, 1e-3f);
        }

        [Test]
        public void ZeroDistanceDashStaysInPlace()
        {
            var machine = Create();
            machine.TryDash(Vector3.forward, 0f, 0f);

            Assert.AreEqual(Vector3.zero, Run(machine, 0.3f));
        }

        [Test]
        public void DashAttackCarriesWhatTheShortenedDashHadLeft()
        {
            var machine = Create();
            machine.TryDash(Vector3.forward, 2f, 0f);
            Vector3 before = Run(machine, 0.075f);

            Assert.IsTrue(machine.EndForDashAttack());

            Assert.AreEqual(2f, before.magnitude + machine.DashRemainingDistance, 1e-3f);
            Assert.AreEqual(0.075f, machine.DashRemainingSeconds, 1e-3f, "the time the last metre takes at dash speed");
        }

        [Test]
        public void DashAttackAfterAShortenedDashStoppedCarriesNothing()
        {
            var machine = Create();
            machine.TryDash(Vector3.forward, 1f, 0f);
            Run(machine, 0.2f);

            machine.EndForDashAttack();

            Assert.AreEqual(0f, machine.DashRemainingDistance, 1e-5f);
            Assert.AreEqual(0f, machine.DashRemainingSeconds, 1e-5f);
        }

        [Test]
        public void ZeroDirectionFallsBackToTheBackDodge()
        {
            var machine = Create();
            machine.TryDash(Vector3.zero, 2f, 0f);

            Assert.AreEqual(DashKind.Back, machine.DashKind);
            Assert.AreEqual(4f, Run(machine, 0.3f).magnitude, 1e-3f);
        }

        [Test]
        public void CooldownStillBlocksAMagnetDash()
        {
            var machine = Create();
            machine.TryDash(Vector3.forward, 2f, 0f);
            Run(machine, 0.3f);

            Assert.IsFalse(machine.TryDash(Vector3.forward, 2f, 0f));
        }
    }
}
