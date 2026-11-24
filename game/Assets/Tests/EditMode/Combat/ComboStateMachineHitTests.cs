using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the hit window requirements of the player-combat delta. The machine is
    /// driven with explicit delta times, using the spec's example windows (Attack1 0.10-0.20 s,
    /// Attack2 0.12-0.25 s).
    /// </summary>
    public sealed class ComboStateMachineHitTests
    {
        private static AttackHitConfig Window(float start, float end)
        {
            return new AttackHitConfig(start, end, 10, new Vector3(0f, 1f, 1f), Vector3.one);
        }

        private static AttackStepConfig WithHit(AttackStepConfig step, AttackHitConfig hit)
        {
            step.hit = hit;
            return step;
        }

        private static ComboTimings Timings(AttackHitConfig? hit1 = null, AttackHitConfig? hit2 = null)
        {
            return TestTimings.With(
                attack1: WithHit(TestTimings.Attack1, hit1 ?? Window(0.10f, 0.20f)),
                attack2: WithHit(TestTimings.Attack2, hit2 ?? Window(0.12f, 0.25f)));
        }

        private static (ComboStateMachine machine, List<int> opened, List<int> closed) Create(ComboTimings timings = null)
        {
            var machine = new ComboStateMachine(timings ?? Timings());
            var opened = new List<int>();
            var closed = new List<int>();
            machine.HitWindowOpened += opened.Add;
            machine.HitWindowClosed += closed.Add;
            return (machine, opened, closed);
        }

        [Test]
        public void WindowOpensAndClosesOnTime()
        {
            var (machine, opened, closed) = Create();
            machine.PressAttack();

            machine.Tick(0.09f);
            Assert.IsFalse(machine.IsHitWindowOpen);
            Assert.AreEqual(0, machine.HitStepThisTick);

            machine.Tick(0.02f); // 0.11
            Assert.IsTrue(machine.IsHitWindowOpen);
            Assert.AreEqual(1, machine.HitStepThisTick);
            CollectionAssert.AreEqual(new[] { 1 }, opened);

            machine.Tick(0.08f); // 0.19
            Assert.IsTrue(machine.IsHitWindowOpen);
            Assert.AreEqual(1, machine.HitStepThisTick);

            machine.Tick(0.02f); // 0.21
            Assert.IsFalse(machine.IsHitWindowOpen);
            Assert.AreEqual(1, machine.HitStepThisTick, "it was open during the first part of this tick");
            CollectionAssert.AreEqual(new[] { 1 }, closed);

            machine.Tick(0.01f);
            Assert.AreEqual(0, machine.HitStepThisTick);
        }

        [Test]
        public void WindowInsideOneLongTickCountsAsActive()
        {
            var (machine, opened, closed) = Create();
            machine.PressAttack();
            machine.Tick(0.05f);
            Assert.AreEqual(0, machine.HitStepThisTick);

            machine.Tick(0.20f); // 0.05 -> 0.25

            Assert.AreEqual(1, machine.HitStepThisTick);
            Assert.IsFalse(machine.IsHitWindowOpen);
            CollectionAssert.AreEqual(new[] { 1 }, opened);
            CollectionAssert.AreEqual(new[] { 1 }, closed);
        }

        [Test]
        public void WindowStartingAtZeroOpensOnPress()
        {
            var (machine, opened, _) = Create(Timings(hit1: Window(0f, 0.10f)));

            machine.PressAttack();

            Assert.IsTrue(machine.IsHitWindowOpen);
            Assert.AreEqual(1, machine.HitStepThisTick);
            CollectionAssert.AreEqual(new[] { 1 }, opened);

            machine.Tick(0.05f);
            Assert.AreEqual(1, machine.HitStepThisTick);
            machine.Tick(0.10f);
            Assert.IsFalse(machine.IsHitWindowOpen);
        }

        [Test]
        public void EmptyWindowNeverOpens()
        {
            var empty = new AttackHitConfig(0.10f, 0.10f, 0, Vector3.zero, Vector3.zero);
            var (machine, opened, closed) = Create(Timings(hit1: empty));
            machine.PressAttack();

            for (int i = 0; i < 20; i++)
            {
                machine.Tick(0.05f);
                Assert.AreEqual(0, machine.HitStepThisTick);
                Assert.IsFalse(machine.IsHitWindowOpen);
            }

            CollectionAssert.IsEmpty(opened);
            CollectionAssert.IsEmpty(closed);
        }

        [Test]
        public void EmptyWindowAtZeroNeverOpensOnPress()
        {
            var (machine, opened, _) = Create(Timings(hit1: new AttackHitConfig()));

            machine.PressAttack();

            Assert.IsFalse(machine.IsHitWindowOpen);
            CollectionAssert.IsEmpty(opened);
        }

        [Test]
        public void PauseKeepsWindowOpen()
        {
            var (machine, _, closed) = Create();
            machine.PressAttack();
            machine.Tick(0.15f);
            Assert.IsTrue(machine.IsHitWindowOpen);

            for (int i = 0; i < 120; i++)
            {
                machine.Tick(0f);
            }

            Assert.IsTrue(machine.IsHitWindowOpen);
            Assert.AreEqual(0, machine.HitStepThisTick, "no game time passed, so nothing is checked");
            CollectionAssert.IsEmpty(closed);

            machine.Tick(0.06f); // 0.21, closes at 0.20
            Assert.IsFalse(machine.IsHitWindowOpen);
            CollectionAssert.AreEqual(new[] { 1 }, closed);
        }

        [Test]
        public void CancelClosesWindow()
        {
            var (machine, _, closed) = Create();
            machine.PressAttack();
            machine.Tick(0.15f);

            machine.Cancel();

            Assert.IsFalse(machine.IsHitWindowOpen);
            CollectionAssert.AreEqual(new[] { 1 }, closed);

            machine.Tick(0.10f);
            Assert.AreEqual(0, machine.HitStepThisTick);
        }

        [Test]
        public void ChainCutsWindowAndNextAttackOpensItsOwn()
        {
            var (machine, opened, closed) = Create(Timings(hit1: Window(0.10f, 0.30f)));
            machine.PressAttack();
            machine.Tick(0.25f);
            Assert.IsTrue(machine.IsHitWindowOpen);

            machine.PressAttack(); // chains into Attack2 at 0.25

            Assert.AreEqual(new ComboState(ComboPhase.Attack, 2), machine.State);
            Assert.IsFalse(machine.IsHitWindowOpen);
            CollectionAssert.AreEqual(new[] { 1 }, closed);

            machine.Tick(0.11f);
            Assert.IsFalse(machine.IsHitWindowOpen);

            machine.Tick(0.02f); // 0.13 into Attack2, window opens at 0.12
            Assert.IsTrue(machine.IsHitWindowOpen);
            Assert.AreEqual(2, machine.HitStepThisTick);
            CollectionAssert.AreEqual(new[] { 1, 2 }, opened);
        }

        [Test]
        public void HitStepOfCutAttackKeepsItsOwnSwingId()
        {
            var (machine, _, _) = Create(Timings(hit1: Window(0.10f, 0.30f)));
            machine.PressAttack();
            int firstSwing = machine.SwingId;
            machine.Tick(0.25f);

            machine.PressAttack(); // chain after Tick: Attack2 starts, its window is not open yet

            Assert.AreEqual(1, machine.HitStepThisTick, "Attack1's window was open earlier in this tick");
            Assert.AreEqual(firstSwing, machine.HitSwingIdThisTick);
            Assert.AreNotEqual(machine.SwingId, machine.HitSwingIdThisTick);
        }

        [Test]
        public void SwingIdIncrementsOnEveryAttackStart()
        {
            var (machine, _, _) = Create();
            Assert.AreEqual(0, machine.SwingId);

            machine.PressAttack();
            Assert.AreEqual(1, machine.SwingId);

            machine.Tick(0.30f);
            machine.PressAttack(); // Attack2
            Assert.AreEqual(2, machine.SwingId);

            machine.Tick(0.30f);
            machine.PressAttack(); // Attack3
            Assert.AreEqual(3, machine.SwingId);

            machine.Cancel();
            Assert.AreEqual(3, machine.SwingId, "ending a swing does not start one");

            machine.PressAttack(); // a restarted Attack1
            Assert.AreEqual(4, machine.SwingId);
            Assert.AreEqual(new ComboState(ComboPhase.Attack, 1), machine.State);
        }
    }
}
