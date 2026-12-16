using Game.Combat;
using Game.Combat.Moves;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    public sealed class ComboConfigTests
    {
        [Test]
        public void DefaultConfigProducesValidTimings()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                Assert.IsNull(config.ToTimings().Validate());
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void DefaultMovesMatchTheDesignTable()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                ComboTimings timings = config.ToTimings();

                AssertMove(timings.GetStep(1), 14, 9, 55, 14, 17, 12, 54, 6, 30);
                AssertMove(timings.GetStep(2), 14, 13, 58, 14, 17, 15, 60, 6, 30);
                AssertMove(timings.GetStep(3), 39, 6, 55, 39, 44, -1, -1, 9, 48);
                AssertMove(timings.DashAttack, 9, 9, 48, 9, 18, -1, -1, 12, 0);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void DefaultMovesHaveACancelWindowOverTheWholeMoveAndNoHitstop()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                ComboTimings timings = config.ToTimings();
                for (int step = 1; step <= ComboTimings.LastStep; step++)
                {
                    if (!timings.HasStep(step))
                    {
                        continue;
                    }

                    MoveData move = timings.GetStep(step).move;

                    Assert.IsTrue(MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Cancel, out MoveWindowFrames cancel), $"step {step}");
                    Assert.AreEqual(0, cancel.startFrame, $"step {step}");
                    Assert.AreEqual(move.TotalFrames, cancel.endFrame, $"step {step}");
                    Assert.AreEqual(0, move.hitstopFrames, $"step {step}");
                }
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void DefaultHitboxesMatchTheDesign()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                ComboTimings timings = config.ToTimings();
                AttackHitConfig hit1 = timings.GetStep(1).hit;

                Assert.AreEqual(10, hit1.damage);
                Assert.AreEqual(new Vector3(0f, 1f, 1.0f), hit1.hitboxCenter);
                Assert.AreEqual(new Vector3(1.6f, 1.2f, 1.4f), hit1.hitboxSize);
                Assert.AreEqual(10, timings.GetStep(2).hit.damage);
                Assert.AreEqual(25, timings.GetStep(3).hit.damage);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void DefaultBufferAndCrossfadesMatchTheOldSeconds()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                ComboTimings timings = config.ToTimings();

                Assert.AreEqual(15, timings.InputBufferFrames);
                Assert.AreEqual(3, timings.AttackCrossfadeFrames);
                Assert.AreEqual(6, timings.RecoveryCrossfadeFrames);
                Assert.AreEqual(9, timings.ExitCrossfadeFrames);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        private static void AssertMove(
            AttackStepConfig step, int startup, int active, int recovery, int hitStart, int hitEnd,
            int chainStart, int chainEnd, int lungeFrames, int stunFrames)
        {
            Assert.AreEqual(startup, step.move.startupFrames, "startup");
            Assert.AreEqual(active, step.move.activeFrames, "active");
            Assert.AreEqual(recovery, step.move.recoveryFrames, "recovery");
            Assert.IsTrue(MoveTimeline.TryGetFirstWindow(step.move, MoveWindowType.Hit, out MoveWindowFrames hit), "Hit window");
            Assert.AreEqual(hitStart, hit.startFrame, "hit start");
            Assert.AreEqual(hitEnd, hit.endFrame, "hit end");
            bool hasChain = MoveTimeline.TryGetFirstWindow(step.move, MoveWindowType.Chain, out MoveWindowFrames chain);
            Assert.AreEqual(chainStart >= 0, hasChain, "has Chain window");
            if (hasChain)
            {
                Assert.AreEqual(chainStart, chain.startFrame, "chain start");
                Assert.AreEqual(chainEnd, chain.endFrame, "chain end");
            }

            Assert.AreEqual(lungeFrames, step.LungeFrames, "lunge frames");
            Assert.AreEqual(stunFrames, step.stunFrames, "stun frames");
        }
    }
}
