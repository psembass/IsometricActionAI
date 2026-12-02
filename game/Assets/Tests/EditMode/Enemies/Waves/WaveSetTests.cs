using System.Collections.Generic;
using Game.Combat;
using Game.Enemies.Waves;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies.Waves
{
    /// <summary>EditMode coverage for "Waves are authored in a designer-editable wave set".</summary>
    public sealed class WaveSetTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created)
            {
                Object.DestroyImmediate(o);
            }

            created.Clear();
        }

        private GameObject Prefab(string name, bool withHealth = true)
        {
            var go = new GameObject(name);
            if (withHealth)
            {
                go.AddComponent<HealthComponent>();
            }

            created.Add(go);
            return go;
        }

        private WaveSet NewSet(float first, float between, params Wave[] waves)
        {
            var set = ScriptableObject.CreateInstance<WaveSet>();
            set.Configure(first, between, waves);
            created.Add(set);
            return set;
        }

        [Test]
        public void ToPlanKeepsDelaysCountsAndPointIds()
        {
            GameObject assassin = Prefab("Assassin");
            GameObject destroyer = Prefab("Destroyer");
            WaveSet set = NewSet(2f, 3f,
                new Wave(new WaveEntry(assassin, 3)),
                new Wave(new WaveEntry(assassin, 3), new WaveEntry(destroyer, 1, "North")));

            WavePlan plan = set.ToPlan(out List<GameObject> prefabs);

            Assert.AreEqual(2f, plan.FirstWaveDelay);
            Assert.AreEqual(3f, plan.BetweenWaveDelay);
            Assert.AreEqual(2, plan.Waves.Count);
            Assert.AreEqual(3, plan.Waves[0][0].Count);
            Assert.AreEqual(0, plan.Waves[0][0].PointIds.Length);
            Assert.AreEqual(1, plan.Waves[1][1].Count);
            CollectionAssert.AreEqual(new[] { "North" }, plan.Waves[1][1].PointIds);
        }

        [Test]
        public void SamePrefabSharesAKeyAndTheTableMapsKeysToPrefabs()
        {
            GameObject assassin = Prefab("Assassin");
            GameObject destroyer = Prefab("Destroyer");
            WaveSet set = NewSet(0f, 0f,
                new Wave(new WaveEntry(assassin, 1), new WaveEntry(destroyer, 1)),
                new Wave(new WaveEntry(assassin, 2)));

            WavePlan plan = set.ToPlan(out List<GameObject> prefabs);

            Assert.AreEqual(plan.Waves[0][0].PrefabKey, plan.Waves[1][0].PrefabKey);
            Assert.AreNotEqual(plan.Waves[0][0].PrefabKey, plan.Waves[0][1].PrefabKey);
            Assert.AreSame(assassin, prefabs[plan.Waves[0][0].PrefabKey]);
            Assert.AreSame(destroyer, prefabs[plan.Waves[0][1].PrefabKey]);
        }

        [Test]
        public void MissingPrefabAndPrefabWithoutHealthGetAProblem()
        {
            GameObject noHealth = Prefab("Crate", withHealth: false);
            WaveSet set = NewSet(0f, 0f, new Wave(new WaveEntry(null, 1), new WaveEntry(noHealth, 1)));

            WavePlan plan = set.ToPlan(out _);

            Assert.AreEqual(WaveEntryPlan.NoPrefab, plan.Waves[0][0].PrefabKey);
            Assert.IsNotNull(plan.Waves[0][0].PrefabProblem);
            Assert.IsNotNull(plan.Waves[0][1].PrefabProblem);
            StringAssert.Contains(nameof(HealthComponent), plan.Waves[0][1].PrefabProblem);
        }
    }
}
