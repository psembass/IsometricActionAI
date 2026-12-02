using System;
using System.Collections.Generic;
using System.Linq;
using Game.Enemies.Waves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies.Waves
{
    /// <summary>EditMode coverage for spawn point assignment, spreading and duplicate IDs.</summary>
    public sealed class SpawnPlannerTests
    {
        private const int Assassin = 0;
        private const int Destroyer = 1;

        private static SpawnPointSet Points(List<string> errors, float radius = 1f, params string[] ids)
        {
            if (ids.Length == 0)
            {
                ids = new[] { "North", "South", "East", "West" };
            }

            var infos = ids.Select((id, i) => new SpawnPointInfo(i, id, radius)).ToList();
            return new SpawnPointSet(infos, errors);
        }

        private static WaveEntryPlan Entry(int number, int key, int count, params string[] ids) =>
            new WaveEntryPlan(number, key, null, count, ids);

        private static IEnumerable<string> PointIds(List<SpawnSlot> slots) => slots.Select(s => s.PointId);

        // 2.1

        [Test]
        public void RestrictedEntryUsesItsPointsInTurn()
        {
            var errors = new List<string>();
            var entries = new[] { Entry(1, Assassin, 4), Entry(2, Destroyer, 2, "North", "South") };

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(4, entries, Points(errors), errors);

            var destroyers = slots.Where(s => s.PrefabKey == Destroyer).ToList();
            CollectionAssert.AreEqual(new[] { "North", "South" }, PointIds(destroyers));
            Assert.IsEmpty(errors);
        }

        [Test]
        public void EmptyListUsesEveryPointOrderedByIdAndStartsOver()
        {
            var errors = new List<string>();

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(2, new[] { Entry(1, Assassin, 5) }, Points(errors), errors);

            CollectionAssert.AreEqual(new[] { "East", "North", "South", "West", "East" }, PointIds(slots));
        }

        [Test]
        public void SinglePointIsUsedForTheWholeEntry()
        {
            var errors = new List<string>();

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(3, new[] { Entry(1, Destroyer, 1, "North") }, Points(errors), errors);

            CollectionAssert.AreEqual(new[] { "North" }, PointIds(slots));
        }

        [Test]
        public void UnknownPointIsIgnoredWithAnErrorAndEntryWithNoPointIsSkipped()
        {
            var errors = new List<string>();
            var entries = new[] { Entry(1, Assassin, 3), Entry(2, Destroyer, 1, "Nort") };

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(3, entries, Points(errors), errors);

            Assert.AreEqual(3, slots.Count);
            Assert.IsFalse(slots.Any(s => s.PrefabKey == Destroyer));
            Assert.IsTrue(errors.Any(e => e.Contains("Wave 3") && e.Contains("entry 2") && e.Contains("Nort")));
        }

        [Test]
        public void UnknownPointAmongValidOnesIsSkippedAndTheRestStillUsed()
        {
            var errors = new List<string>();

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(1, new[] { Entry(1, Assassin, 2, "Nort", "South") }, Points(errors), errors);

            CollectionAssert.AreEqual(new[] { "South", "South" }, PointIds(slots));
            Assert.AreEqual(1, errors.Count);
        }

        // 2.2

        [Test]
        public void TwoAtOnePointStandOnOppositeSidesOnTheRadius()
        {
            var errors = new List<string>();

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(2, new[] { Entry(1, Assassin, 2, "East") }, Points(errors), errors);

            Assert.AreEqual(1f, Distance(slots[0]), 1e-4f);
            Assert.AreEqual(1f, Distance(slots[1]), 1e-4f);
            Assert.AreEqual(0f, slots[0].OffsetX + slots[1].OffsetX, 1e-4f);
            Assert.AreEqual(0f, slots[0].OffsetZ + slots[1].OffsetZ, 1e-4f);
        }

        [Test]
        public void EnemiesFromDifferentEntriesSharingAPointAreSpread()
        {
            var errors = new List<string>();
            var entries = new[] { Entry(1, Assassin, 3), Entry(2, Destroyer, 1, "North") };

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(3, entries, Points(errors), errors);

            // Assassins use East, North, South; the Destroyer joins one at North.
            var atNorth = slots.Where(s => s.PointId == "North").ToList();
            Assert.AreEqual(2, atNorth.Count);
            Assert.AreEqual(1f, Distance(atNorth[0]), 1e-4f);
            Assert.AreEqual(0f, atNorth[0].OffsetX + atNorth[1].OffsetX, 1e-4f);
            Assert.AreEqual(0f, atNorth[0].OffsetZ + atNorth[1].OffsetZ, 1e-4f);
        }

        [Test]
        public void AloneAtAPointStandsOnThePoint()
        {
            var errors = new List<string>();

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(1, new[] { Entry(1, Assassin, 3) }, Points(errors), errors);

            Assert.IsTrue(slots.All(s => s.OffsetX == 0f && s.OffsetZ == 0f));
        }

        [Test]
        public void ZeroRadiusPutsEveryoneOnThePoint()
        {
            var errors = new List<string>();

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(1, new[] { Entry(1, Assassin, 2, "North") }, Points(errors, radius: 0f), errors);

            Assert.IsTrue(slots.All(s => s.OffsetX == 0f && s.OffsetZ == 0f));
        }

        [Test]
        public void ThreeAtOnePointAreEvenlySpaced()
        {
            var errors = new List<string>();

            List<SpawnSlot> slots = SpawnPlanner.PlanWave(1, new[] { Entry(1, Assassin, 3, "North") }, Points(errors), errors);

            float sumX = slots.Sum(s => s.OffsetX);
            float sumZ = slots.Sum(s => s.OffsetZ);
            Assert.AreEqual(0f, sumX, 1e-4f);
            Assert.AreEqual(0f, sumZ, 1e-4f);
            Assert.IsTrue(slots.All(s => Math.Abs(Distance(s) - 1f) < 1e-4f));
        }

        // 2.3

        [Test]
        public void DuplicateIdKeepsTheFirstAndNamesTheId()
        {
            var errors = new List<string>();
            var infos = new[]
            {
                new SpawnPointInfo(0, "North", 1f),
                new SpawnPointInfo(1, "North", 5f),
                new SpawnPointInfo(2, "South", 1f),
            };

            var set = new SpawnPointSet(infos, errors);

            Assert.AreEqual(2, set.Count);
            Assert.IsTrue(set.TryGet("North", out SpawnPointInfo north));
            Assert.AreEqual(0, north.SourceIndex);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("North", errors[0]);
        }

        [Test]
        public void BlankIdIsReportedAndIgnored()
        {
            var errors = new List<string>();

            var set = new SpawnPointSet(new[] { new SpawnPointInfo(0, "", 1f) }, errors);

            Assert.AreEqual(0, set.Count);
            Assert.AreEqual(1, errors.Count);
        }

        private static float Distance(SpawnSlot slot) =>
            (float)Math.Sqrt(slot.OffsetX * slot.OffsetX + slot.OffsetZ * slot.OffsetZ);
    }
}
