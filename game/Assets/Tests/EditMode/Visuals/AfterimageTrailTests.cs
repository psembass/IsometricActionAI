using Game.Visuals;
using NUnit.Framework;

namespace Game.Tests.EditMode.Visuals
{
    public sealed class AfterimageTrailTests
    {
        [Test]
        public void FirstGhostIsCapturedWhenEmittingStarts()
        {
            var trail = new AfterimageTrail(4, 0.05f, 0.2f);
            Assert.AreEqual(-1, trail.Tick(0f, false));
            Assert.AreEqual(0, trail.Tick(0.01f, true));
        }

        [Test]
        public void NextGhostWaitsForTheInterval()
        {
            var trail = new AfterimageTrail(4, 0.05f, 0.2f);
            trail.Tick(0f, true);
            Assert.AreEqual(-1, trail.Tick(0.03f, true));
            Assert.AreEqual(1, trail.Tick(0.05f, true));
        }

        [Test]
        public void SlotsWrapAroundToTheOldest()
        {
            var trail = new AfterimageTrail(2, 0.05f, 0.2f);
            Assert.AreEqual(0, trail.Tick(0f, true));
            Assert.AreEqual(1, trail.Tick(0.05f, true));
            Assert.AreEqual(0, trail.Tick(0.1f, true));
        }

        [Test]
        public void RestartingEmissionCapturesAtOnce()
        {
            var trail = new AfterimageTrail(4, 0.5f, 0.2f);
            trail.Tick(0f, true);
            trail.Tick(0.1f, false);
            Assert.AreEqual(1, trail.Tick(0.12f, true));
        }

        [Test]
        public void FadeFallsFromOneToZeroOverTheLifetime()
        {
            var trail = new AfterimageTrail(4, 0.05f, 0.2f);
            int slot = trail.Tick(1f, true);
            Assert.AreEqual(1f, trail.Fade(slot, 1f), 1e-5f);
            Assert.AreEqual(0.5f, trail.Fade(slot, 1.1f), 1e-5f);
            Assert.AreEqual(0f, trail.Fade(slot, 1.2f), 1e-5f);
        }

        [Test]
        public void EmptySlotsAreInvisible()
        {
            var trail = new AfterimageTrail(4, 0.05f, 0.2f);
            Assert.AreEqual(0f, trail.Fade(2, 0f));
        }

        [Test]
        public void ClearHidesEveryGhost()
        {
            var trail = new AfterimageTrail(4, 0.05f, 0.2f);
            int slot = trail.Tick(0f, true);
            trail.Clear();
            Assert.AreEqual(0f, trail.Fade(slot, 0.01f));
        }

        [Test]
        public void CapacityCoversTheLifetime()
        {
            Assert.AreEqual(7, AfterimageTrail.CapacityFor(0.04f, 0.22f));
        }
    }
}
