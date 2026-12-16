using System.Collections.Generic;
using Game.Combat.Moves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat.Moves
{
    /// <summary>EditMode coverage for the move-timing phase, window and pause requirements.</summary>
    public sealed class MoveTimelineTests
    {
        // Windows are given as frames and stored as the phase points that resolve to them.
        private static MoveData Move(int startup, int active, int recovery, params (MoveWindowType type, int start, int end)[] windows)
        {
            var move = new MoveData
            {
                startupFrames = startup,
                activeFrames = active,
                recoveryFrames = recovery,
            };
            foreach ((MoveWindowType type, int start, int end) in windows)
            {
                move.windows.Add(MoveWindow.FromFrames(move, type, start, end));
            }

            return move;
        }

        private static float F(int frame) => FrameTime.ToSeconds(frame);

        [Test]
        public void PhaseSequenceFollowsTheFrameCounts()
        {
            MoveData move = Move(14, 3, 61);

            Assert.AreEqual(MovePhase.Startup, MoveTimeline.PhaseAt(move, F(0)));
            Assert.AreEqual(MovePhase.Startup, MoveTimeline.PhaseAt(move, F(13)));
            Assert.AreEqual(MovePhase.Active, MoveTimeline.PhaseAt(move, F(14)));
            Assert.AreEqual(MovePhase.Active, MoveTimeline.PhaseAt(move, F(16)));
            Assert.AreEqual(MovePhase.Recovery, MoveTimeline.PhaseAt(move, F(17)));
            Assert.AreEqual(MovePhase.Recovery, MoveTimeline.PhaseAt(move, F(77)));
            Assert.AreEqual(MovePhase.None, MoveTimeline.PhaseAt(move, F(78)));
        }

        [Test]
        public void TimeBeforeTheMoveHasNoPhase()
        {
            Assert.AreEqual(MovePhase.None, MoveTimeline.PhaseAt(Move(14, 3, 61), -0.01f));
        }

        [Test]
        public void ActiveStartsThreeTenthsAfterAnEighteenFrameStartup()
        {
            Assert.AreEqual(0.3f, MoveTimeline.ActiveStartSeconds(Move(18, 4, 20)), 1e-6f);
        }

        [Test]
        public void BoundariesAreInSeconds()
        {
            MoveData move = Move(14, 3, 61);

            Assert.AreEqual(14 / 60f, MoveTimeline.ActiveStartSeconds(move), 1e-6f);
            Assert.AreEqual(17 / 60f, MoveTimeline.RecoveryStartSeconds(move), 1e-6f);
            Assert.AreEqual(78 / 60f, MoveTimeline.TotalSeconds(move), 1e-6f);
        }

        [Test]
        public void LongFrameCrossingActiveCountsAsCurrent()
        {
            MoveData move = Move(14, 3, 61);

            Assert.IsTrue(MoveTimeline.WasPhaseCurrent(move, MovePhase.Active, F(12), F(20)));
            Assert.AreEqual(MovePhase.Recovery, MoveTimeline.PhaseAt(move, F(20)));
        }

        [Test]
        public void PhaseNotReachedByTheUpdateIsNotCurrent()
        {
            MoveData move = Move(14, 3, 61);

            Assert.IsFalse(MoveTimeline.WasPhaseCurrent(move, MovePhase.Active, F(2), F(10)));
            Assert.IsFalse(MoveTimeline.WasPhaseCurrent(move, MovePhase.Active, F(17), F(30)));
            Assert.IsTrue(MoveTimeline.WasPhaseCurrent(move, MovePhase.Active, F(2), F(14)));
        }

        [Test]
        public void ZeroLengthActivePhaseIsNeverCurrent()
        {
            MoveData move = Move(14, 0, 61);

            Assert.IsFalse(MoveTimeline.WasPhaseCurrent(move, MovePhase.Active, F(0), F(40)));
        }

        [Test]
        public void WindowIsOpenFromStartUntilEndExclusive()
        {
            MoveData move = Move(14, 3, 61, (MoveWindowType.Chain, 12, 54));

            Assert.IsFalse(MoveTimeline.IsWindowOpen(move, MoveWindowType.Chain, 0.19f));
            Assert.IsTrue(MoveTimeline.IsWindowOpen(move, MoveWindowType.Chain, 0.2f));
            Assert.IsTrue(MoveTimeline.IsWindowOpen(move, MoveWindowType.Chain, 0.89f));
            Assert.IsFalse(MoveTimeline.IsWindowOpen(move, MoveWindowType.Chain, 0.9f));
        }

        [Test]
        public void WindowIsOnlyOpenForItsOwnType()
        {
            MoveData move = Move(14, 3, 61, (MoveWindowType.Chain, 12, 54));

            Assert.IsFalse(MoveTimeline.IsWindowOpen(move, MoveWindowType.Cancel, F(20)));
        }

        [Test]
        public void WindowSecondsConvertsBothBounds()
        {
            var (start, end) = MoveTimeline.WindowSeconds(new MoveWindowFrames(MoveWindowType.Chain, 12, 54));

            Assert.AreEqual(0.2f, start, 1e-6f);
            Assert.AreEqual(0.9f, end, 1e-6f);
        }

        [Test]
        public void MoveWithoutWindowsNeverOpensOne()
        {
            MoveData move = Move(14, 3, 61);

            foreach (MoveWindowType type in System.Enum.GetValues(typeof(MoveWindowType)))
            {
                Assert.IsFalse(MoveTimeline.IsWindowOpen(move, type, F(15)), type.ToString());
                Assert.IsFalse(MoveTimeline.TryGetFirstWindow(move, type, out _), type.ToString());
            }
        }

        [Test]
        public void FirstWindowIsTheOneThatStartsFirst()
        {
            MoveData move = Move(14, 6, 60,
                (MoveWindowType.Hit, 17, 20),
                (MoveWindowType.Hit, 14, 16));

            Assert.IsTrue(MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindowFrames first));
            Assert.AreEqual(14, first.startFrame);
        }

        [Test]
        public void MoveTimelineIsUnchangedByAPausedGap()
        {
            // The timeline is a pure function of elapsed game time. A pause adds no elapsed time,
            // so frame 8 of a 14-frame startup stays startup and active starts 6 frames later.
            MoveData move = Move(14, 3, 61);

            Assert.AreEqual(MovePhase.Startup, MoveTimeline.PhaseAt(move, F(8)));
            Assert.AreEqual(MovePhase.Startup, MoveTimeline.PhaseAt(move, F(8) + 0f));
            Assert.AreEqual(MovePhase.Active, MoveTimeline.PhaseAt(move, F(8) + F(6)));
        }
    }
}
