using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the player-combat spec delta. Every test drives the machine with explicit
    /// delta times, using the spec's example timings (see <see cref="TestTimings"/>).
    /// </summary>
    public sealed class ComboStateMachineTests
    {
        private const float Tolerance = 1e-4f;

        private static readonly ComboState Idle = ComboState.Idle;
        private static readonly ComboState Attack1 = new ComboState(ComboPhase.Attack, 1);
        private static readonly ComboState Attack2 = new ComboState(ComboPhase.Attack, 2);
        private static readonly ComboState Attack3 = new ComboState(ComboPhase.Attack, 3);
        private static readonly ComboState Recovery1 = new ComboState(ComboPhase.Recovery, 1);
        private static readonly ComboState Recovery2 = new ComboState(ComboPhase.Recovery, 2);
        private static readonly ComboState Recovery3 = new ComboState(ComboPhase.Recovery, 3);

        // ---- 2.1 Basic timeline ----

        [Test]
        public void PressFromIdleStartsAttack1()
        {
            var (machine, log) = Create();

            machine.PressAttack();

            Assert.AreEqual(Attack1, machine.State);
            Assert.IsTrue(machine.IsBusy);
            CollectionAssert.AreEqual(new[] { 1 }, log.AttackSteps);
        }

        [Test]
        public void SingleAttackPlaysRecoveryThenIdle()
        {
            var (machine, log) = Create();
            machine.PressAttack();

            machine.Tick(0.4f);
            Assert.AreEqual(Attack1, machine.State);

            machine.Tick(0.02f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.Tick(0.9f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.Tick(0.02f);
            Assert.AreEqual(Idle, machine.State);
            Assert.IsFalse(machine.IsBusy);
            CollectionAssert.AreEqual(new[] { Idle, Attack1, Recovery1 }, log.From);
            CollectionAssert.AreEqual(new[] { Attack1, Recovery1, Idle }, log.To);
        }

        [Test]
        public void RecoveryDurationFromConfig()
        {
            var attack1 = TestTimings.Attack1.WithRecovery(30);
            var (machine, _) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();
            machine.Tick(0.417f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.Tick(0.49f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.Tick(0.011f);
            Assert.AreEqual(Idle, machine.State);
        }

        [Test]
        public void LargeTickCrossesSeveralBoundaries()
        {
            var (machine, log) = Create();
            machine.PressAttack();

            machine.Tick(0.5f);
            Assert.AreEqual(Recovery1, machine.State);
            Assert.AreEqual(0.5f - 25f / 60f, machine.Elapsed, Tolerance, "overshoot is carried into the recovery");

            machine.Tick(10f);
            Assert.AreEqual(Idle, machine.State);
            CollectionAssert.AreEqual(new[] { Attack1, Recovery1, Idle }, log.To);
        }

        [Test]
        public void ZeroDeltaDoesNotAdvance()
        {
            var (machine, _) = Create();
            machine.PressAttack();
            machine.Tick(0.1f);

            machine.Tick(0f);
            machine.Tick(-2f);

            Assert.AreEqual(Attack1, machine.State);
            Assert.AreEqual(0.1f, machine.Elapsed, Tolerance);
            Assert.AreEqual(0f, machine.LungeDistanceThisTick);
        }

        // ---- 2.2 Chain windows and the buffer ----

        [Test]
        public void PressInWindowDuringTheAttackChainsWhenTheAttackEnds()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.30f);

            machine.PressAttack(); // inside the 0.20-0.80 s window, but Attack1's attack state runs to 0.417 s
            Assert.AreEqual(Attack1, machine.State);
            Assert.IsTrue(machine.HasBufferedPress);

            machine.Tick(25f / 60f - 0.30f);

            Assert.AreEqual(Attack2, machine.State);
            Assert.AreEqual(0f, machine.Elapsed, Tolerance);
            CollectionAssert.AreEqual(new[] { 1, 2 }, log.AttackSteps);
            CollectionAssert.DoesNotContain(log.To, Recovery1);
        }

        [Test]
        public void PressInWindowDuringTheRecoveryChainsImmediately()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.50f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.PressAttack();

            Assert.AreEqual(Attack2, machine.State);
            Assert.AreEqual(0f, machine.Elapsed, Tolerance);
            CollectionAssert.AreEqual(new[] { 1, 2 }, log.AttackSteps);
        }

        [Test]
        public void ChainSkipsRecovery()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();
            machine.Tick(0.7f); // Attack2 runs from 0.417 s to 0.967 s

            CollectionAssert.DoesNotContain(log.To, Recovery1);
            Assert.AreEqual(Recovery2, machine.State);
        }

        [Test]
        public void FullChainOnlyPlaysAttack3Recovery()
        {
            var (machine, log) = Create();
            ChainToAttack3(machine);
            Assert.AreEqual(Attack3, machine.State);

            machine.Tick(0.76f);

            Assert.AreEqual(Recovery3, machine.State);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, log.AttackSteps);
            CollectionAssert.DoesNotContain(log.To, Recovery1);
            CollectionAssert.DoesNotContain(log.To, Recovery2);
        }

        [Test]
        public void EarlyPressInBufferChainsWhenTheAttackEnds()
        {
            var (machine, _) = Create();
            machine.PressAttack();
            machine.Tick(0.05f);
            machine.PressAttack(); // 0.15 s before the window opens at 0.20 s: within the buffer
            Assert.AreEqual(Attack1, machine.State, "a buffered press does not chain yet");
            Assert.IsTrue(machine.HasBufferedPress);

            machine.Tick(0.36f);
            Assert.AreEqual(Attack1, machine.State, "0.41 s: the window is open, but the attack state runs to 0.417 s");

            machine.Tick(0.03f);
            Assert.AreEqual(Attack2, machine.State);
            Assert.AreEqual(0.44f - 25f / 60f, machine.Elapsed, Tolerance, "Attack2 started at the attack end and carried the overshoot");
            Assert.IsFalse(machine.HasBufferedPress);
        }

        [Test]
        public void EarlyPressChainsExactlyOnWindowOpen()
        {
            var (machine, _) = Create();
            machine.PressAttack();
            machine.Tick(0.05f);
            machine.PressAttack();

            machine.Tick(25f / 60f - 0.05f);

            Assert.AreEqual(Attack2, machine.State);
        }

        [Test]
        public void SeveralEarlyPressesChainOnce()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.05f);
            machine.PressAttack();
            machine.Tick(0.05f);
            machine.PressAttack();
            machine.Tick(0.05f);
            machine.PressAttack();

            machine.Tick(0.20f);
            machine.Tick(0.20f); // past Attack1's attack end at 0.417 s

            Assert.AreEqual(Attack2, machine.State);
            CollectionAssert.AreEqual(new[] { 1, 2 }, log.AttackSteps);
        }

        [Test]
        public void PressBeforeBufferIsIgnored()
        {
            var (machine, log) = Create(TestTimings.With(buffer: 6));
            machine.PressAttack();
            machine.Tick(0.05f);

            machine.PressAttack();
            Assert.IsFalse(machine.HasBufferedPress);

            machine.Tick(0.4f);
            Assert.AreEqual(Recovery1, machine.State);
            CollectionAssert.AreEqual(new[] { 1 }, log.AttackSteps);
        }

        [Test]
        public void TooEarlyPressWithNoLaterPressEndsInIdle()
        {
            var attack1 = TestTimings.Attack1.WithAttackFrames(30).WithChain(24, 30); // 0.40-0.50 s
            var (machine, log) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();
            machine.Tick(0.10f);

            machine.PressAttack();
            machine.Tick(5f);

            Assert.AreEqual(Idle, machine.State);
            CollectionAssert.AreEqual(new[] { 1 }, log.AttackSteps);
        }

        [Test]
        public void PressAfterWindowClosedIsIgnored()
        {
            var attack1 = TestTimings.Attack1.WithChain(12, 18); // closes at 0.30 s
            var (machine, log) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();
            machine.Tick(0.35f);

            machine.PressAttack();

            Assert.AreEqual(Attack1, machine.State);
            CollectionAssert.AreEqual(new[] { 1 }, log.AttackSteps);
        }

        [Test]
        public void Attack3IgnoresPresses()
        {
            var (machine, log) = Create();
            ChainToAttack3(machine);

            // 10 x 0.07 s = 0.70 s, so every press lands inside the 0.75 s Attack3.
            for (int i = 0; i < 10; i++)
            {
                machine.Tick(0.07f);
                machine.PressAttack();
            }

            Assert.AreEqual(Attack3, machine.State);
            machine.Tick(0.06f);

            Assert.AreEqual(Recovery3, machine.State);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, log.AttackSteps);
            Assert.IsFalse(machine.HasBufferedPress);
        }

        [Test]
        public void PressDuringAttack3RecoveryStartsAttack1()
        {
            var (machine, log) = Create();
            ChainToAttack3(machine);
            machine.Tick(1.05f);
            Assert.AreEqual(Recovery3, machine.State);

            machine.PressAttack();

            Assert.AreEqual(Attack1, machine.State);
            Assert.AreEqual(0f, machine.Elapsed, Tolerance);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1 }, log.AttackSteps);
        }

        [Test]
        public void NextComboStartsFromAttack1()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();
            machine.Tick(0.70f); // Attack2 runs from 0.417 s to 0.967 s
            Assert.AreEqual(Recovery2, machine.State);
            machine.Tick(1.0f);
            Assert.AreEqual(Idle, machine.State);

            machine.PressAttack();

            Assert.AreEqual(Attack1, machine.State);
            CollectionAssert.AreEqual(new[] { 1, 2, 1 }, log.AttackSteps);
            CollectionAssert.DoesNotContain(log.To, Recovery1);
        }

        // ---- 2.3 Recovery buffer and cancel ----

        [Test]
        public void PressNearRecoveryEndRestartsCombo()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.417f);
            machine.Tick(0.817f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.PressAttack();
            Assert.AreEqual(Recovery1, machine.State, "the recovery is never shortened by a press");

            machine.Tick(0.1f);

            Assert.AreEqual(Attack1, machine.State);
            CollectionAssert.AreEqual(new[] { 1, 1 }, log.AttackSteps);
        }

        [Test]
        public void EarlyPressAfterWindowClosedIsIgnored()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.417f);
            machine.Tick(0.43f); // 0.847 s into Attack1: the window closed at 0.80 s
            Assert.AreEqual(Recovery1, machine.State);

            machine.PressAttack();
            Assert.IsFalse(machine.HasBufferedPress);
            machine.Tick(0.9f);

            Assert.AreEqual(Idle, machine.State);
            CollectionAssert.AreEqual(new[] { 1 }, log.AttackSteps);
        }

        [Test]
        public void PressDuringRecoveryInWindowCutsRecovery()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.50f); // 0.083 s into the recovery
            Assert.AreEqual(Recovery1, machine.State);

            machine.PressAttack();

            Assert.AreEqual(Attack2, machine.State);
            Assert.AreEqual(0f, machine.Elapsed, Tolerance);
            CollectionAssert.AreEqual(new[] { Attack1, Recovery1, Attack2 }, log.To);
        }

        [Test]
        public void PressLateInRecoveryWindowStillChains()
        {
            var (machine, _) = Create();
            machine.PressAttack();
            machine.Tick(0.417f);
            machine.Tick(0.38f); // 0.797 s into Attack1, 0.003 s before the window closes

            machine.PressAttack();

            Assert.AreEqual(Attack2, machine.State);
        }

        [Test]
        public void PressBeforeWindowOpensInRecoveryIsBuffered()
        {
            var attack1 = TestTimings.Attack1.WithChain(36, 48); // opens 0.60 s in, 0.183 s into the recovery
            var (machine, log) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();
            machine.Tick(0.45f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.PressAttack();
            Assert.IsTrue(machine.HasBufferedPress);
            Assert.AreEqual(Recovery1, machine.State, "the press waits for the window");

            machine.Tick(0.17f);

            Assert.AreEqual(Attack2, machine.State);
            Assert.AreEqual(0.02f, machine.Elapsed, Tolerance, "Attack2 started at exactly 0.60 s");
            CollectionAssert.AreEqual(new[] { 1, 2 }, log.AttackSteps);
        }

        [Test]
        public void PressTooEarlyInRecoveryBeforeWindowIsIgnored()
        {
            var attack1 = TestTimings.Attack1.WithChain(48, 60); // 0.80-1.0 s
            var (machine, log) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();
            machine.Tick(0.45f); // 0.35 s before the window opens, and the buffer is 0.25 s

            machine.PressAttack();

            Assert.IsFalse(machine.HasBufferedPress);
            machine.Tick(2f);
            Assert.AreEqual(Idle, machine.State);
            CollectionAssert.AreEqual(new[] { 1 }, log.AttackSteps);
        }

        [Test]
        public void CancelDuringAttackGoesIdleAndResets()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();
            machine.Tick(0.2f); // Attack2 started at 0.417 s
            Assert.AreEqual(Attack2, machine.State);

            Assert.IsTrue(machine.TryCancel());

            Assert.AreEqual(Idle, machine.State);
            Assert.IsFalse(machine.IsBusy);

            machine.PressAttack();
            Assert.AreEqual(Attack1, machine.State);
            CollectionAssert.AreEqual(new[] { 1, 2, 1 }, log.AttackSteps);
        }

        [Test]
        public void CancelDuringRecoveryGoesIdle()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.417f);
            machine.Tick(0.45f);
            Assert.AreEqual(Recovery1, machine.State);

            Assert.IsTrue(machine.TryCancel());
            Assert.AreEqual(Idle, machine.State);

            int changesAfterCancel = log.To.Count;
            machine.Tick(2f);
            Assert.AreEqual(changesAfterCancel, log.To.Count, "the rest of the recovery does not play");
        }

        [Test]
        public void CancelClearsBufferedPress()
        {
            var (machine, log) = Create();
            machine.PressAttack();
            machine.Tick(0.417f);
            machine.Tick(0.817f);
            machine.PressAttack();
            Assert.IsTrue(machine.HasBufferedPress);

            Assert.IsTrue(machine.TryCancel());
            machine.Tick(1f);

            Assert.IsFalse(machine.HasBufferedPress);
            Assert.AreEqual(Idle, machine.State);
            CollectionAssert.AreEqual(new[] { 1 }, log.AttackSteps);
        }

        [Test]
        public void CancelWhileIdleDoesNothing()
        {
            var (machine, log) = Create();

            Assert.IsTrue(machine.TryCancel());

            Assert.AreEqual(Idle, machine.State);
            Assert.AreEqual(0, log.To.Count, "no state change is raised");
        }

        // ---- Cancel windows ----

        [Test]
        public void CancelRefusedOutsideTheCancelWindow()
        {
            // Attack3's only Cancel window is its recovery (frames 45-100).
            var attack3 = TestTimings.Attack3.WithCancel((45, 100));
            var (machine, log) = Create(TestTimings.With(attack3: attack3));
            ChainToAttack3(machine);
            machine.Tick(0.1f); // frame 6 of Attack3: startup
            Assert.AreEqual(Attack3, machine.State);

            Assert.IsFalse(machine.CanCancel);
            Assert.IsFalse(machine.TryCancel());

            Assert.AreEqual(Attack3, machine.State, "the move continues");
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, log.AttackSteps);
        }

        [Test]
        public void CancelAcceptedOnceTheCancelWindowOpens()
        {
            var attack3 = TestTimings.Attack3.WithCancel((45, 100));
            var (machine, _) = Create(TestTimings.With(attack3: attack3));
            ChainToAttack3(machine);
            machine.Tick(0.76f); // 0.76 s = frame 45.6, so the recovery has begun
            Assert.AreEqual(Recovery3, machine.State);

            Assert.IsTrue(machine.TryCancel());

            Assert.AreEqual(Idle, machine.State);
        }

        [Test]
        public void ForceEndIgnoresCancelWindows()
        {
            var attack1 = TestTimings.Attack1.WithCancel();
            var (machine, _) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();
            machine.Tick(0.1f);
            Assert.IsFalse(machine.TryCancel());

            machine.ForceEnd();

            Assert.AreEqual(Idle, machine.State);
        }

        [Test]
        public void CancelWindowIsMeasuredFromTheStartOfTheMoveThroughItsRecovery()
        {
            // Window from frame 30: Attack1's attack state ends at frame 25, so frame 30 is 5 frames into the recovery.
            var attack1 = TestTimings.Attack1.WithCancel((30, 80));
            var (machine, _) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();
            machine.Tick(25f / 60f + 4f / 60f); // frame 29
            Assert.AreEqual(Recovery1, machine.State);
            Assert.IsFalse(machine.CanCancel);

            machine.Tick(2f / 60f); // frame 31

            Assert.IsTrue(machine.CanCancel);
        }

        [Test]
        public void CancelWhileIdleIsAcceptedWithoutEffect()
        {
            var (machine, log) = Create(TestTimings.With(attack1: TestTimings.Attack1.WithCancel()));

            Assert.IsTrue(machine.TryCancel());

            Assert.AreEqual(Idle, machine.State);
            Assert.AreEqual(0, log.To.Count);
        }

        [Test]
        public void Attack3PressAtFrameFiftyFallsInRecoveryAndRestartsAttack1()
        {
            // The design table's Attack3: 39 startup, 6 active, 55 recovery. Frame 50 is in the recovery (it starts at 45).
            var attack3 = TestTimings.Step(39, 6, 55, -1, -1, 0.5f, 9);
            var (machine, log) = Create(TestTimings.With(attack3: attack3));
            ChainToAttack3(machine);
            machine.Tick(50f / 60f);
            Assert.AreEqual(Recovery3, machine.State);

            machine.PressAttack();

            Assert.AreEqual(Attack1, machine.State);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1 }, log.AttackSteps);
        }

        // ---- 2.4 Lunge ----

        [TestCase(1f / 60f, 90)]
        [TestCase(1f / 30f, 45)]
        [TestCase(0.25f, 4)]
        public void LungeTotalsConfiguredDistance(float tickSeconds, int ticks)
        {
            var (machine, _) = Create();
            machine.PressAttack();

            float total = 0f;
            for (int i = 0; i < ticks; i++)
            {
                machine.Tick(tickSeconds);
                total += machine.LungeDistanceThisTick;
            }

            Assert.AreEqual(0.3f, total, 1e-5f);
        }

        [Test]
        public void ZeroLungeMovesNothing()
        {
            var attack1 = TestTimings.Attack1.WithLunge(0f, 0);
            var (machine, _) = Create(TestTimings.With(attack1: attack1));
            machine.PressAttack();

            float total = 0f;
            for (int i = 0; i < 30; i++)
            {
                machine.Tick(1f / 60f);
                total += machine.LungeDistanceThisTick;
            }

            Assert.AreEqual(0f, total);
        }

        [Test]
        public void RecoveryHasNoLunge()
        {
            var (machine, _) = Create();
            machine.PressAttack();
            machine.Tick(0.417f);
            Assert.AreEqual(Recovery1, machine.State);

            machine.Tick(0.3f);

            Assert.AreEqual(0f, machine.LungeDistanceThisTick);
        }

        [Test]
        public void ChainedAttacksEachLungeTheirOwnDistance()
        {
            var (machine, _) = Create();
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();

            // One large tick reaches Attack2's start at 0.417 s and spans its whole lunge, so the total is exact.
            machine.Tick(0.25f);

            Assert.AreEqual(0.3f, machine.LungeDistanceThisTick, 1e-5f);
        }

        // ---- helpers ----

        /// <summary>
        /// Presses through Attack1 and Attack2 the quickest way, each press inside the chain window during the
        /// attack state, and returns as Attack3 starts: at Attack1's attack end (0.417 s) plus Attack2's (0.55 s).
        /// </summary>
        private static void ChainToAttack3(ComboStateMachine machine)
        {
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();
            machine.Tick(0.30f);
            machine.PressAttack();
            machine.Tick((25f + 33f) / 60f - 0.60f);
        }

        private static (ComboStateMachine machine, EventLog log) Create(ComboTimings timings = null)
        {
            var machine = new ComboStateMachine(timings ?? TestTimings.Default());
            return (machine, new EventLog(machine));
        }

        private sealed class EventLog
        {
            public readonly List<ComboState> From = new List<ComboState>();
            public readonly List<ComboState> To = new List<ComboState>();
            public readonly List<int> AttackSteps = new List<int>();

            public EventLog(ComboStateMachine machine)
            {
                machine.StateChanged += (from, to) =>
                {
                    From.Add(from);
                    To.Add(to);
                };
                machine.AttackStarted += AttackSteps.Add;
            }
        }
    }
}
