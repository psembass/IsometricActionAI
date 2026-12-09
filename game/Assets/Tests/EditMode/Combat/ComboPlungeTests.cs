using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    public sealed class ComboPlungeTests
    {
        [Test]
        public void StartPlungeEntersStepFiveFromIdle()
        {
            var machine = new ComboStateMachine(TestTimings.Default());
            var steps = new List<int>();
            machine.AttackStarted += steps.Add;

            machine.StartPlunge();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, ComboTimings.PlungeStep), machine.State);
            CollectionAssert.AreEqual(new[] { ComboTimings.PlungeStep }, steps);
        }

        [Test]
        public void PlungeHitsDuringItsHitWindowThenRecovers()
        {
            ComboTimings timings = TestTimings.Default();
            var machine = new ComboStateMachine(timings);
            machine.StartPlunge();

            machine.Tick(timings.Plunge.HitStartSeconds + 0.001f);
            Assert.IsTrue(machine.IsHitWindowOpen);

            machine.Tick(timings.Plunge.AttackSeconds);
            Assert.AreEqual(ComboPhase.Recovery, machine.State.Phase);
        }

        [Test]
        public void APressDuringThePlungeRecoveryStartsANewCombo()
        {
            ComboTimings timings = TestTimings.Default();
            var machine = new ComboStateMachine(timings);
            machine.StartPlunge();
            machine.Tick(timings.Plunge.AttackSeconds + 0.01f);
            Assert.AreEqual(ComboPhase.Recovery, machine.State.Phase);

            machine.PressAttack();
            Assert.AreEqual(new ComboState(ComboPhase.Attack, 1), machine.State);
        }

        [Test]
        public void DefaultPlungeIsValidAndHitsAroundThePlayer()
        {
            AttackStepConfig plunge = ComboTimings.DefaultPlunge;
            Assert.IsTrue(plunge.HasHitWindow);
            Assert.Greater(plunge.hit.hitboxSize.x, 3f, "wide: it hits a crowd around the landing");
            Assert.Greater(plunge.stunFrames, 0);
            Assert.IsNull(TestTimings.Default().Validate());
        }
    }
}
