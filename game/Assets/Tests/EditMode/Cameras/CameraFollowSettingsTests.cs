using Game.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Cameras
{
    /// <summary>EditMode coverage for "Invalid camera tuning is rejected".</summary>
    public sealed class CameraFollowSettingsTests
    {
        private static CameraFollowSettings Make(
            Vector2? deadZone = null,
            float damping = 0.25f,
            float lookAhead = 1.5f,
            float fullSpeed = 6f,
            float smoothing = 0.5f,
            Vector2? hardLimit = null,
            Vector2? boundsSize = null,
            float floorSmoothing = 0.2f)
        {
            return new CameraFollowSettings(
                deadZone ?? new Vector2(0.1f, 0.1f),
                damping,
                lookAhead,
                fullSpeed,
                smoothing,
                hardLimit ?? new Vector2(0.35f, 0.35f),
                Vector2.zero,
                boundsSize ?? new Vector2(14f, 14f),
                floorSmoothing);
        }

        [TestCase(0f)]
        [TestCase(-0.2f)]
        [TestCase(float.NaN)]
        public void BadFloorHeightSmoothingIsNamed(float floorSmoothing)
        {
            StringAssert.Contains("Floor height smoothing", Make(floorSmoothing: floorSmoothing).FirstInvalidField());
        }

        [Test]
        public void ValidSettingsHaveNoInvalidField()
        {
            Assert.IsNull(Make().FirstInvalidField());
        }

        [Test]
        public void ZeroLookAheadAndZeroDeadZoneAreValid()
        {
            Assert.IsNull(Make(lookAhead: 0f, deadZone: Vector2.zero).FirstInvalidField());
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void BadDampingTimeIsNamed(float damping)
        {
            StringAssert.Contains("Damping time", Make(damping: damping).FirstInvalidField());
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        public void BadLookAheadSmoothingIsNamed(float smoothing)
        {
            StringAssert.Contains("Look-ahead smoothing", Make(smoothing: smoothing).FirstInvalidField());
        }

        [Test]
        public void NegativeLookAheadDistanceIsNamed()
        {
            StringAssert.Contains("Look-ahead distance", Make(lookAhead: -1f).FirstInvalidField());
        }

        [Test]
        public void ZeroFullSpeedIsNamed()
        {
            StringAssert.Contains("Full speed", Make(fullSpeed: 0f).FirstInvalidField());
        }

        [Test]
        public void NegativeDeadZoneIsNamed()
        {
            StringAssert.Contains("Dead zone", Make(deadZone: new Vector2(0.1f, -0.1f)).FirstInvalidField());
        }

        [Test]
        public void HardLimitInsideDeadZoneIsNamed()
        {
            StringAssert.Contains("Hard limit", Make(hardLimit: new Vector2(0.05f, 0.35f)).FirstInvalidField());
        }

        [Test]
        public void HardLimitEqualToDeadZoneIsNamed()
        {
            StringAssert.Contains("Hard limit", Make(hardLimit: new Vector2(0.1f, 0.1f)).FirstInvalidField());
        }

        [Test]
        public void HardLimitAtHalfIsNamed()
        {
            StringAssert.Contains("Hard limit", Make(hardLimit: new Vector2(0.5f, 0.35f)).FirstInvalidField());
        }

        [TestCase(0f, 14f)]
        [TestCase(14f, -1f)]
        public void EmptyBoundsAreNamed(float x, float y)
        {
            StringAssert.Contains("Level bounds", Make(boundsSize: new Vector2(x, y)).FirstInvalidField());
        }
    }
}
