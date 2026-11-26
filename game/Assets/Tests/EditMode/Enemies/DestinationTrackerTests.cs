using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the re-path rule.</summary>
    public sealed class DestinationTrackerTests
    {
        [Test]
        public void FirstCallRepaths()
        {
            Assert.IsTrue(new DestinationTracker(0.25f).ShouldRepath(Vector3.zero));
        }

        [Test]
        public void SmallMoveDoesNotRepathAndLargeMoveDoes()
        {
            var tracker = new DestinationTracker(0.25f);
            tracker.ShouldRepath(Vector3.zero);

            Assert.IsFalse(tracker.ShouldRepath(new Vector3(0.2f, 0f, 0f)));
            Assert.IsTrue(tracker.ShouldRepath(new Vector3(0.3f, 0f, 0f)));
        }

        [Test]
        public void DistanceIsMeasuredFromTheLastDestinationSent()
        {
            var tracker = new DestinationTracker(0.25f);
            tracker.ShouldRepath(Vector3.zero);

            Assert.IsFalse(tracker.ShouldRepath(new Vector3(0.2f, 0f, 0f)));
            Assert.IsFalse(tracker.ShouldRepath(new Vector3(0.24f, 0f, 0f)));
            Assert.IsTrue(tracker.ShouldRepath(new Vector3(0.26f, 0f, 0f)));
        }

        [Test]
        public void ResetMakesTheNextCallRepath()
        {
            var tracker = new DestinationTracker(0.25f);
            tracker.ShouldRepath(Vector3.zero);
            tracker.Reset();

            Assert.IsTrue(tracker.ShouldRepath(Vector3.zero));
        }
    }
}
