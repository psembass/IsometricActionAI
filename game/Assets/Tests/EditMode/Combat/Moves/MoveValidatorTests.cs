using System.Collections.Generic;
using Game.Combat.Moves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat.Moves
{
    /// <summary>EditMode coverage for the "Invalid move data is rejected" requirement.</summary>
    public sealed class MoveValidatorTests
    {
        private static MoveData Valid(params MoveWindow[] windows)
        {
            return new MoveData
            {
                startupFrames = 14,
                activeFrames = 3,
                recoveryFrames = 61,
                windows = new List<MoveWindow>(windows),
            };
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
                new MoveWindow(MoveWindowType.Hit, 14, 17),
                new MoveWindow(MoveWindowType.Chain, 12, 54),
                new MoveWindow(MoveWindowType.Cancel, 0, 78));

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
            MoveData move = Valid(new MoveWindow(MoveWindowType.Hit, 14, 14));
            move.activeFrames = 0;
            AssertRejected(move, "activeFrames");
        }

        [Test]
        public void ZeroActiveWithoutHitWindowIsAccepted()
        {
            MoveData move = Valid(new MoveWindow(MoveWindowType.Chain, 12, 54));
            move.activeFrames = 0;

            Assert.IsNull(MoveValidator.Validate("Attack1", move));
        }

        [Test]
        public void WindowStartingAfterItsEndIsRejected()
        {
            AssertRejected(Valid(new MoveWindow(MoveWindowType.Chain, 30, 20)), "Chain window startFrame");
        }

        [Test]
        public void WindowWithNegativeStartIsRejected()
        {
            AssertRejected(Valid(new MoveWindow(MoveWindowType.Cancel, -1, 20)), "Cancel window startFrame");
        }

        [Test]
        public void WindowEndingPastTheLastFrameIsRejected()
        {
            // 14 + 3 + 61 = 78 frames, so an end of 80 is past the move.
            AssertRejected(Valid(new MoveWindow(MoveWindowType.Chain, 12, 80)), "Chain window endFrame");
        }

        [Test]
        public void WindowEndingExactlyAtTheLastFrameIsAccepted()
        {
            Assert.IsNull(MoveValidator.Validate("Attack1", Valid(new MoveWindow(MoveWindowType.Cancel, 0, 78))));
        }

        [Test]
        public void HitWindowStartingBeforeActiveIsRejected()
        {
            // Active is frames 14-17; the window runs 12-17.
            AssertRejected(Valid(new MoveWindow(MoveWindowType.Hit, 12, 17)), "Hit window startFrame");
        }

        [Test]
        public void HitWindowEndingAfterActiveIsRejected()
        {
            AssertRejected(Valid(new MoveWindow(MoveWindowType.Hit, 14, 18)), "Hit window endFrame");
        }

        [Test]
        public void FirstHitWindowNotOnFirstActiveFrameIsRejected()
        {
            AssertRejected(Valid(new MoveWindow(MoveWindowType.Hit, 15, 17)), "startFrame");
        }

        [Test]
        public void NullMoveIsRejectedWithItsName()
        {
            StringAssert.Contains("Attack1", MoveValidator.Validate("Attack1", null));
        }
    }
}
