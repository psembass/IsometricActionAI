using Game.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Cameras
{
    /// <summary>EditMode coverage for the ground / screen conversion (yaw 45, pitch 45).</summary>
    public sealed class ScreenPlaneTests
    {
        private static readonly ScreenPlane Plane = new ScreenPlane(45f, 45f, 6.95f, 16f / 9f);

        [Test]
        public void GroundTowardScreenRightIsPureHorizontal()
        {
            // Camera right at yaw 45 on the ground is (x, z) = (0.707, -0.707).
            Vector2 screen = Plane.GroundToScreen(new Vector2(1f, -1f));

            Assert.AreEqual(Mathf.Sqrt(2f), screen.x, 1e-4f);
            Assert.AreEqual(0f, screen.y, 1e-4f);
        }

        [Test]
        public void GroundTowardScreenUpIsVerticalAndFlattenedByPitch()
        {
            // 1 m of ground away from the camera is sin(45) = 0.707 m up the screen.
            Vector2 screen = Plane.GroundToScreen(new Vector2(0.70710678f, 0.70710678f));

            Assert.AreEqual(0f, screen.x, 1e-4f);
            Assert.AreEqual(0.70710678f, screen.y, 1e-4f);
        }

        [Test]
        public void ConvertingBackReturnsTheSameGroundPoint()
        {
            var ground = new Vector2(3.2f, -7.1f);

            Vector2 back = Plane.ScreenToGround(Plane.GroundToScreen(ground));

            Assert.AreEqual(ground.x, back.x, 1e-4f);
            Assert.AreEqual(ground.y, back.y, 1e-4f);
        }

        [Test]
        public void ViewExtentsComeFromSizeAndAspect()
        {
            Assert.AreEqual(6.95f, Plane.HalfHeight, 1e-5f);
            Assert.AreEqual(6.95f * 16f / 9f, Plane.HalfWidth, 1e-4f);
            Assert.AreEqual(2f * 6.95f, Plane.Height, 1e-5f);
            Assert.IsTrue(Plane.IsValid);
        }

        [Test]
        public void FlatPitchIsNotValid()
        {
            Assert.IsFalse(new ScreenPlane(45f, 0f, 6.95f, 1.78f).IsValid);
        }
    }
}
