using System;
using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the air-combo change on the combo state machine and timings. Uses the default
    /// <see cref="ComboTreeConfig"/> (design D6): AirAttack1 19 + 26 frames, hit 10–19, chain 10–45;
    /// AirAttack2 24 + 28 frames, hit 14–24, chain 14–52. Buffer 15 frames.
    /// </summary>
    public sealed class AirComboTests
    {
        private const int Air1 = ComboTimings.AirAttack1Step;
        private const int Air2 = ComboTimings.AirAttack2Step;

        private ComboTreeConfig _config;
        private ComboTimings _timings;
        private ComboStateMachine _machine;
        private int _plunges;
        private List<string> _events;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ComboTreeConfig>();
            _timings = _config.ToTimings();
            _machine = new ComboStateMachine(_timings);
            _plunges = 0;
            _events = new List<string>();
            _machine.PlungeRequested += () =>
            {
                _plunges++;
                _events.Add("plunge");
            };
            _machine.StateChanged += (from, to) => _events.Add(to.Phase.ToString());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        private static ComboState Attack(int step) => new ComboState(ComboPhase.Attack, step);

        private static ComboState Recovery(int step) => new ComboState(ComboPhase.Recovery, step);

        private void Frames(int count) => _machine.Tick(count / 60f);

        private void PressN() => _machine.PressAttack(AttackButton.Normal);

        private void PressS() => _machine.PressAttack(AttackButton.Strong);

        [Test]
        public void DefaultAirMovesAreValidChainMoves()
        {
            Assert.IsNull(_timings.Validate());
            Assert.IsTrue(_timings.HasAirCombo);
            Assert.AreEqual(Air2, _timings.Successor(Air1, AttackButton.Normal));
            Assert.AreEqual(ComboTimings.PlungeStep, _timings.Successor(Air1, AttackButton.Strong));
            Assert.AreEqual(ComboTimings.PlungeStep, _timings.Successor(Air2, AttackButton.Normal));
            Assert.AreEqual(ComboTimings.PlungeStep, _timings.Successor(Air2, AttackButton.Strong));
            Assert.AreEqual("AirAttack1", _timings.MoveName(Air1));
            Assert.AreEqual("AirAttack2", _timings.MoveName(Air2));
        }

        [Test]
        public void DefaultAirFrameData()
        {
            AssertFrames(Air1, 10, 9, 26);
            AssertFrames(Air2, 14, 10, 28);
        }

        private void AssertFrames(int step, int startup, int active, int recovery)
        {
            var move = _timings.GetStep(step).move;
            Assert.AreEqual(startup, move.startupFrames, _timings.MoveName(step) + " startup");
            Assert.AreEqual(active, move.activeFrames, _timings.MoveName(step) + " active");
            Assert.AreEqual(recovery, move.recoveryFrames, _timings.MoveName(step) + " recovery");
        }

        [Test]
        public void NoGroundOpenerReachesTheAirMoves()
        {
            PressN();
            Assert.AreEqual(Attack(1), _machine.State);
            Assert.AreNotEqual(Air1, _timings.Opener(AttackButton.Strong));
        }

        [Test]
        public void StartAirAttackStartsAirAttack1()
        {
            _machine.StartAirAttack();
            Assert.AreEqual(Attack(Air1), _machine.State);
        }

        [Test]
        public void ThreeNormalPressesGiveTwoAirAttacksThenThePlunge()
        {
            _machine.StartAirAttack();
            Frames(10);
            PressN();
            Assert.AreEqual(Attack(Air1), _machine.State, "a press in the active phase waits for its end");
            Frames(9);
            Assert.AreEqual(Attack(Air2), _machine.State, "N in AirAttack1's chain window, at its active end (19)");

            Frames(14);
            PressN();
            Assert.AreEqual(0, _plunges);
            Frames(10);
            Assert.AreEqual(1, _plunges, "N in AirAttack2's chain window requests the plunge at its active end (24)");
            Assert.AreEqual(ComboState.Idle, _machine.State, "the dive is mobility's, so the combo goes idle");
        }

        [Test]
        public void ThePlungeRequestComesBeforeTheIdleChange()
        {
            _machine.StartAirAttack();
            Frames(10);
            PressS();
            _events.Clear();
            Frames(9); // AirAttack1's active phase ends
            CollectionAssert.AreEqual(new[] { "plunge", "Idle" }, _events);
        }

        [Test]
        public void StrongPressDuringAirAttack1StartupPlungesWhenItsActivePhaseEnds()
        {
            _machine.StartAirAttack();
            Frames(2);
            PressS();
            Assert.AreEqual(0, _plunges, "buffered until the window opens");
            Assert.IsTrue(_machine.HasBufferedPress);

            Frames(8);
            Assert.AreEqual(0, _plunges, "the window opens at frame 10, but the active phase runs to 19");
            Frames(9);
            Assert.AreEqual(1, _plunges, "at frame 19");
            Assert.AreEqual(ComboState.Idle, _machine.State);
        }

        [Test]
        public void LastButtonWinsInTheAir()
        {
            _machine.StartAirAttack();
            Frames(2);
            PressS();
            PressN();
            Frames(17); // AirAttack1's active phase ends at frame 19
            Assert.AreEqual(0, _plunges);
            Assert.AreEqual(Attack(Air2), _machine.State);
        }

        [Test]
        public void AirAttack1AloneEndsInIdle()
        {
            _machine.StartAirAttack();
            Frames(19);
            Assert.AreEqual(Recovery(Air1), _machine.State);
            Frames(26);
            Assert.AreEqual(ComboState.Idle, _machine.State);
            Assert.AreEqual(0, _plunges);
        }

        [Test]
        public void LatePressAfterAirAttack1ChainWindowNeverRestartsAGroundCombo()
        {
            var timings = TreeWithAir1Chain(10, 30);
            var machine = new ComboStateMachine(timings);
            machine.StartAirAttack();
            machine.Tick(40 / 60f);
            Assert.AreEqual(Recovery(Air1), machine.State);

            machine.PressAttack(AttackButton.Normal);
            Assert.IsFalse(machine.HasBufferedPress, "no restart buffer for air moves");
            machine.Tick(5 / 60f);
            Assert.AreEqual(ComboState.Idle, machine.State, "nothing starts when AirAttack1 ends");
        }

        private ComboTimings TreeWithAir1Chain(int start, int end)
        {
            AttackStepConfig Get(int s) => s == Air1 ? _timings.GetStep(s).Clone().WithChain(start, end) : _timings.GetStep(s);
            return ComboTimings.CreateTree(
                Get(1), Get(2), Get(3), Get(ComboTimings.N4Step), Get(ComboTimings.StrongStep),
                Get(ComboTimings.NsStep), Get(ComboTimings.NnsStep), Get(ComboTimings.NnnsStep),
                _timings.InputBufferFrames, _timings.AttackCrossfadeFrames, _timings.RecoveryCrossfadeFrames,
                _timings.ExitCrossfadeFrames, Get(ComboTimings.DashAttackStep), Get(ComboTimings.PlungeStep),
                Get(Air1), Get(Air2));
        }

        [Test]
        public void AirMoveWithoutAChainWindowIsRejected()
        {
            ComboTimings timings = TreeWithAir1Chain(-1, -1);
            StringAssert.Contains("AirAttack1 must have exactly one Chain window", timings.Validate());
        }

        [Test]
        public void TheFallbackHasNoAirMoves()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                ComboTimings linear = config.ToTimings();
                Assert.IsFalse(linear.HasAirCombo);
                var machine = new ComboStateMachine(linear);
                machine.StartAirAttack();
                Assert.AreEqual(ComboState.Idle, machine.State);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void OnlyOneAirAttackIsRejected()
        {
            AttackStepConfig Get(int s) => _timings.GetStep(s);
            Assert.Throws<ArgumentException>(() => ComboTimings.CreateTree(
                Get(1), Get(2), Get(3), Get(ComboTimings.N4Step), Get(ComboTimings.StrongStep),
                Get(ComboTimings.NsStep), Get(ComboTimings.NnsStep), Get(ComboTimings.NnnsStep),
                15, 3, 6, 9, null, null, Get(Air1), null));
        }

        [Test]
        public void AirAttacksHitOnce()
        {
            _machine.StartAirAttack();
            Frames(10);
            Assert.AreEqual(Air1, _machine.HitStepThisTick);
            Assert.IsTrue(_machine.IsHitWindowOpen);
            Frames(9);
            Assert.IsFalse(_machine.IsHitWindowOpen);
        }
    }
}
