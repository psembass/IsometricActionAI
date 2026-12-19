using System.Collections.Generic;
using Game.Combat.Moves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat.Moves
{
    /// <summary>EditMode coverage for the "Invalid move data is rejected" requirement.</summary>
    public sealed class MoveValidatorTests
    {
        // Windows are given as frames and stored as the phase points that resolve to them.
        private static MoveData Valid(params (MoveWindowType type, int start, int end)[] windows)
        {
            var move = new MoveData
            {
                startupFrames = 14,
                activeFrames = 3,
                recoveryFrames = 61,
            };
            foreach ((MoveWindowType type, int start, int end) in windows)
            {
                move.windows.Add(MoveWindow.FromFrames(move, type, start, end));
            }

            return move;
        }

        private static void AssertRejected(MoveData move, string field)
        {
            string error = MoveValidator.Validate("Attack1", move);

            Assert.IsNotNull(error, "move should be rejected");
            StringAssert.Contains("Attack1", error);
            StringAssert.Contains(field, error);
        }

        [Test]
        public void ValidMoveWithWindowsIsAccepted()
        {
            MoveData move = Valid(
                (MoveWindowType.Hit, 14, 17),
                (MoveWindowType.Chain, 12, 54),
                (MoveWindowType.Cancel, 0, 78));

            Assert.IsNull(MoveValidator.Validate("Attack1", move));
        }

        [Test]
        public void NegativeStartupIsRejected()
        {
            MoveData move = Valid();
            move.startupFrames = -1;
            AssertRejected(move, "startupFrames");
        }

        [Test]
        public void NegativeActiveIsRejected()
        {
            MoveData move = Valid();
            move.activeFrames = -1;
            AssertRejected(move, "activeFrames");
        }

        [Test]
        public void NegativeRecoveryIsRejected()
        {
            MoveData move = Valid();
            move.recoveryFrames = -1;
            AssertRejected(move, "recoveryFrames");
        }

        [Test]
        public void ZeroStartupIsRejected()
        {
            MoveData move = Valid();
            move.startupFrames = 0;
            AssertRejected(move, "startupFrames");
        }

        [Test]
        public void ZeroRecoveryIsRejected()
        {
            MoveData move = Valid();
            move.recoveryFrames = 0;
            AssertRejected(move, "recoveryFrames");
        }

        [Test]
        public void NegativeHitstopIsRejected()
        {
            MoveData move = Valid();
            move.hitstopFrames = -1;
            AssertRejected(move, "hitstopFrames");
        }

        [Test]
        public void ZeroActiveWithHitWindowIsRejected()
        {
            MoveData move = Valid((MoveWindowType.Hit, 14, 14));
            move.activeFrames = 0;
            AssertRejected(move, "activeFrames");
        }

        [Test]
        public void ZeroActiveWithoutHitWindowIsAccepted()
        {
            MoveData move = Valid((MoveWindowType.Chain, 12, 54));
            move.activeFrames = 0;

            Assert.IsNull(MoveValidator.Validate("Attack1", move));
        }

        [Test]
        public void WindowStartingAfterItsEndIsRejected()
        {
            AssertRejected(Valid((MoveWindowType.Chain, 30, 20)), "Chain window start");
        }

        [Test]
        public void WindowWithNegativeStartIsRejected()
        {
            AssertRejected(Valid((MoveWindowType.Cancel, -1, 20)), "Cancel window start position");
        }

        [Test]
        public void WindowEndingPastTheLastFrameIsRejected()
        {
            // 14 + 3 + 61 = 78 frames, so an end of 80 is past the move.
            AssertRejected(Valid((MoveWindowType.Chain, 12, 80)), "Chain window end position");
        }

        [Test]
        public void WindowEndingExactlyAtTheLastFrameIsAccepted()
        {
            Assert.IsNull(MoveValidator.Validate("Attack1", Valid((MoveWindowType.Cancel, 0, 78))));
        }

        [Test]
        public void HitWindowStartingBeforeActiveIsRejected()
        {
            // Active is frames 14-17; the window runs 12-17.
            AssertRejected(Valid((MoveWindowType.Hit, 12, 17)), "Hit window start (frame 12)");
        }

        [Test]
        public void HitWindowEndingAfterActiveIsRejected()
        {
            AssertRejected(Valid((MoveWindowType.Hit, 14, 18)), "Hit window end (frame 18)");
        }

        [Test]
        public void FirstHitWindowNotOnFirstActiveFrameIsRejected()
        {
            AssertRejected(Valid((MoveWindowType.Hit, 15, 17)), "start (frame 15)");
        }

        [Test]
        public void NullMoveIsRejectedWithItsName()
        {
            StringAssert.Contains("Attack1", MoveValidator.Validate("Attack1", null));
        }
    }
}
