using System.Collections.Generic;
using Game.Enemies.Waves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies.Waves
{
    /// <summary>EditMode coverage for releasing summoned batches on time (enemy-summon spec).</summary>
    public sealed class SummonQueueTests
    {
        private readonly List<string> released = new List<string>();
        private SummonQueue<string> queue;

        [SetUp]
        public void SetUp()
        {
            released.Clear();
            queue = new SummonQueue<string>();
        }

        [Test]
        public void Batch_ReleasesWhenSummonTimeHasPassed_NotBefore()
        {
            queue.Enqueue(new[] { "a", "b", "c" }, 0.75f);

            queue.Tick(0.5f, released);
            Assert.That(released, Is.Empty);
            Assert.That(queue.PendingCount, Is.EqualTo(3));

            queue.Tick(0.25f, released);
            Assert.That(released, Is.EqualTo(new[] { "a", "b", "c" }));
            Assert.That(queue.PendingCount, Is.EqualTo(0));
        }

        [Test]
        public void PausedTime_DoesNotAdvance()
        {
            queue.Enqueue(new[] { "a" }, 0.5f);

            queue.Tick(0.25f, released);
            for (int i = 0; i < 100; i++)
            {
                queue.Tick(0f, released);
            }

            Assert.That(released, Is.Empty);
            queue.Tick(0.25f, released);
            Assert.That(released, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void ZeroSummonTime_ReleasesOnNextTick()
        {
            queue.Enqueue(new[] { "a" }, 0f);

            queue.Tick(0f, released);

            Assert.That(released, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void NegativeSummonTime_ActsAsZero()
        {
            queue.Enqueue(new[] { "a" }, -1f);

            queue.Tick(0f, released);

            Assert.That(released, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void Batches_ReleaseIndependently()
        {
            queue.Enqueue(new[] { "wave1" }, 0.5f);
            queue.Tick(0.25f, released);
            queue.Enqueue(new[] { "wave2" }, 0.5f);

            queue.Tick(0.25f, released);
            Assert.That(released, Is.EqualTo(new[] { "wave1" }));

            queue.Tick(0.25f, released);
            Assert.That(released, Is.EqualTo(new[] { "wave1", "wave2" }));
        }

        [Test]
        public void Released_OnlyOnce()
        {
            queue.Enqueue(new[] { "a" }, 0.25f);

            queue.Tick(0.5f, released);
            queue.Tick(0.5f, released);

            Assert.That(released, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void EmptyBatch_IsIgnored()
        {
            queue.Enqueue(new string[0], 0.5f);

            Assert.That(queue.PendingCount, Is.EqualTo(0));
        }

        [Test]
        public void Clear_DropsPendingItemsAndReportsThem()
        {
            var dropped = new List<string>();
            queue.Enqueue(new[] { "a", "b" }, 0.5f);

            queue.Clear(dropped);
            queue.Tick(1f, released);

            Assert.That(dropped, Is.EqualTo(new[] { "a", "b" }));
            Assert.That(released, Is.Empty);
            Assert.That(queue.PendingCount, Is.EqualTo(0));
        }
    }
}
