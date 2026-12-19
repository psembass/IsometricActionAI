using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Combat.Moves;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the branching-combo change's configuration: the default tree asset, the tree's
    /// successors, and the validation rules for chain moves, extra hits and the end turn.
    /// </summary>
    public sealed class ComboTreeConfigTests
    {
        private ComboTimings _defaults;

        [SetUp]
        public void SetUp()
        {
            var config = ScriptableObject.CreateInstance<ComboTreeConfig>();
            try
            {
                _defaults = config.ToTimings();
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        /// <summary>The default tree with one move changed.</summary>
        private ComboTimings TreeWith(int step, Func<AttackStepConfig, AttackStepConfig> change)
        {
            AttackStepConfig Get(int s) => s == step ? change(_defaults.GetStep(s).Clone()) : _defaults.GetStep(s);
            return ComboTimings.CreateTree(
                Get(1), Get(2), Get(3), Get(ComboTimings.N4Step), Get(ComboTimings.StrongStep),
                Get(ComboTimings.NsStep), Get(ComboTimings.NnsStep), Get(ComboTimings.NnnsStep),
                _defaults.InputBufferFrames, _defaults.AttackCrossfadeFrames, _defaults.RecoveryCrossfadeFrames,
                _defaults.ExitCrossfadeFrames, Get(ComboTimings.DashAttackStep), Get(ComboTimings.PlungeStep),
                Get(ComboTimings.AirAttack1Step), Get(ComboTimings.AirAttack2Step));
        }

        [Test]
        public void DefaultsMatchTheMarkerFrameData()
        {
            Assert.IsNull(_defaults.Validate());
            AssertFrames(1, 12, 11, 47);
            AssertFrames(2, 13, 11, 40);
            AssertFrames(3, 9, 5, 36);
            AssertFrames(ComboTimings.N4Step, 9, 5, 36);
            AssertFrames(ComboTimings.StrongStep, 39, 15, 61);
            AssertFrames(ComboTimings.NsStep, 34, 15, 55);
            AssertFrames(ComboTimings.NnsStep, 39, 10, 68);
            AssertFrames(ComboTimings.NnnsStep, 19, 48, 35);
        }

        private void AssertFrames(int step, int startup, int active, int recovery)
        {
            MoveData move = _defaults.GetStep(step).move;
            string name = _defaults.MoveName(step);
            Assert.AreEqual(startup, move.startupFrames, name + " startup");
            Assert.AreEqual(active, move.activeFrames, name + " active");
            Assert.AreEqual(recovery, move.recoveryFrames, name + " recovery");
        }

        [Test]
        public void TreeSuccessors()
        {
            Assert.AreEqual(1, _defaults.Opener(AttackButton.Normal));
            Assert.AreEqual(ComboTimings.StrongStep, _defaults.Opener(AttackButton.Strong));
            Assert.AreEqual(2, _defaults.Successor(1, AttackButton.Normal));
            Assert.AreEqual(ComboTimings.NsStep, _defaults.Successor(1, AttackButton.Strong));
            Assert.AreEqual(3, _defaults.Successor(2, AttackButton.Normal));
            Assert.AreEqual(ComboTimings.NnsStep, _defaults.Successor(2, AttackButton.Strong));
            Assert.AreEqual(ComboTimings.N4Step, _defaults.Successor(3, AttackButton.Normal));
            Assert.AreEqual(ComboTimings.NnnsStep, _defaults.Successor(3, AttackButton.Strong));

            foreach (int ender in new[] { ComboTimings.N4Step, ComboTimings.StrongStep, ComboTimings.NsStep, ComboTimings.NnsStep, ComboTimings.NnnsStep })
            {
                Assert.IsFalse(_defaults.IsChainMove(ender), _defaults.MoveName(ender) + " is an ender");
            }
        }

        [Test]
        public void LinearFallbackHasNoStrongAttacks()
        {
            ComboTimings linear = TestTimings.Default();

            Assert.IsFalse(linear.IsTree);
            Assert.AreEqual(0, linear.Opener(AttackButton.Strong));
            Assert.AreEqual(2, linear.Successor(1, AttackButton.Normal));
            Assert.AreEqual(3, linear.Successor(2, AttackButton.Normal));
            Assert.AreEqual(0, linear.Successor(3, AttackButton.Normal));
            Assert.AreEqual(0, linear.Successor(1, AttackButton.Strong));
            Assert.IsTrue(linear.EnderRecoveryCuts);
            Assert.AreEqual("Attack1", linear.MoveName(1));
        }

        [Test]
        public void HitValuesMustMatchTheHitWindows()
        {
            ComboTimings timings = TreeWith(ComboTimings.NnnsStep, step =>
            {
                step.extraHits = new List<AttackHitConfig>();
                return step;
            });

            StringAssert.Contains("NNNS has 2 Hit window(s) but 1 configured hit(s)", timings.Validate());
        }

        [Test]
        public void ExtraHitWithoutDamageIsRejected()
        {
            ComboTimings timings = TreeWith(ComboTimings.NsStep, step =>
            {
                step.extraHits = new List<AttackHitConfig> { new AttackHitConfig(0, Vector3.zero, Vector3.one) };
                return step;
            });

            StringAssert.Contains("ns.extraHits[0].damage", timings.Validate());
        }

        [Test]
        public void ChainMoveWithoutChainWindowIsRejected()
        {
            ComboTimings timings = TreeWith(3, step => step.WithChain(-1, -1));

            StringAssert.Contains("N3 must have exactly one Chain window", timings.Validate());
        }

        [Test]
        public void EnderChainWindowIsNotChecked()
        {
            ComboTimings timings = TreeWith(ComboTimings.NnsStep, step => step.WithChain(500, 600));

            Assert.IsNull(timings.Validate());
        }

        [Test]
        public void EndTurnFrameOutsideTheMoveIsRejected()
        {
            ComboTimings timings = TreeWith(ComboTimings.NsStep, step =>
            {
                step.endTurnFrom = new MovePoint(MovePointPhase.Recovery, 2f);
                return step;
            });

            StringAssert.Contains("NS end turn start position", timings.Validate());
        }

        [Test]
        public void NsHitsFrontThenBack()
        {
            AttackStepConfig ns = _defaults.GetStep(ComboTimings.NsStep);

            Assert.AreEqual(2, _defaults.HitWindows(ComboTimings.NsStep).Length);
            Assert.Greater(ns.GetHit(0).hitboxCenter.z, 0f, "first hit in front");
            Assert.Less(ns.GetHit(1).hitboxCenter.z, 0f, "second hit behind");
            Assert.AreEqual(180f, ns.endTurnDegrees);
            Assert.AreEqual(49, ns.EndTurnFromFrame);
        }
    }
}
