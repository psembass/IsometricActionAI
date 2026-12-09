using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    public sealed class AttackTokenPoolTests
    {
        private readonly object _a = new object();
        private readonly object _b = new object();
        private readonly object _c = new object();

        [Test]
        public void GrantsUpToCapacity()
        {
            var pool = new AttackTokenPool(2, 0f, 10f);
            Assert.IsTrue(pool.TryAcquire(_a, 0f));
            Assert.IsTrue(pool.TryAcquire(_b, 0f));
            Assert.IsFalse(pool.TryAcquire(_c, 0f));
            Assert.AreEqual(2, pool.Count);
        }

        [Test]
        public void ReleaseFreesASlot()
        {
            var pool = new AttackTokenPool(1, 0f, 10f);
            pool.TryAcquire(_a, 0f);
            pool.Release(_a);
            Assert.IsTrue(pool.TryAcquire(_b, 0f));
            Assert.IsFalse(pool.IsHolding(_a));
        }

        [Test]
        public void HolderAcquiringAgainKeepsItsSlot()
        {
            var pool = new AttackTokenPool(1, 5f, 10f);
            pool.TryAcquire(_a, 0f);
            Assert.IsTrue(pool.TryAcquire(_a, 0.1f), "spacing does not apply to a slot already held");
            Assert.AreEqual(1, pool.Count);
        }

        [Test]
        public void GrantsAreSpacedInTime()
        {
            var pool = new AttackTokenPool(3, 0.5f, 10f);
            Assert.IsTrue(pool.TryAcquire(_a, 1f));
            Assert.IsFalse(pool.TryAcquire(_b, 1.4f));
            Assert.IsTrue(pool.TryAcquire(_b, 1.5f));
        }

        [Test]
        public void StaleSlotsExpire()
        {
            var pool = new AttackTokenPool(1, 0f, 3f);
            pool.TryAcquire(_a, 0f);
            Assert.IsFalse(pool.TryAcquire(_b, 3f));
            Assert.IsTrue(pool.TryAcquire(_b, 3.01f));
            Assert.IsFalse(pool.IsHolding(_a));
        }

        [Test]
        public void ClearForgetsHoldersAndSpacing()
        {
            var pool = new AttackTokenPool(1, 100f, 10f);
            pool.TryAcquire(_a, 0f);
            pool.Clear();
            Assert.IsTrue(pool.TryAcquire(_b, 0f));
        }

        [Test]
        public void ReleasingANonHolderDoesNothing()
        {
            var pool = new AttackTokenPool(1, 0f, 10f);
            pool.TryAcquire(_a, 0f);
            pool.Release(_b);
            Assert.IsTrue(pool.IsHolding(_a));
        }

        [Test]
        public void CapacityIsAtLeastOne()
        {
            var pool = new AttackTokenPool(0, 0f, 10f);
            Assert.AreEqual(1, pool.Capacity);
            Assert.IsTrue(pool.TryAcquire(_a, 0f));
        }
    }
}
