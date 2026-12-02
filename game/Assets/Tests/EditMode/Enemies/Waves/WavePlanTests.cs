using System.Collections.Generic;
using Game.Enemies.Waves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies.Waves
{
    /// <summary>EditMode coverage for "Invalid wave data is reported and skipped" (plan sanitizing).</summary>
    public sealed class WavePlanTests
    {
        private static WaveEntryPlan Entry(int number, int count = 1, int key = 0, string problem = null) =>
            new WaveEntryPlan(number, key, problem, count, new string[0]);

        private static WavePlan Plan(float first, float between, params WaveEntryPlan[][] waves)
        {
            var list = new List<IReadOnlyList<WaveEntryPlan>>();
            foreach (WaveEntryPlan[] wave in waves)
            {
                list.Add(wave);
            }

            return new WavePlan(first, between, list);
        }

        [Test]
        public void ValidPlanHasNoErrorsAndIsUnchanged()
        {
            var errors = new List<string>();

            WavePlan result = Plan(2f, 3f, new[] { Entry(1, 3), Entry(2, 1) }).Sanitize(errors);

            Assert.IsEmpty(errors);
            Assert.AreEqual(2f, result.FirstWaveDelay);
            Assert.AreEqual(3f, result.BetweenWaveDelay);
            Assert.AreEqual(2, result.Waves[0].Count);
        }

        [Test]
        public void MissingPrefabIsDroppedAndNamesWaveAndEntry()
        {
            var errors = new List<string>();

            WavePlan result = Plan(0f, 0f, new[] { Entry(1), Entry(2, problem: "is missing") }).Sanitize(errors);

            Assert.AreEqual(1, result.Waves[0].Count);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("Wave 1", errors[0]);
            StringAssert.Contains("entry 2", errors[0]);
            StringAssert.Contains("prefab", errors[0]);
        }

        [Test]
        public void CountBelowOneIsDroppedAndNamesWaveEntryAndField()
        {
            var errors = new List<string>();

            WavePlan result = Plan(0f, 0f, new[] { Entry(1) }, new[] { Entry(1), Entry(2, count: 0) }).Sanitize(errors);

            Assert.AreEqual(1, result.Waves[1].Count);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("Wave 2", errors[0]);
            StringAssert.Contains("entry 2", errors[0]);
            StringAssert.Contains("count", errors[0]);
        }

        [Test]
        public void DroppedEntriesKeepTheirOriginalNumbers()
        {
            var errors = new List<string>();

            WavePlan result = Plan(0f, 0f, new[] { Entry(1, count: 0), Entry(2) }).Sanitize(errors);

            Assert.AreEqual(2, result.Waves[0][0].EntryNumber);
        }

        [Test]
        public void WaveWithAllEntriesDroppedStaysAsAnEmptyWave()
        {
            WavePlan result = Plan(0f, 0f, new[] { Entry(1, count: 0) }).Sanitize(new List<string>());

            Assert.AreEqual(1, result.Waves.Count);
            Assert.AreEqual(0, result.Waves[0].Count);
        }

        [Test]
        public void NegativeDelaysAreReportedByFieldAndClampedToZero()
        {
            var errors = new List<string>();

            WavePlan result = Plan(-1f, -2f).Sanitize(errors);

            Assert.AreEqual(0f, result.FirstWaveDelay);
            Assert.AreEqual(0f, result.BetweenWaveDelay);
            Assert.AreEqual(2, errors.Count);
            StringAssert.Contains("firstWaveDelay", errors[0]);
            StringAssert.Contains("betweenWaveDelay", errors[1]);
        }
    }
}
