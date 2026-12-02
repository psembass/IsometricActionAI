using System.Collections.Generic;
using Game.Enemies.Waves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies.Waves
{
    /// <summary>EditMode coverage for wave timing, clearing and reporting.</summary>
    public sealed class WaveSequenceTests
    {
        private readonly List<string> reports = new List<string>();
        private readonly List<int> spawnCalls = new List<int>();
        private int[] counts;

        [SetUp]
        public void SetUp()
        {
            reports.Clear();
            spawnCalls.Clear();
        }

        private WaveSequence Make(float first, float between, params int[] enemiesPerWave)
        {
            counts = enemiesPerWave;
            var sequence = new WaveSequence(counts.Length, first, between, index =>
            {
                spawnCalls.Add(index);
                return counts[index];
            });
            Hook(sequence);
            return sequence;
        }

        private void Hook(WaveSequence sequence)
        {
            sequence.WaveStarted += (n, total) => reports.Add($"started {n}/{total}");
            sequence.WaveCleared += n => reports.Add($"cleared {n}");
            sequence.AllCleared += () => reports.Add("all");
        }

        private static void Kill(WaveSequence sequence, int times)
        {
            for (int i = 0; i < times; i++)
            {
                sequence.NotifyEnemyGone();
            }
        }

        [Test]
        public void CurrentWaveIsZeroBeforeStartAndNothingSpawnsBeforeTheDelay()
        {
            WaveSequence sequence = Make(2f, 3f, 3);

            sequence.Tick(1.9f);

            Assert.AreEqual(0, sequence.CurrentWave);
            Assert.AreEqual(1, sequence.TotalWaves);
            Assert.IsEmpty(spawnCalls);
        }

        [Test]
        public void FirstWaveStartsWhenTheDelayHasPassed()
        {
            WaveSequence sequence = Make(2f, 3f, 3);

            sequence.Tick(1f);
            sequence.Tick(1f);

            Assert.AreEqual(1, sequence.CurrentWave);
            CollectionAssert.AreEqual(new[] { 0 }, spawnCalls);
            CollectionAssert.AreEqual(new[] { "started 1/1" }, reports);
        }

        [Test]
        public void ZeroDelayStartsOnTheFirstTick()
        {
            WaveSequence sequence = Make(0f, 0f, 3);

            sequence.Tick(0f);

            Assert.AreEqual(1, sequence.CurrentWave);
        }

        [Test]
        public void PausedTimeDoesNotCount()
        {
            WaveSequence sequence = Make(2f, 3f, 3);

            sequence.Tick(1f);
            sequence.Tick(0f);
            sequence.Tick(0f);

            Assert.AreEqual(0, sequence.CurrentWave);
        }

        [Test]
        public void WaveIsNotClearedUntilTheLastEnemyIsGone()
        {
            WaveSequence sequence = Make(0f, 3f, 3, 5);
            sequence.Tick(0f);

            Kill(sequence, 2);
            sequence.Tick(10f);

            CollectionAssert.AreEqual(new[] { "started 1/2" }, reports);
            Assert.AreEqual(1, sequence.CurrentWave);
        }

        [Test]
        public void LastDeathClearsTheWaveInThatCall()
        {
            WaveSequence sequence = Make(0f, 3f, 3, 5);
            sequence.Tick(0f);

            Kill(sequence, 3);

            CollectionAssert.AreEqual(new[] { "started 1/2", "cleared 1" }, reports);
        }

        [Test]
        public void NextWaveStartsAfterTheBetweenWaveDelayNotBefore()
        {
            WaveSequence sequence = Make(0f, 3f, 1, 2);
            sequence.Tick(0f);
            Kill(sequence, 1);

            sequence.Tick(2.9f);
            Assert.AreEqual(1, sequence.CurrentWave);

            sequence.Tick(0.1f);
            Assert.AreEqual(2, sequence.CurrentWave);
        }

        [Test]
        public void ZeroBetweenDelayStartsTheNextWaveOnTheNextTick()
        {
            WaveSequence sequence = Make(0f, 0f, 1, 1);
            sequence.Tick(0f);
            Kill(sequence, 1);
            Assert.AreEqual(1, sequence.CurrentWave);

            sequence.Tick(0.016f);

            Assert.AreEqual(2, sequence.CurrentWave);
        }

        [Test]
        public void AllClearedIsRaisedOnceAndNothingSpawnsAfter()
        {
            WaveSequence sequence = Make(0f, 0f, 1);
            sequence.Tick(0f);
            Kill(sequence, 1);

            sequence.Tick(100f);
            sequence.NotifyEnemyGone();
            sequence.Tick(100f);

            CollectionAssert.AreEqual(new[] { "started 1/1", "cleared 1", "all" }, reports);
            CollectionAssert.AreEqual(new[] { 0 }, spawnCalls);
            Assert.IsTrue(sequence.IsFinished);
        }

        [Test]
        public void WaveThatSpawnsNothingClearsImmediately()
        {
            WaveSequence sequence = Make(0f, 3f, 0, 2);

            sequence.Tick(0f);

            CollectionAssert.AreEqual(new[] { "started 1/2", "cleared 1" }, reports);
        }

        [Test]
        public void LastWaveSpawningNothingFinishesTheRun()
        {
            WaveSequence sequence = Make(0f, 0f, 0);

            sequence.Tick(0f);

            CollectionAssert.AreEqual(new[] { "started 1/1", "cleared 1", "all" }, reports);
        }

        [Test]
        public void ReportOrderForAFourWaveRun()
        {
            WaveSequence sequence = Make(2f, 3f, 3, 5, 4, 6);
            sequence.Tick(2f);

            foreach (int count in counts)
            {
                Kill(sequence, count);
                sequence.Tick(3f);
            }

            CollectionAssert.AreEqual(new[]
            {
                "started 1/4", "cleared 1",
                "started 2/4", "cleared 2",
                "started 3/4", "cleared 3",
                "started 4/4", "cleared 4",
                "all",
            }, reports);
        }

        [Test]
        public void DisabledSequenceNeverSpawnsOrReports()
        {
            WaveSequence sequence = WaveSequence.CreateDisabled(4);
            Hook(sequence);

            sequence.Tick(100f);
            sequence.NotifyEnemyGone();

            Assert.IsTrue(sequence.IsDisabled);
            Assert.AreEqual(0, sequence.CurrentWave);
            Assert.AreEqual(4, sequence.TotalWaves);
            Assert.IsEmpty(reports);
        }

        [Test]
        public void SequenceWithNoWavesIsDisabled()
        {
            WaveSequence sequence = Make(0f, 0f);

            sequence.Tick(1f);

            Assert.IsTrue(sequence.IsDisabled);
            Assert.IsEmpty(reports);
            Assert.IsEmpty(spawnCalls);
        }
    }
}
