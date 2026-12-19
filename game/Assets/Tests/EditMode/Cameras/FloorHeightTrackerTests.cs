using Game.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Cameras
{
    /// <summary>
    /// EditMode coverage for "The camera follows the player's floor height, not jumps" and the stair part of
    /// "The player never leaves the hard limit", at the spec's example values: smoothing 0.2 s, a 27°
    /// staircase climbing 3 m over 6 m run at 6 m/s (3 m/s rise), pitch 45° and an 11 m high view.
    /// </summary>
    public sealed class FloorHeightTrackerTests
    {
        private const float Dt = 1f / 60f;
        private const float Smoothing = 0.2f;
        private const float ViewHeightMetres = 11f;

        private static FloorHeightTracker Tracker(float start = 0f)
        {
            var tracker = new FloorHeightTracker(Smoothing);
            tracker.Reset(start);
            return tracker;
        }

        [Test]
        public void ResetPutsBothHeightsAtTheStart()
        {
            FloorHeightTracker tracker = Tracker(2.5f);
            Assert.AreEqual(2.5f, tracker.FloorHeight);
            Assert.AreEqual(2.5f, tracker.ViewHeight);
        }

        [Test]
        public void JumpOnTheSameFloorNeverMovesTheView()
        {
            FloorHeightTracker tracker = Tracker();
            for (int i = 0; i < 120; i++)
            {
                tracker.Step(0f, true, Dt);
            }

            // A 2 m jump arc of about 1.2 s, airborne the whole time, then landing back on the floor.
            for (int i = 1; i <= 72; i++)
            {
                float t = i * Dt;
                float height = Mathf.Max(0f, 6.6f * t - 5.5f * t * t);
                tracker.Step(height, false, Dt);
                Assert.AreEqual(0f, tracker.ViewHeight, "airborne frame " + i);
            }

            for (int i = 0; i < 60; i++)
            {
                tracker.Step(0f, true, Dt);
                Assert.AreEqual(0f, tracker.ViewHeight, "after landing, frame " + i);
            }
        }

        [Test]
        public void ClimbingStairsLagsAtMostRateTimesSmoothing()
        {
            FloorHeightTracker tracker = Tracker();
            const float rise = 3f;
            float maxLag = 0f;
            float height = 0f;
            while (height < 3f)
            {
                height = Mathf.Min(3f, height + rise * Dt);
                tracker.Step(height, true, Dt);
                maxLag = Mathf.Max(maxLag, height - tracker.ViewHeight);
                Assert.LessOrEqual(tracker.ViewHeight, height, "view passed the floor");
            }

            Assert.LessOrEqual(maxLag, rise * Smoothing + 0.01f);

            // The lag seen on screen: vertical metres times cos(pitch), as a fraction of the view height.
            float screenLag = maxLag * Mathf.Cos(45f * Mathf.Deg2Rad) / ViewHeightMetres;
            Assert.LessOrEqual(screenLag, 0.05f);

            for (int i = 0; i < 60; i++)
            {
                tracker.Step(3f, true, Dt);
            }

            Assert.AreEqual(3f, tracker.ViewHeight, 0.05f, "settled on the upper floor after 1 s");
        }

        [Test]
        public void StepToAnotherFloorEasesWithoutSnappingOrOvershoot()
        {
            FloorHeightTracker tracker = Tracker();
            tracker.Step(3f, true, Dt);
            Assert.Less(tracker.ViewHeight, 3f, "arrived in the first update");
            Assert.Greater(tracker.ViewHeight, 0f, "did not start moving");

            bool arrived = false;
            for (int i = 1; i < 60; i++)
            {
                tracker.Step(3f, true, Dt);
                Assert.LessOrEqual(tracker.ViewHeight, 3f, "passed the new floor");
                arrived |= Mathf.Abs(3f - tracker.ViewHeight) <= 0.05f;
            }

            Assert.IsTrue(arrived, "not within 0.05 m after 1 s");
        }

        [Test]
        public void SlowerSmoothingLagsMoreAndStillSettles()
        {
            var slow = new FloorHeightTracker(0.5f);
            slow.Reset(0f);
            FloorHeightTracker normal = Tracker();
            for (int i = 0; i < 20; i++)
            {
                slow.Step(3f, true, Dt);
                normal.Step(3f, true, Dt);
            }

            Assert.Less(slow.ViewHeight, normal.ViewHeight);

            for (int i = 0; i < 300; i++)
            {
                slow.Step(3f, true, Dt);
            }

            Assert.AreEqual(3f, slow.ViewHeight, 0.01f);
        }

        [Test]
        public void GroundedFlickerOnTheWayDownNeverMovesTheViewUp()
        {
            FloorHeightTracker tracker = Tracker(3f);
            float height = 3f;
            float previous = tracker.ViewHeight;
            for (int i = 0; height > 0f; i++)
            {
                height = Mathf.Max(0f, height - 3f * Dt);
                bool grounded = i % 3 != 1; // airborne every third frame, as a descending controller can be
                tracker.Step(height, grounded, Dt);
                Assert.LessOrEqual(tracker.ViewHeight, previous + 1e-6f, "view moved up at frame " + i);
                previous = tracker.ViewHeight;
            }
        }

        [Test]
        public void AirborneHoldsTheLastGroundedFloor()
        {
            FloorHeightTracker tracker = Tracker();
            tracker.Step(1f, true, Dt);
            tracker.Step(5f, false, Dt);
            Assert.AreEqual(1f, tracker.FloorHeight);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void NonPositiveDtHoldsStill(float dt)
        {
            FloorHeightTracker tracker = Tracker();
            tracker.Step(3f, true, Dt);
            float before = tracker.ViewHeight;
            tracker.Step(3f, true, dt);
            Assert.AreEqual(before, tracker.ViewHeight);
        }
    }
}
