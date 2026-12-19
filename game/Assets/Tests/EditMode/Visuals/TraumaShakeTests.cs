using Game.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Visuals
{
    public sealed class TraumaShakeTests
    {
        [Test]
        public void StartsAtRestWithNoOffset()
        {
            var shake = new TraumaShake(0.5f, 2f, 20f);
            Assert.IsFalse(shake.IsActive);
            Assert.AreEqual(Vector2.zero, shake.Offset);
        }

        [Test]
        public void TraumaAddsUpAndClampsAtOne()
        {
            var shake = new TraumaShake(0.5f, 2f, 20f);
            shake.Add(0.4f);
            shake.Add(0.4f);
            Assert.AreEqual(0.8f, shake.Trauma, 1e-5f);
            shake.Add(0.9f);
            Assert.AreEqual(1f, shake.Trauma, 1e-5f);
        }

        [Test]
        public void NegativeTraumaIsIgnored()
        {
            var shake = new TraumaShake(0.5f, 2f, 20f);
            shake.Add(0.5f);
            shake.Add(-1f);
            Assert.AreEqual(0.5f, shake.Trauma, 1e-5f);
        }

        [Test]
        public void TraumaDecaysLinearlyToZeroAndStops()
        {
            var shake = new TraumaShake(0.5f, 2f, 20f);
            shake.Add(1f);
            shake.Tick(0.25f);
            Assert.AreEqual(0.5f, shake.Trauma, 1e-5f);
            shake.Tick(1f);
            Assert.AreEqual(0f, shake.Trauma);
            Assert.IsFalse(shake.IsActive);
            Assert.AreEqual(Vector2.zero, shake.Offset);
        }

        [Test]
        public void OffsetNeverExceedsMaxTimesTraumaSquared()
        {
            var shake = new TraumaShake(0.5f, 0f, 20f, seed: 3f);
            shake.Add(0.6f);
            float limit = 0.5f * 0.6f * 0.6f * Mathf.Sqrt(2f);
            for (int i = 0; i < 200; i++)
            {
                shake.Tick(1f / 60f);
                Assert.LessOrEqual(shake.Offset.magnitude, limit + 1e-4f);
            }
        }

        [Test]
        public void OffsetMovesOverTime()
        {
            var shake = new TraumaShake(0.5f, 0f, 20f, seed: 3f);
            shake.Add(1f);
            shake.Tick(1f / 60f);
            Vector2 first = shake.Offset;
            shake.Tick(1f / 60f);
            Assert.AreNotEqual(first, shake.Offset);
        }
    }
}
