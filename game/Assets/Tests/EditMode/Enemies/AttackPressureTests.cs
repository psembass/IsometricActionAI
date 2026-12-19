using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>The pool's hit spacing and post-hit breather: the player meets one enemy hit at a time.</summary>
    public sealed class AttackPressureTests
    {
        private readonly object _a = new object();
        private readonly object _b = new object();

        private static AttackTokenPool Pool(float gap = 0.7f) => new AttackTokenPool(2, 0f, 10f, gap);

        [Test]
        public void TwoHoldersCannotBookHitsCloserThanTheGap()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            pool.TryAcquire(_b, 0f);

            Assert.IsTrue(pool.TryScheduleHit(_a, 0f, 0.5f), "a's hit at 0.5 s");
            Assert.IsFalse(pool.TryScheduleHit(_b, 0.1f, 0.5f), "b's hit at 0.6 s is too close");
            Assert.IsTrue(pool.TryScheduleHit(_b, 0.8f, 0.5f), "b's hit at 1.3 s is more than a gap later");
        }

        [Test]
        public void AShortWindUpMayLandBeforeALongOneWhenTheGapHolds()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            pool.TryAcquire(_b, 0f);

            Assert.IsTrue(pool.TryScheduleHit(_a, 0f, 1.5f), "slow swing hits at 1.5 s");
            Assert.IsTrue(pool.TryScheduleHit(_b, 0f, 0.4f), "fast swing hits at 0.4 s, 1.1 s earlier");
        }

        [Test]
        public void AHitThatHappenedStillSpacesTheNextAfterItsSlotIsFreed()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            pool.TryScheduleHit(_a, 0f, 0.5f);
            pool.Release(_a, 0.6f);
            pool.TryAcquire(_b, 0.6f);

            Assert.IsFalse(pool.TryScheduleHit(_b, 0.6f, 0.3f), "0.9 s is only 0.4 s after the hit at 0.5 s");
            Assert.IsTrue(pool.TryScheduleHit(_b, 1f, 0.3f), "1.3 s is more than a gap after it");
        }

        [Test]
        public void ACancelledWindUpFreesItsHitMoment()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            pool.TryScheduleHit(_a, 0f, 1f);
            pool.Release(_a, 0.5f);
            pool.TryAcquire(_b, 0.5f);

            Assert.IsTrue(pool.TryScheduleHit(_b, 0.5f, 0.5f), "a's hit at 1 s never happened");
        }

        [Test]
        public void UnscheduleKeepsTheSlotButFreesTheMoment()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            pool.TryAcquire(_b, 0f);
            pool.TryScheduleHit(_a, 0f, 0.5f);

            pool.Unschedule(_a);

            Assert.IsTrue(pool.IsHolding(_a));
            Assert.IsTrue(pool.TryScheduleHit(_b, 0f, 0.5f));
        }

        [Test]
        public void ANonHolderCannotBookAHit()
        {
            Assert.IsFalse(Pool().TryScheduleHit(_a, 0f, 0.5f));
        }

        [Test]
        public void RebookingReplacesTheOwnersMoment()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            Assert.IsTrue(pool.TryScheduleHit(_a, 0f, 0.5f));
            Assert.IsTrue(pool.TryScheduleHit(_a, 0.1f, 0.5f), "its own earlier booking does not block it");
        }

        [Test]
        public void ABreatherRefusesSlotsAndHitsUntilItEnds()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            pool.Breathe(1f, 0.9f);

            Assert.IsTrue(pool.IsBreathing(1.5f));
            Assert.IsFalse(pool.TryAcquire(_b, 1.5f));
            Assert.IsFalse(pool.TryScheduleHit(_a, 1.5f, 0.3f));
            Assert.IsTrue(pool.TryAcquire(_b, 2f));
            Assert.IsTrue(pool.TryScheduleHit(_a, 2f, 0.3f));
        }

        [Test]
        public void ABreatherIsNotShortenedByALaterShorterOne()
        {
            AttackTokenPool pool = Pool();
            pool.Breathe(0f, 1f);
            pool.Breathe(0.2f, 0.3f);

            Assert.IsTrue(pool.IsBreathing(0.9f));
        }

        [Test]
        public void ClearForgetsHitsAndBreather()
        {
            AttackTokenPool pool = Pool();
            pool.TryAcquire(_a, 0f);
            pool.TryScheduleHit(_a, 0f, 0.5f);
            pool.Release(_a, 1f);
            pool.Breathe(1f, 5f);

            pool.Clear();

            Assert.IsTrue(pool.TryAcquire(_b, 1f));
            Assert.IsTrue(pool.TryScheduleHit(_b, 1f, 0f));
        }

        [Test]
        public void NoGapKeepsTheOldBehaviour()
        {
            AttackTokenPool pool = Pool(gap: 0f);
            pool.TryAcquire(_a, 0f);
            pool.TryAcquire(_b, 0f);
            pool.TryScheduleHit(_a, 0f, 0.5f);

            Assert.IsTrue(pool.TryScheduleHit(_b, 0f, 0.5f));
        }
    }
}
