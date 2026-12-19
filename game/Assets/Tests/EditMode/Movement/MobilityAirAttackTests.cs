using Game.Movement;
using NUnit.Framework;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>The air-combo change on the mobility machine: the AirAttack phase, once per jump.</summary>
    public sealed class MobilityAirAttackTests
    {
        private const float Dt = 1f / 60f;

        private static MobilityStateMachine Airborne(float fallSpeed = 0f, float landing = 0.1f)
        {
            var machine = new MobilityStateMachine(new MobilityTimings(landingDuration: landing, airAttackFallSpeed: fallSpeed));
            Assert.IsTrue(machine.TryJump(grounded: true));
            machine.Tick(Dt, grounded: false, verticalVelocity: 5f);
            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);
            return machine;
        }

        [Test]
        public void NotOnTheGround()
        {
            var machine = new MobilityStateMachine(new MobilityTimings());
            Assert.IsFalse(machine.TryAirAttack());
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void HangsWhileTheAirAttackRuns()
        {
            MobilityStateMachine machine = Airborne();
            Assert.IsTrue(machine.TryAirAttack());
            Assert.AreEqual(MobilityPhase.AirAttack, machine.Phase);
            Assert.AreEqual(0f, machine.HeldVerticalVelocity);

            machine.Tick(1f, grounded: false, verticalVelocity: 0f);
            Assert.AreEqual(MobilityPhase.AirAttack, machine.Phase, "only the combo ends it");
            Assert.IsNull(machine.PlungeVerticalVelocity);
        }

        [Test]
        public void FallSpeedIsHeld()
        {
            MobilityStateMachine machine = Airborne(fallSpeed: 3f);
            machine.TryAirAttack();
            Assert.AreEqual(-3f, machine.HeldVerticalVelocity);
        }

        [Test]
        public void EndAirAttackFallsOn()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryAirAttack();
            machine.EndAirAttack();
            Assert.AreEqual(MobilityPhase.Falling, machine.Phase);
            Assert.IsNull(machine.HeldVerticalVelocity, "gravity applies again");
        }

        [Test]
        public void EndAirAttackDoesNothingElsewhere()
        {
            MobilityStateMachine machine = Airborne();
            machine.EndAirAttack();
            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);
        }

        [Test]
        public void OncePerJump()
        {
            MobilityStateMachine machine = Airborne();
            Assert.IsTrue(machine.TryAirAttack());
            machine.EndAirAttack();
            Assert.IsFalse(machine.CanAirAttack);
            Assert.IsFalse(machine.TryAirAttack());
            Assert.IsTrue(machine.TryPlunge(), "a later press plunges");
        }

        [Test]
        public void TheNextJumpAllowsItAgain()
        {
            MobilityStateMachine machine = Airborne(landing: 0f);
            machine.TryAirAttack();
            machine.EndAirAttack();
            machine.Tick(Dt, grounded: true, verticalVelocity: -1f);
            Assert.AreEqual(MobilityPhase.None, machine.Phase);

            Assert.IsTrue(machine.TryJump(grounded: true));
            machine.Tick(Dt, grounded: false, verticalVelocity: 5f);
            Assert.IsTrue(machine.TryAirAttack());
        }

        [Test]
        public void PlungeFromAnAirAttack()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryAirAttack();
            Assert.IsTrue(machine.TryPlunge());
            Assert.AreEqual(MobilityPhase.Plunge, machine.Phase);
            Assert.AreEqual(0f, machine.HeldVerticalVelocity, "the plunge's hang");
        }

        [Test]
        public void TheGroundEndsAnAirAttackWithALanding()
        {
            MobilityStateMachine machine = Airborne(fallSpeed: 3f);
            machine.TryAirAttack();
            machine.Tick(Dt, grounded: true, verticalVelocity: -3f);
            Assert.IsTrue(machine.AirAttackLandedThisTick);
            Assert.AreEqual(MobilityPhase.Landing, machine.Phase);

            machine.Tick(Dt, grounded: true, verticalVelocity: 0f);
            Assert.IsFalse(machine.AirAttackLandedThisTick, "reported once");
        }

        [Test]
        public void NoDashOrJumpDuringAnAirAttack()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryAirAttack();
            Assert.IsFalse(machine.CanDash);
            Assert.IsFalse(machine.TryJump(grounded: true));
        }

        [Test]
        public void NegativeFallSpeedIsRejected()
        {
            var timings = new MobilityTimings(airAttackFallSpeed: -1f);
            StringAssert.Contains("Air attack fall speed", timings.Validate());
        }

        [Test]
        public void StopEndsAnAirAttack()
        {
            MobilityStateMachine machine = Airborne();
            machine.TryAirAttack();
            machine.Stop();
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
            Assert.IsFalse(machine.TryAirAttack());
        }
    }
}
