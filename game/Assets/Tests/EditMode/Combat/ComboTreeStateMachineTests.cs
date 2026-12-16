using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the test-combo-set change: a second combo set on its own input. Set 0 is the
    /// main set (<see cref="TestTimings.Default"/>), set 1 the test set, whose Attack1 has a shorter recovery so
    /// the two can be told apart. Main Attack1: 25 frames, chain 12-48, recovery 55; buffer 15 frames.
    /// </summary>
    public sealed class ComboTestSetTests
    {
        private const int Main = 0;
        private const int Test = 1;

        private static readonly ComboState Idle = ComboState.Idle;
        private static readonly ComboState Attack1 = new ComboState(ComboPhase.Attack, 1);
        private static readonly ComboState Attack2 = new ComboState(ComboPhase.Attack, 2);
        private static readonly ComboState Recovery1 = new ComboState(ComboPhase.Recovery, 1);
        private static readonly ComboState Recovery3 = new ComboState(ComboPhase.Recovery, 3);

        private ComboTimings _main;
        private ComboTimings _test;
        private ComboStateMachine _machine;

        [SetUp]
        public void SetUp()
        {
            _main = TestTimings.Default();
            _test = TestTimings.With(attack1: TestTimings.Attack1.WithRecovery(30));
            _machine = new ComboStateMachine(_main, _test);
        }

        [Test]
        public void MainSetIsActiveAtFirst()
        {
            Assert.AreEqual(2, _machine.SetCount);
            Assert.AreEqual(Main, _machine.ActiveSet);
            Assert.AreSame(_main, _machine.Timings);
        }

        [Test]
        public void TestPressFromIdleStartsTestAttack1()
        {
            _machine.PressAttack(Test);

            Assert.AreEqual(Attack1, _machine.State);
            Assert.AreEqual(Test, _machine.ActiveSet);
            Assert.AreSame(_test, _machine.Timings);
        }

        [Test]
        public void MainPressFromIdleStartsMainAttack1()
        {
            _machine.PressAttack(Test);
            _machine.ForceEnd();

            _machine.PressAttack();

            Assert.AreEqual(Attack1, _machine.State);
            Assert.AreSame(_main, _machine.Timings);
        }

        [Test]
        public void TestSetUsesItsOwnFrameData()
        {
            _machine.PressAttack(Test);
            _machine.Tick(25f / 60f + 0.001f);
            Assert.AreEqual(Recovery1, _machine.State);

            // The test Attack1 recovers in 30 frames; the main one would take 55.
            _machine.Tick(30f / 60f);
            Assert.AreEqual(Idle, _machine.State);
        }

        [Test]
        public void SameButtonChains()
        {
            _machine.PressAttack(Test);
            _machine.Tick(0.3f);

            _machine.PressAttack(Test);

            Assert.AreEqual(Attack2, _machine.State);
            Assert.AreSame(_test, _machine.Timings);
        }

        [Test]
        public void OtherButtonDoesNotChain()
        {
            _machine.PressAttack(Test);
            _machine.Tick(0.3f);

            _machine.PressAttack(Main);
            Assert.AreEqual(Attack1, _machine.State);
            Assert.IsFalse(_machine.HasBufferedPress);

            _machine.Tick(0.2f);
            Assert.AreEqual(Recovery1, _machine.State);

            // Still inside the chain window, now in the recovery: the other button still does not chain.
            _machine.PressAttack(Main);
            Assert.AreEqual(Recovery1, _machine.State);
            Assert.AreSame(_test, _machine.Timings);
        }

        [Test]
        public void OtherButtonBeforeTheWindowIsNotRemembered()
        {
            _machine.PressAttack(Main);
            _machine.Tick(0.1f);

            // 0.1 s before the window opens at 0.2 s, inside the buffer, but the wrong button.
            _machine.PressAttack(Test);
            Assert.IsFalse(_machine.HasBufferedPress);

            _machine.Tick(0.2f);
            Assert.AreEqual(Attack1, _machine.State);
        }

        [Test]
        public void OtherButtonRestartsAfterAttack3()
        {
            _machine.PressAttack(Main);
            _machine.Tick(0.3f);
            _machine.PressAttack(Main);
            _machine.Tick(0.3f);
            _machine.PressAttack(Main);
            _machine.Tick(0.76f);
            Assert.AreEqual(Recovery3, _machine.State);

            _machine.PressAttack(Test);

            Assert.AreEqual(Attack1, _machine.State);
            Assert.AreSame(_test, _machine.Timings);
        }

        [Test]
        public void RememberedRestartKeepsItsSet()
        {
            _machine.PressAttack(Main);

            // Main Attack1 lasts 80 frames (1.333 s) and its chain window closes at 0.8 s. Press 0.1 s before the end.
            _machine.Tick(1.233f);
            Assert.AreEqual(Recovery1, _machine.State);
            _machine.PressAttack(Test);
            Assert.IsTrue(_machine.HasBufferedPress);
            Assert.AreSame(_main, _machine.Timings, "the running combo keeps its set until the restart");

            _machine.Tick(0.11f);

            Assert.AreEqual(Attack1, _machine.State);
            Assert.AreSame(_test, _machine.Timings);
        }

        [Test]
        public void DashAttackUsesTheMainSet()
        {
            _machine.PressAttack(Test);

            _machine.StartDashAttack(1f, 0.2f);

            Assert.AreEqual(new ComboState(ComboPhase.Attack, ComboTimings.DashAttackStep), _machine.State);
            Assert.AreSame(_main, _machine.Timings);
        }

        [Test]
        public void PlungeUsesTheMainSet()
        {
            _machine.PressAttack(Test);

            _machine.StartPlunge();

            Assert.AreSame(_main, _machine.Timings);
        }

        [Test]
        public void TestPressCutsTheDashAttackRecoveryIntoTheTestSet()
        {
            _machine.StartDashAttack();
            _machine.Tick(ComboTimings.DefaultDashAttack.AttackSeconds + 0.01f);

            _machine.PressAttack(Test);

            Assert.AreEqual(Attack1, _machine.State);
            Assert.AreSame(_test, _machine.Timings);
        }

        [Test]
        public void TimingsSwitchBeforeStateChanged()
        {
            var seen = new List<ComboTimings>();
            _machine.StateChanged += (from, to) => seen.Add(_machine.Timings);

            _machine.PressAttack(Test);

            CollectionAssert.AreEqual(new[] { _test }, seen);
        }

        [Test]
        public void UnknownSetIsIgnored()
        {
            _machine.PressAttack(2);
            Assert.AreEqual(Idle, _machine.State);

            var single = new ComboStateMachine(_main);
            single.PressAttack(Test);
            Assert.AreEqual(Idle, single.State);
            Assert.AreEqual(1, single.SetCount);
        }
    }
}
