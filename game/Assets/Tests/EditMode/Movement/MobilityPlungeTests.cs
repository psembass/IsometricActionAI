using Game.Movement;
using NUnit.Framework;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>The plunge: an attack press in the air hangs, dives, and reports its landing once.</summary>
    public sealed class MobilityPlungeTests
    {
        private const float Hang = 0.12f;
        private const float Speed = 20f;
        private const float Dt = 1f / 60f;

        private static MobilityStateMachine Airborne()
        {
            var machine = new MobilityStateMachine(new MobilityTimings(plungeHang: Hang, plungeSpeed: Speed));
            Assert.IsTrue(machine.TryJump(grounded: true));
            machine.Tick(Dt, grounded: false, verticalVelocity: 5f);
            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);
            return machine;
        }

        [Test]
        public void CannotPlungeOnTheGround()
        {
            var machine = new MobilityStateMachine(new MobilityTimings());
            Assert.IsFalse(machine.TryPlunge());
            Assert.IsNull(machine.PlungeVerticalVelocity);
        }

        [Test]
        public void HangsThenDives()
        {
            MobilityStateMachine machine = Airborne();
            Assert.IsTrue(machine.TryPlunge());
            Assert.AreEqual(MobilityPhase.Plunge, machine.Phase);
            Assert.AreEqual(0f, machine.PlungeVerticalVelocity);

            machine.Tick(Hang + Dt, grounded: false, verticalVelocity: 0f);
            Assert.AreEqual(-Speed, machine.PlungeVerticalVelocity);
        }

        [Test]
        public void PlungeFromFallingWorksToo()
        {
            MobilityStateMachine machine = Airborne();
            machine.Tick(Dt, grounded: false, verticalVelocity: -1f);
            Assert.AreEqual(MobilityPhase.Falling, machine.Phase);
            Assert.IsTrue(machine.TryPlunge());
        }

        [Test]
        public void LandingAfterTheHangEndsThePlungeOnce()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryPlunge();
            machine.Tick(Hang + Dt, grounded: false, verticalVelocity: 0f);

            machine.Tick(Dt, grounded: true, verticalVelocity: -Speed);
            Assert.IsTrue(machine.PlungeLandedThisTick);
            Assert.AreEqual(MobilityPhase.None, machine.Phase, "the slam is the combo's; no landing phase");

            machine.Tick(Dt, grounded: true, verticalVelocity: 0f);
            Assert.IsFalse(machine.PlungeLandedThisTick);
        }

        [Test]
        public void GroundedDuringTheHangDoesNotLandYet()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryPlunge();
            machine.Tick(Hang * 0.5f, grounded: true, verticalVelocity: 0f);
            Assert.AreEqual(MobilityPhase.Plunge, machine.Phase);
            Assert.IsFalse(machine.PlungeLandedThisTick);
        }

        [Test]
        public void NoDashOrJumpDuringAPlunge()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryPlunge();
            Assert.IsFalse(machine.CanDash);
            Assert.IsFalse(machine.CanJump(grounded: true));
            Assert.IsFalse(machine.TryPlunge(), "a plunge does not restart itself");
        }

        [Test]
        public void StopEndsAPlungeWithoutALanding()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryPlunge();
            machine.Stop();
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
            Assert.IsFalse(machine.PlungeLandedThisTick);
        }

        [Test]
        public void InvalidPlungeSpeedIsRejected()
        {
            StringAssert.Contains("Plunge speed", new MobilityTimings(plungeSpeed: 0f).Validate());
            StringAssert.Contains("Plunge hang", new MobilityTimings(plungeHang: -1f).Validate());
        }
    }
}
