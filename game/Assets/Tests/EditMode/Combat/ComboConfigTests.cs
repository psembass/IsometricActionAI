using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    public sealed class ComboConfigTests
    {
        [Test]
        public void DefaultConfigProducesValidTimings()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                Assert.IsNull(config.ToTimings().Validate());
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void DefaultHitValuesMatchTheDesign()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                ComboTimings timings = config.ToTimings();
                AttackHitConfig hit1 = timings.GetStep(1).hit;
                AttackHitConfig hit2 = timings.GetStep(2).hit;
                AttackHitConfig hit3 = timings.GetStep(3).hit;

                Assert.AreEqual(0.10f, hit1.hitWindowStart);
                Assert.AreEqual(0.20f, hit1.hitWindowEnd);
                Assert.AreEqual(10, hit1.damage);
                Assert.AreEqual(new Vector3(0f, 1f, 1.0f), hit1.hitboxCenter);
                Assert.AreEqual(new Vector3(1.6f, 1.2f, 1.4f), hit1.hitboxSize);

                Assert.AreEqual(0.12f, hit2.hitWindowStart);
                Assert.AreEqual(0.25f, hit2.hitWindowEnd);
                Assert.AreEqual(10, hit2.damage);

                Assert.AreEqual(0.25f, hit3.hitWindowStart);
                Assert.AreEqual(0.45f, hit3.hitWindowEnd);
                Assert.AreEqual(25, hit3.damage);
                Assert.AreEqual(new Vector3(0f, 1f, 1.2f), hit3.hitboxCenter);
                Assert.AreEqual(new Vector3(2.4f, 1.2f, 1.8f), hit3.hitboxSize);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
