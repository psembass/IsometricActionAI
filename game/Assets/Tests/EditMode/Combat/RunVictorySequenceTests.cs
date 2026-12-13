using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for the run-victory delay, cancel and single-restart rules.</summary>
    public sealed class RunVictorySequenceTests
    {
        [Test]
        public void StaysPlayingUntilAllCleared()
        {
            var sequence = new RunVictorySequence(0f);

            sequence.Tick(10f);

            Assert.AreEqual(RunVictoryPhase.Playing, sequence.Phase);
        }

        [Test]
        public void ScreenIsHiddenAt1Point9AndShownAt2()
        {
            var sequence = new RunVictorySequence(2f);
            int shown = 0;
            sequence.Shown += () => shown++;

            sequence.NotifyAllCleared();
            sequence.Tick(1.9f);
            Assert.AreEqual(0, shown);
            Assert.AreEqual(RunVictoryPhase.Waiting, sequence.Phase);

            sequence.Tick(0.1f);
            Assert.AreEqual(1, shown);
            Assert.AreEqual(RunVictoryPhase.Shown, sequence.Phase);
        }

        [Test]
        public void ZeroDelayShowsOnFirstTick()
        {
            var sequence = new RunVictorySequence(0f);
            int shown = 0;
            sequence.Shown += () => shown++;

            sequence.NotifyAllCleared();
            sequence.Tick(0f);

            Assert.AreEqual(1, shown);
        }

        [Test]
        public void NegativeDelayCountsAsZero()
        {
            var sequence = new RunVictorySequence(-1f);

            sequence.NotifyAllCleared();
            sequence.Tick(0f);

            Assert.AreEqual(RunVictoryPhase.Shown, sequence.Phase);
        }

        [Test]
        public void SecondAllClearedDoesNotMoveTheSchedule()
        {
            var sequence = new RunVictorySequence(2f);

            sequence.NotifyAllCleared();
            sequence.Tick(1.5f);
            sequence.NotifyAllCleared();
            sequence.Tick(0.5f);

            Assert.AreEqual(RunVictoryPhase.Shown, sequence.Phase);
        }

        [Test]
        public void ShownFiresOnlyOnce()
        {
            var sequence = new RunVictorySequence(0f);
            int shown = 0;
            sequence.Shown += () => shown++;

            sequence.NotifyAllCleared();
            sequence.Tick(0.1f);
            sequence.Tick(0.1f);

            Assert.AreEqual(1, shown);
        }

        [Test]
        public void RestartBeforeTheScreenDoesNothing()
        {
            var sequence = new RunVictorySequence(2f);
            int restarts = 0;
            sequence.RestartRequested += () => restarts++;

            sequence.NotifyAllCleared();
            sequence.Tick(1f);

            Assert.IsFalse(sequence.RequestRestart());
            Assert.AreEqual(0, restarts);
            Assert.AreEqual(RunVictoryPhase.Waiting, sequence.Phase);
        }

        [Test]
        public void RestartIsAcceptedOnlyOnce()
        {
            var sequence = new RunVictorySequence(0f);
            int restarts = 0;
            sequence.RestartRequested += () => restarts++;
            sequence.NotifyAllCleared();
            sequence.Tick(0f);

            Assert.IsTrue(sequence.RequestRestart());
            Assert.IsFalse(sequence.RequestRestart());
            Assert.IsFalse(sequence.RequestRestart());

            Assert.AreEqual(1, restarts);
            Assert.AreEqual(RunVictoryPhase.Restarting, sequence.Phase);
        }

        [Test]
        public void DeathDuringTheDelayCancelsForGood()
        {
            var sequence = new RunVictorySequence(2f);
            int shown = 0;
            sequence.Shown += () => shown++;

            sequence.NotifyAllCleared();
            sequence.Tick(1f);
            sequence.Cancel();
            sequence.Tick(5f);
            sequence.NotifyAllCleared();
            sequence.Tick(5f);

            Assert.AreEqual(0, shown);
            Assert.AreEqual(RunVictoryPhase.Cancelled, sequence.Phase);
        }

        [Test]
        public void DeathBeforeAllClearedMeansNoVictory()
        {
            var sequence = new RunVictorySequence(0f);

            sequence.Cancel();
            sequence.NotifyAllCleared();
            sequence.Tick(1f);

            Assert.AreEqual(RunVictoryPhase.Cancelled, sequence.Phase);
        }

        [Test]
        public void CancelAfterTheScreenChangesNothing()
        {
            var sequence = new RunVictorySequence(0f);
            sequence.NotifyAllCleared();
            sequence.Tick(0f);

            sequence.Cancel();

            Assert.AreEqual(RunVictoryPhase.Shown, sequence.Phase);
            Assert.IsTrue(sequence.RequestRestart());
        }

        [Test]
        public void ConfigSanitizeTurnsNegativeIntoZeroWithError()
        {
            float delay = RunVictoryConfig.SanitizeDelay(-1f, out string error);

            Assert.AreEqual(0f, delay);
            StringAssert.Contains("Delay seconds", error);
        }

        [Test]
        public void ConfigSanitizeKeepsValidDelay()
        {
            float delay = RunVictoryConfig.SanitizeDelay(2f, out string error);

            Assert.AreEqual(2f, delay);
            Assert.IsNull(error);
        }
    }
}
