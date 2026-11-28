using Game.Combat;
using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for "Enemies find the player without searching the scene".</summary>
    public sealed class AiTargetRegistryTests
    {
        private GameObject _a;
        private GameObject _b;

        [SetUp]
        public void SetUp()
        {
            AiTargetRegistry.Clear();
            _a = new GameObject("A");
            _b = new GameObject("B");
        }

        [TearDown]
        public void TearDown()
        {
            AiTargetRegistry.Clear();
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
        }

        [Test]
        public void RegisterSetsCurrent()
        {
            AiTargetRegistry.Register(_a.transform);

            Assert.AreSame(_a.transform, AiTargetRegistry.Current);
        }

        [Test]
        public void UnregisterOfTheCurrentTargetClearsIt()
        {
            AiTargetRegistry.Register(_a.transform);

            AiTargetRegistry.Unregister(_a.transform);

            Assert.IsNull(AiTargetRegistry.Current);
        }

        [Test]
        public void UnregisterOfAnotherTransformLeavesTheCurrentOne()
        {
            AiTargetRegistry.Register(_a.transform);

            AiTargetRegistry.Unregister(_b.transform);

            Assert.AreSame(_a.transform, AiTargetRegistry.Current);
        }

        [Test]
        public void ClearEmptiesIt()
        {
            AiTargetRegistry.Register(_a.transform);

            AiTargetRegistry.Clear();

            Assert.IsNull(AiTargetRegistry.Current);
        }

        [Test]
        public void RegisterWithoutHealthLeavesCurrentHealthNull()
        {
            AiTargetRegistry.Register(_a.transform);

            Assert.IsNull(AiTargetRegistry.CurrentHealth);
        }

        [Test]
        public void CurrentHealthFollowsTheRegisteredTarget()
        {
            var healthA = _a.AddComponent<HealthComponent>();
            var healthB = _b.AddComponent<HealthComponent>();

            AiTargetRegistry.Register(_a.transform, healthA);
            Assert.AreSame(healthA, AiTargetRegistry.CurrentHealth);

            AiTargetRegistry.Register(_b.transform, healthB);
            Assert.AreSame(healthB, AiTargetRegistry.CurrentHealth);
        }

        [Test]
        public void UnregisterOfTheCurrentTargetClearsItsHealth()
        {
            AiTargetRegistry.Register(_a.transform, _a.AddComponent<HealthComponent>());

            AiTargetRegistry.Unregister(_a.transform);

            Assert.IsNull(AiTargetRegistry.CurrentHealth);
        }

        [Test]
        public void UnregisterOfAnotherTransformKeepsTheHealth()
        {
            var healthA = _a.AddComponent<HealthComponent>();
            AiTargetRegistry.Register(_a.transform, healthA);

            AiTargetRegistry.Unregister(_b.transform);

            Assert.AreSame(healthA, AiTargetRegistry.CurrentHealth);
        }

        [Test]
        public void ClearEmptiesTheHealth()
        {
            AiTargetRegistry.Register(_a.transform, _a.AddComponent<HealthComponent>());

            AiTargetRegistry.Clear();

            Assert.IsNull(AiTargetRegistry.CurrentHealth);
        }
    }
}
