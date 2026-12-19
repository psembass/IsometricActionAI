using Game.Combat;
using Game.Combat.Moves;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat.Moves
{
    /// <summary>EditMode coverage for phase points: resolution, the frame round trip and "Windows follow phase length changes".</summary>
    public sealed class MovePointTests
    {
        private static MoveData Move(int startup, int active, int recovery) => new MoveData
        {
            startupFrames = startup,
            activeFrames = active,
            recoveryFrames = recovery,
        };

        [Test]
        public void PointsResolveInsideTheirPhase()
        {
            MoveData move = Move(12, 10, 40);

            Assert.AreEqual(0, MovePoint.MoveStart.Resolve(move));
            Assert.AreEqual(6, new MovePoint(MovePointPhase.Startup, 0.5f).Resolve(move));
            Assert.AreEqual(12, new MovePoint(MovePointPhase.Active, 0f).Resolve(move));
            Assert.AreEqual(22, new MovePoint(MovePointPhase.Active, 1f).Resolve(move));
            Assert.AreEqual(42, new MovePoint(MovePointPhase.Recovery, 0.5f).Resolve(move));
            Assert.AreEqual(62, MovePoint.MoveEnd.Resolve(move));
        }

        [Test]
        public void PhaseBoundariesResolveToTheSameFrame()
        {
            MoveData move = Move(12, 10, 40);

            Assert.AreEqual(new MovePoint(MovePointPhase.Startup, 1f).Resolve(move), new MovePoint(MovePointPhase.Active, 0f).Resolve(move));
            Assert.AreEqual(new MovePoint(MovePointPhase.Active, 1f).Resolve(move), new MovePoint(MovePointPhase.Recovery, 0f).Resolve(move));
        }

        [Test]
        public void HalvesRoundUp()
        {
            // 0.5 × 11 = 5.5 frames → 6.
            Assert.AreEqual(18, new MovePoint(MovePointPhase.Active, 0.5f).Resolve(Move(12, 11, 40)));
        }

        [Test]
        public void PointInAZeroLengthPhaseIsItsStart()
        {
            Assert.AreEqual(12, new MovePoint(MovePointPhase.Active, 0.7f).Resolve(Move(12, 0, 40)));
        }

        [Test]
        public void EveryFrameRoundTrips()
        {
            MoveData move = Move(39, 48, 135);
            for (int frame = 0; frame <= move.TotalFrames; frame++)
            {
                Assert.AreEqual(frame, MovePoint.AtFrame(move, frame, false).Resolve(move), $"start {frame}");
                Assert.AreEqual(frame, MovePoint.AtFrame(move, frame, true).Resolve(move), $"end {frame}");
            }
        }

        [Test]
        public void BoundaryStartGoesToTheLaterPhaseAndEndToTheEarlier()
        {
            MoveData move = Move(12, 11, 47);

            Assert.AreEqual(new MovePoint(MovePointPhase.Active, 0f), MovePoint.AtFrame(move, 12, false));
            Assert.AreEqual(new MovePoint(MovePointPhase.Active, 1f), MovePoint.AtFrame(move, 23, true));
            Assert.AreEqual(MovePoint.MoveEnd, MovePoint.AtFrame(move, 70, true));
        }

        [Test]
        public void FrameOutsideTheMoveGivesAnInvalidPoint()
        {
            MoveData move = Move(14, 3, 61);

            Assert.IsFalse(MovePoint.AtFrame(move, 80, true).IsValid);
            Assert.IsFalse(MovePoint.AtFrame(move, -1, false).IsValid);
            Assert.IsTrue(MovePoint.AtFrame(move, 78, true).IsValid);
        }

        [Test]
        public void FasterStartupKeepsTheHitWindowOnTheActivePhase()
        {
            MoveData move = Move(12, 11, 47);
            move.windows.Add(MoveWindow.Phase(MoveWindowType.Hit, MovePointPhase.Active));

            move.startupFrames = 8;

            MoveWindowFrames hit = MoveTimeline.WindowFrames(move, move.windows[0]);
            Assert.AreEqual(8, hit.startFrame);
            Assert.AreEqual(19, hit.endFrame);
            Assert.IsNull(MoveValidator.Validate("N1", move));
        }

        [Test]
        public void FasterRecoveryKeepsTheChainEndOnItsPose()
        {
            MoveData move = Move(12, 11, 40);
            move.windows.Add(MoveWindow.Between(MoveWindowType.Chain,
                new MovePoint(MovePointPhase.Active, 0f), new MovePoint(MovePointPhase.Recovery, 0.75f)));
            Assert.AreEqual(53, MoveTimeline.WindowFrames(move, move.windows[0]).endFrame);

            move.recoveryFrames = 20;

            MoveWindowFrames chain = MoveTimeline.WindowFrames(move, move.windows[0]);
            Assert.AreEqual(12, chain.startFrame);
            Assert.AreEqual(38, chain.endFrame);
        }

        [Test]
        public void WindowPositionOutsideZeroToOneIsRejected()
        {
            MoveData move = Move(14, 3, 61);
            move.windows.Add(MoveWindow.Between(MoveWindowType.Chain, MovePoint.MoveStart, new MovePoint(MovePointPhase.Recovery, 1.2f)));

            string error = MoveValidator.Validate("N2", move);

            StringAssert.Contains("N2", error);
            StringAssert.Contains("Chain window end position", error);
        }

        [Test]
        public void LungeFollowsAFasterStartup()
        {
            MoveData move = Move(12, 11, 47);
            move.windows.Add(MoveWindow.Phase(MoveWindowType.Hit, MovePointPhase.Active));
            var step = new AttackStepConfig(move, 0.3f, 6, new AttackHitConfig(10, Vector3.zero, Vector3.one));
            Assert.AreEqual(new MovePoint(MovePointPhase.Startup, 0.5f), step.lungeEnd);

            move.startupFrames = 8;

            Assert.AreEqual(4, step.LungeFrames);
        }

        [Test]
        public void EndTurnStartFollowsAShorterActivePhase()
        {
            MoveData move = Move(34, 15, 55);
            var step = new AttackStepConfig(move, 0f, 0, new AttackHitConfig(10, Vector3.zero, Vector3.one))
            {
                endTurnDegrees = 180f,
                endTurnFrom = new MovePoint(MovePointPhase.Recovery, 0f),
            };
            Assert.AreEqual(49, step.EndTurnFromFrame);

            move.activeFrames = 10;

            Assert.AreEqual(44, step.EndTurnFromFrame);
        }
    }
}
