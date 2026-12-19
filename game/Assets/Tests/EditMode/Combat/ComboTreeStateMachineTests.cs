using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the branching-combo change: the two-button combo tree on the state machine. Uses
    /// the default <see cref="ComboTreeConfig"/> (frame data of design D9): N1 23 + 47 frames, chain 12–53;
    /// N2 24 + 40, chain 13–54; N3 14 + 36, chain 9–44; N4 14 + 36; S 54 + 61; NS 49 + 55, hits 34–41 and
    /// 41–49, turns 180° from frame 49; NNS 49 + 68; NNNS 67 + 35, hits 19–29 and 58–67. Buffer 15 frames.
    /// </summary>
    public sealed class ComboTreeStateMachineTests
    {
        private static readonly ComboState Idle = ComboState.Idle;

        private ComboTreeConfig _config;
        private ComboTimings _timings;
        private ComboStateMachine _machine;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ComboTreeConfig>();
            _timings = _config.ToTimings();
            _machine = new ComboStateMachine(_timings);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        private static ComboState Attack(int step) => new ComboState(ComboPhase.Attack, step);

        private static ComboState Recovery(int step) => new ComboState(ComboPhase.Recovery, step);

        /// <summary>Advances <paramref name="count"/> 60 fps frames in one tick, so boundaries land on exact frames.</summary>
        private void Frames(int count)
        {
            _machine.Tick(count / 60f);
        }

        private void PressN() => _machine.PressAttack(AttackButton.Normal);

        private void PressS() => _machine.PressAttack(AttackButton.Strong);

        [Test]
        public void DefaultTreeConfigIsValid()
        {
            Assert.IsNull(_timings.Validate());
            Assert.IsTrue(_timings.IsTree);
            Assert.IsFalse(_timings.EnderRecoveryCuts);
        }

        [Test]
        public void FourNormalAttacks()
        {
            PressN();
            Assert.AreEqual(Attack(1), _machine.State);
            Frames(23);
            PressN();
            Assert.AreEqual(Attack(2), _machine.State);
            Frames(24);
            PressN();
            Assert.AreEqual(Attack(3), _machine.State);
            Frames(14);
            PressN();
            Assert.AreEqual(Attack(ComboTimings.N4Step), _machine.State);
        }

        [Test]
        public void StrongFinisherAfterThreeNormalAttacks()
        {
            PressN();
            Frames(23);
            PressN();
            Frames(24);
            PressN();
            Frames(14);
            PressS();

            Assert.AreEqual(Attack(ComboTimings.NnnsStep), _machine.State);
        }

        [Test]
        public void StrongFinisherAfterTwoNormalAttacks()
        {
            PressN();
            Frames(23);
            PressN();
            Frames(24);
            PressS();

            Assert.AreEqual(Attack(ComboTimings.NnsStep), _machine.State);
        }

        [Test]
        public void StrongFinisherAfterOneNormalAttack()
        {
            PressN();
            Frames(23);
            PressS();

            Assert.AreEqual(Attack(ComboTimings.NsStep), _machine.State);
        }

        [Test]
        public void StrongAttackFromIdle()
        {
            PressS();

            Assert.AreEqual(Attack(ComboTimings.StrongStep), _machine.State);
        }

        [Test]
        public void ChainPressDuringTheActivePhaseStartsTheNextAttackWhenItEnds()
        {
            PressN();
            Frames(15); // inside N1's Chain window (12-53) and its active phase (12-23)
            PressN();
            Assert.AreEqual(Attack(1), _machine.State);
            Frames(7);
            Assert.AreEqual(Attack(1), _machine.State);
            Frames(1);
            Assert.AreEqual(Attack(2), _machine.State);
        }

        [Test]
        public void FastPressesDuringTheActivePhaseChainOnlyOnce()
        {
            PressN();
            Frames(13);
            PressN();
            PressN();
            PressN();
            Frames(10); // N1's active phase ends at frame 23
            Assert.AreEqual(Attack(2), _machine.State);
            Assert.IsFalse(_machine.HasBufferedPress);

            Frames(24); // N2 plays its whole attack and goes to its recovery
            Assert.AreEqual(Recovery(2), _machine.State);
        }

        [Test]
        public void LastButtonPressedDuringTheActivePhaseWins()
        {
            PressN();
            Frames(15);
            PressN();
            Frames(2);
            PressS();
            Frames(6);

            Assert.AreEqual(Attack(ComboTimings.NsStep), _machine.State);
        }

        [Test]
        public void ChainIntoFinisherDuringTheRecovery()
        {
            PressN();
            Frames(30); // N1's attack state is 23 frames; its Chain window runs to 53

            Assert.AreEqual(Recovery(1), _machine.State);
            PressS();
            Assert.AreEqual(Attack(ComboTimings.NsStep), _machine.State);
        }

        [Test]
        public void PressingThroughN4DoesNotCutItsRecovery()
        {
            PressN();
            Frames(23);
            PressN();
            Frames(24);
            PressN();
            Frames(14);
            PressN();
            Assert.AreEqual(Attack(ComboTimings.N4Step), _machine.State);

            // N4: 14 attack frames, 36 recovery. Press both buttons through the attack and the first 18 recovery frames.
            for (int frame = 0; frame < 14 + 18; frame++)
            {
                PressN();
                PressS();
                Frames(1);
            }

            Assert.AreEqual(Recovery(ComboTimings.N4Step), _machine.State);
            Assert.IsFalse(_machine.HasBufferedPress);
            Frames(19);
            Assert.AreEqual(Idle, _machine.State);
        }

        [Test]
        public void BufferedRestartAfterStrongFinisher()
        {
            PressN();
            Frames(23);
            PressN();
            Frames(24);
            PressS();
            Assert.AreEqual(Attack(ComboTimings.NnsStep), _machine.State);

            Frames(49 + 68 - 10); // 10 frames before NNS's recovery ends
            Assert.AreEqual(Recovery(ComboTimings.NnsStep), _machine.State);
            PressN();
            Frames(9);
            Assert.AreEqual(Recovery(ComboTimings.NnsStep), _machine.State);
            Frames(1);
            Assert.AreEqual(Attack(1), _machine.State);
        }

        [Test]
        public void BufferedStrongRestartAfterStrongAttack()
        {
            PressS();
            Frames(54 + 61 - 5);
            PressS();
            Frames(5);

            Assert.AreEqual(Attack(ComboTimings.StrongStep), _machine.State);
        }

        [Test]
        public void EarlyStrongPressWithinTheBufferChainsWhenTheWindowOpens()
        {
            PressN();
            Frames(2);
            PressS(); // 10 frames before N1's Chain window opens at 12

            // It fires when N1's active phase ends at frame 23, after the window opened.
            Assert.AreEqual(Attack(1), _machine.State);
            Frames(20);
            Assert.AreEqual(Attack(1), _machine.State);
            Frames(1);
            Assert.AreEqual(Attack(ComboTimings.NsStep), _machine.State);
        }

        [Test]
        public void LastBufferedButtonWins()
        {
            PressN();
            Frames(1);
            PressN();
            Frames(2);
            PressS();
            Frames(20); // fires at frame 23, when N1's active phase ends

            Assert.AreEqual(Attack(ComboTimings.NsStep), _machine.State);
        }

        [Test]
        public void NnnsHitsTwiceFromOnePress()
        {
            var opened = new List<int>();
            var indices = new List<int>();
            var windowIds = new List<int>();
            _machine.HitWindowOpened += step =>
            {
                opened.Add(step);
                indices.Add(_machine.HitIndexThisTick);
                windowIds.Add(_machine.HitWindowIdThisTick);
            };

            PressN();
            Frames(23);
            PressN();
            Frames(24);
            PressN();
            Frames(14);
            PressS();
            opened.Clear();
            indices.Clear();
            windowIds.Clear();
            int swing = _machine.SwingId;

            Frames(25); // first window 19–29
            Assert.IsTrue(_machine.IsHitWindowOpen);
            Frames(10);
            Assert.IsFalse(_machine.IsHitWindowOpen, "closed between the two hits");
            Frames(25); // second window 58–67
            Assert.IsTrue(_machine.IsHitWindowOpen);
            Assert.AreEqual(1, _machine.HitIndexThisTick);
            Assert.AreEqual(swing, _machine.HitSwingIdThisTick, "both hits belong to the same attack swing");

            CollectionAssert.AreEqual(new[] { ComboTimings.NnnsStep, ComboTimings.NnnsStep }, opened);
            CollectionAssert.AreEqual(new[] { 0, 1 }, indices);
            Assert.AreNotEqual(windowIds[0], windowIds[1], "each hit window is its own swing for hit detection");
        }

        [Test]
        public void NsLeavesThePlayerFacingBackward()
        {
            var turns = new List<float>();
            bool endedWithTurn = false;
            _machine.MoveEndTurn += degrees => turns.Add(degrees);
            _machine.StateChanged += (from, to) =>
            {
                if (to == Idle)
                {
                    endedWithTurn = _machine.EndedWithTurn;
                }
            };

            PressN();
            Frames(23);
            PressS();
            Frames(49 + 54);
            Assert.AreEqual(Recovery(ComboTimings.NsStep), _machine.State);
            CollectionAssert.IsEmpty(turns, "no turn before the move ends");

            Frames(1);
            Assert.AreEqual(Idle, _machine.State);
            CollectionAssert.AreEqual(new[] { 180f }, turns);
            Assert.IsTrue(endedWithTurn);
            Assert.IsFalse(_machine.EndedWithTurn, "only during the state change");
        }

        [Test]
        public void NsCancelledBeforeTheTurnFrameDoesNotTurn()
        {
            var turns = new List<float>();
            _machine.MoveEndTurn += degrees => turns.Add(degrees);

            PressN();
            Frames(23);
            PressS();
            Frames(10); // startup
            Assert.IsTrue(_machine.TryCancel());

            CollectionAssert.IsEmpty(turns);
        }

        [Test]
        public void NsCancelledAfterTheTurnFrameTurnsBeforeTheStateChange()
        {
            var events = new List<string>();
            _machine.MoveEndTurn += degrees => events.Add("turn " + degrees);
            _machine.StateChanged += (from, to) => events.Add(to.ToString());

            PressN();
            Frames(23);
            PressS();
            Frames(55); // into NS's recovery, past frame 49
            events.Clear();
            Assert.IsTrue(_machine.TryCancel());

            CollectionAssert.AreEqual(new[] { "turn 180", "Idle" }, events);
        }

        [Test]
        public void ForceEndAfterTheTurnFrameTurns()
        {
            var turns = new List<float>();
            _machine.MoveEndTurn += degrees => turns.Add(degrees);

            PressN();
            Frames(23);
            PressS();
            Frames(60);
            _machine.ForceEnd();

            CollectionAssert.AreEqual(new[] { 180f }, turns);
        }

        [Test]
        public void StrongPressCutsTheDashAttackRecovery()
        {
            _machine.StartDashAttack();
            Frames(_timings.DashAttack.move.ActiveEndFrame + 1);
            Assert.AreEqual(Recovery(ComboTimings.DashAttackStep), _machine.State);

            PressS();

            Assert.AreEqual(Attack(ComboTimings.StrongStep), _machine.State);
        }

        [Test]
        public void FallbackIgnoresStrongPresses()
        {
            var machine = new ComboStateMachine(TestTimings.Default());

            machine.PressAttack(AttackButton.Strong);

            Assert.AreEqual(Idle, machine.State);
        }

        [Test]
        public void FallbackStillCutsAttack3Recovery()
        {
            var machine = new ComboStateMachine(TestTimings.Default());
            machine.PressAttack();
            machine.Tick(0.3f);
            machine.PressAttack();
            machine.Tick(0.3f);
            machine.PressAttack();
            machine.Tick(0.4f); // Attack3 starts when Attack2's attack state ends
            Assert.AreEqual(Attack(3), machine.State);
            machine.Tick(0.75f + 0.3f);
            Assert.AreEqual(Recovery(3), machine.State);

            machine.PressAttack();

            Assert.AreEqual(Attack(1), machine.State);
        }
    }
}
