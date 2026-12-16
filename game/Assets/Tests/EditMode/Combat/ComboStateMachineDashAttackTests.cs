using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the dash attack requirements of the player-combat delta. The dash attack
    /// uses the design defaults: 0.3 s, 0.8 s recovery, 1.5 m lunge over 0.2 s (without a dash), hit window 0.15 to 0.30 s.
    /// </summary>
    public sealed class ComboStateMachineDashAttackTests
    {
        private static ComboStateMachine Create(out List<int> started)
        {
            var machine = new ComboStateMachine(TestTimings.Default());
            var list = new List<int>();
            machine.AttackStarted += list.Add;
            started = list;
            return machine;
        }

        private static float TickTotalLunge(ComboStateMachine machine, float seconds, float dt = 0.01f)
        {
            float lunge = 0f;
            for (float t = 0f; t < seconds - 1e-6f; t += dt)
            {
                machine.Tick(dt);
                lunge += machine.LungeDistanceThisTick;
            }

            return lunge;
        }

        [Test]
        public void StartsFromIdle()
        {
            var machine = Create(out var started);

            machine.StartDashAttack();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 4), machine.State);
            CollectionAssert.AreEqual(new[] { 4 }, started);
        }

        [Test]
        public void StartsFromMidAttack2AndEndsIt()
        {
            var machine = Create(out var started);
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();
            machine.Tick(0.20f); // Attack2 started when Attack1's attack state ended at 0.417 s
            Assert.AreEqual(new ComboState(ComboPhase.Attack, 2), machine.State);

            machine.StartDashAttack();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 4), machine.State);
            CollectionAssert.AreEqual(new[] { 1, 2, 4 }, started);
            Assert.IsFalse(machine.HasBufferedPress);
        }

        [Test]
        public void StartsFromARecovery()
        {
            var machine = Create(out _);
            machine.PressAttack();
            machine.Tick(0.5f);
            Assert.AreEqual(ComboPhase.Recovery, machine.State.Phase);

            machine.StartDashAttack();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 4), machine.State);
        }

        [Test]
        public void IsANewSwing()
        {
            var machine = Create(out _);
            machine.PressAttack();
            int before = machine.SwingId;

            machine.StartDashAttack();

            Assert.AreEqual(before + 1, machine.SwingId);
        }

        [Test]
        public void PressesDuringTheAttackAreDroppedEvenJustBeforeItEnds()
        {
            var machine = Create(out var started);
            machine.StartDashAttack();

            foreach (float step in new[] { 0.02f, 0.1f, 0.1f, 0.07f }) // 0.02, 0.12, 0.22, 0.29 s
            {
                machine.Tick(step);
                machine.PressAttack();
                Assert.AreEqual(new ComboState(ComboPhase.Attack, 4), machine.State, "a press must not end the attack");
                Assert.IsFalse(machine.HasBufferedPress, "a press during the attack is not remembered");
            }

            machine.Tick(0.05f);
            Assert.AreEqual(new ComboState(ComboPhase.Recovery, 4), machine.State, "the dropped presses must not skip the recovery");
            CollectionAssert.AreEqual(new[] { 4 }, started);
        }

        [Test]
        public void PressesDuringTheAttackStillDoNothingWhenMashed()
        {
            var machine = Create(out var started);
            machine.StartDashAttack();

            for (int i = 0; i < 29; i++)
            {
                machine.Tick(0.01f);
                machine.PressAttack();
            }

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 4), machine.State);
            machine.Tick(0.5f);
            Assert.AreEqual(ComboPhase.Recovery, machine.State.Phase);
            CollectionAssert.AreEqual(new[] { 4 }, started);
        }

        [Test]
        public void CancelStillEndsTheAttack()
        {
            var machine = Create(out var started);
            machine.StartDashAttack();
            machine.Tick(0.1f);

            Assert.IsTrue(machine.TryCancel());
            machine.Tick(0.5f);

            Assert.AreEqual(ComboState.Idle, machine.State);
            CollectionAssert.AreEqual(new[] { 4 }, started);
        }

        [Test]
        public void PressDuringTheRecoveryCutsItAndStartsAttack1()
        {
            var machine = Create(out var started);
            machine.StartDashAttack();
            machine.Tick(0.31f);
            Assert.AreEqual(new ComboState(ComboPhase.Recovery, 4), machine.State);

            machine.Tick(0.1f);
            machine.PressAttack();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 1), machine.State);
            CollectionAssert.AreEqual(new[] { 4, 1 }, started);
        }

        [Test]
        public void PressRightAtTheStartOfTheRecoveryAlsoStartsAttack1()
        {
            var machine = Create(out _);
            machine.StartDashAttack();
            machine.Tick(0.31f);

            machine.PressAttack();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 1), machine.State);
        }

        [Test]
        public void ACombo1To3FollowsACutRecovery()
        {
            var machine = Create(out var started);
            machine.StartDashAttack();
            machine.Tick(0.31f);
            machine.PressAttack(); // Attack1
            machine.Tick(0.30f);
            machine.PressAttack(); // inside Attack1's chain window (0.20 to 0.80 s)
            machine.Tick(0.40f);
            machine.PressAttack(); // inside Attack2's chain window
            machine.Tick(0.30f); // Attack2's attack state ends at 0.55 s

            CollectionAssert.AreEqual(new[] { 4, 1, 2, 3 }, started);
        }

        [Test]
        public void TheDashAttackNeverChainsToAttack2()
        {
            var machine = Create(out var started);
            machine.StartDashAttack();
            machine.Tick(0.2f);
            machine.PressAttack();
            machine.Tick(0.11f);

            Assert.IsFalse(started.Contains(2));
            Assert.AreEqual(4, machine.State.Step, "still the dash attack, now in its recovery");
        }

        [Test]
        public void ReturnsToIdleAndTheNextPressStartsAttack1()
        {
            var machine = Create(out var started);
            machine.StartDashAttack();
            machine.Tick(0.3f);
            machine.Tick(0.8f);
            Assert.AreEqual(ComboState.Idle, machine.State);

            machine.PressAttack();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 1), machine.State);
            CollectionAssert.AreEqual(new[] { 4, 1 }, started);
        }

        [Test]
        public void LungesOnItsOwnTimeline()
        {
            var machine = Create(out _);
            machine.StartDashAttack();

            float first = TickTotalLunge(machine, 0.2f);
            float rest = TickTotalLunge(machine, 0.1f + 0.8f);

            Assert.AreEqual(1.5f, first, 1e-3f);
            Assert.AreEqual(0f, rest, 1e-5f);
        }

        [Test]
        public void CarriedDashMovementReplacesTheConfiguredLunge()
        {
            var machine = Create(out _);
            machine.StartDashAttack(2.5f, 0.25f);

            float first = TickTotalLunge(machine, 0.25f);
            float rest = TickTotalLunge(machine, 0.05f + 0.8f);

            Assert.AreEqual(2.5f, first, 1e-3f, "the 1.5 m configured lunge must not be used");
            Assert.AreEqual(0f, rest, 1e-5f);
        }

        [Test]
        public void CarriedMovementKeepsTheDashSpeed()
        {
            var machine = Create(out _);
            machine.StartDashAttack(2f, 0.15f); // 4 m / 0.3 s = 13.33 m/s

            float afterHalf = TickTotalLunge(machine, 0.075f, dt: 0.015f);

            Assert.AreEqual(1f, afterHalf, 1e-3f);
        }

        [Test]
        public void NothingCarriedMeansNoMovement()
        {
            var machine = Create(out _);
            machine.StartDashAttack(0f, 0f);

            Assert.AreEqual(0f, TickTotalLunge(machine, 0.3f), 1e-6f);
        }

        [Test]
        public void CarriedMovementDoesNotLeakIntoLaterAttacks()
        {
            var machine = Create(out _);
            machine.StartDashAttack(2.5f, 0.25f);
            machine.Tick(1.1f);
            Assert.AreEqual(ComboState.Idle, machine.State);

            machine.PressAttack();
            float lunge = TickTotalLunge(machine, 0.1f);

            Assert.AreEqual(0.3f, lunge, 1e-3f, "Attack1's own 0.3 m lunge over 0.1 s");
        }

        [Test]
        public void CarriedMovementAlsoEndsWithCancel()
        {
            var machine = Create(out _);
            machine.StartDashAttack(2.5f, 0.25f);
            machine.Tick(0.1f);

            Assert.IsTrue(machine.TryCancel());
            machine.Tick(0.2f);

            Assert.AreEqual(0f, machine.LungeDistanceThisTick);
        }

        [Test]
        public void HitWindowOpensAtPoint15AndClosesAtPoint30()
        {
            var machine = Create(out _);
            var opened = new List<int>();
            var closed = new List<int>();
            machine.HitWindowOpened += opened.Add;
            machine.HitWindowClosed += closed.Add;
            machine.StartDashAttack();

            machine.Tick(0.14f);
            Assert.IsFalse(machine.IsHitWindowOpen);

            machine.Tick(0.02f); // 0.16
            Assert.IsTrue(machine.IsHitWindowOpen);
            Assert.AreEqual(4, machine.HitStepThisTick);

            machine.Tick(0.13f); // 0.29
            Assert.IsTrue(machine.IsHitWindowOpen);

            machine.Tick(0.02f); // 0.31
            Assert.IsFalse(machine.IsHitWindowOpen);

            CollectionAssert.AreEqual(new[] { 4 }, opened);
            CollectionAssert.AreEqual(new[] { 4 }, closed);
        }

        [Test]
        public void CancelEndsItWithTheHitWindowClosed()
        {
            var machine = Create(out _);
            var closed = new List<int>();
            machine.HitWindowClosed += closed.Add;
            machine.StartDashAttack();
            machine.Tick(0.2f);
            Assert.IsTrue(machine.IsHitWindowOpen);

            Assert.IsTrue(machine.TryCancel());

            Assert.AreEqual(ComboState.Idle, machine.State);
            Assert.IsFalse(machine.IsHitWindowOpen);
            CollectionAssert.AreEqual(new[] { 4 }, closed);
        }

        [Test]
        public void CancelEndsItsRecoveryToo()
        {
            var machine = Create(out _);
            machine.StartDashAttack();
            machine.Tick(0.7f);
            Assert.AreEqual(ComboPhase.Recovery, machine.State.Phase);

            Assert.IsTrue(machine.TryCancel());

            Assert.AreEqual(ComboState.Idle, machine.State);
        }

        [Test]
        public void OtherAttacksAreUnaffected()
        {
            // Attack3's recovery still restarts on any press, which the dash attack's early return must not break.
            var machine = Create(out _);
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();
            machine.Tick(0.40f);
            machine.PressAttack();
            machine.Tick(0.30f); // Attack3 starts when Attack2's attack state ends
            Assert.AreEqual(new ComboState(ComboPhase.Attack, 3), machine.State);
            machine.Tick(0.75f);
            Assert.AreEqual(new ComboState(ComboPhase.Recovery, 3), machine.State);

            machine.PressAttack();

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 1), machine.State);
        }
    }
}
