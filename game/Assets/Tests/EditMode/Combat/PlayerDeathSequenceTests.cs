using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for the player-death prompt timing and the single-restart rule.</summary>
    public sealed class PlayerDeathSequenceTests
    {
        private static PlayerDeathSequence Create(float delay) =>
            new PlayerDeathSequence(new PlayerDeathTimings(delay, 0f));

        [Test]
        public void StaysAliveUntilNotified()
        {
            PlayerDeathSequence sequence = Create(0f);

            sequence.Tick(10f);

            Assert.AreEqual(PlayerDeathPhase.Alive, sequence.Phase);
        }

        [Test]
        public void SecondNotifyDiedDoesNothing()
        {
            PlayerDeathSequence sequence = Create(2f);
            int died = 0;
            sequence.Died += () => died++;

            sequence.NotifyDied();
            sequence.Tick(1.5f);
            sequence.NotifyDied();
            sequence.Tick(0.5f);

            Assert.AreEqual(1, died);
            Assert.AreEqual(PlayerDeathPhase.PromptShown, sequence.Phase, "the schedule must not restart");
        }

        [Test]
        public void PromptIsHiddenAt1Point9AndShownAt2()
        {
            PlayerDeathSequence sequence = Create(2f);
            int shown = 0;
            sequence.PromptShown += () => shown++;
            sequence.NotifyDied();

            sequence.Tick(1.9f);
            Assert.AreEqual(PlayerDeathPhase.Dead, sequence.Phase);
            Assert.AreEqual(0, shown);

            sequence.Tick(0.1f);
            Assert.AreEqual(PlayerDeathPhase.PromptShown, sequence.Phase);
            Assert.AreEqual(1, shown);
        }

        [Test]
        public void ZeroDelayShowsOnFirstTick()
        {
            PlayerDeathSequence sequence = Create(0f);
            sequence.NotifyDied();
            Assert.AreEqual(PlayerDeathPhase.Dead, sequence.Phase);

            sequence.Tick(0.016f);

            Assert.AreEqual(PlayerDeathPhase.PromptShown, sequence.Phase);
        }

        [Test]
        public void RestartBeforePromptReturnsFalse()
        {
            PlayerDeathSequence sequence = Create(2f);
            int requested = 0;
            sequence.RestartRequested += () => requested++;

            Assert.IsFalse(sequence.RequestRestart(), "alive");
            sequence.NotifyDied();
            Assert.IsFalse(sequence.RequestRestart(), "dead, no prompt yet");

            Assert.AreEqual(0, requested);
            Assert.AreEqual(PlayerDeathPhase.Dead, sequence.Phase);
        }

        [Test]
        public void OnlyTheFirstRestartAfterThePromptSucceeds()
        {
            PlayerDeathSequence sequence = Create(0f);
            int requested = 0;
            sequence.RestartRequested += () => requested++;
            sequence.NotifyDied();
            sequence.Tick(0.1f);

            Assert.IsTrue(sequence.RequestRestart());
            Assert.IsFalse(sequence.RequestRestart(), "same tick");
            sequence.Tick(0.1f);
            Assert.IsFalse(sequence.RequestRestart(), "later tick");

            Assert.AreEqual(1, requested);
            Assert.AreEqual(PlayerDeathPhase.Restarting, sequence.Phase);
        }

        [Test]
        public void EachEventFiresOnce()
        {
            PlayerDeathSequence sequence = Create(1f);
            int died = 0, shown = 0, requested = 0;
            sequence.Died += () => died++;
            sequence.PromptShown += () => shown++;
            sequence.RestartRequested += () => requested++;

            sequence.NotifyDied();
            sequence.Tick(5f);
            sequence.Tick(5f);
            sequence.RequestRestart();
            sequence.RequestRestart();
            sequence.Tick(5f);

            Assert.AreEqual(1, died);
            Assert.AreEqual(1, shown);
            Assert.AreEqual(1, requested);
        }
    }
}
