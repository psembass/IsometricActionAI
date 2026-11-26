using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the limited turn rate.</summary>
    public sealed class FacingSolverTests
    {
        [Test]
        public void YawChangeIsCappedAtTurnSpeedTimesDt()
        {
            float yaw = FacingSolver.Step(0f, Vector3.back, 300f, 0.1f);

            Assert.AreEqual(30f, yaw, 1e-3f);
        }

        [Test]
        public void SmallTurnReachesTheTargetWithoutOvershoot()
        {
            float yaw = FacingSolver.Step(0f, Vector3.right, 540f, 1f);

            Assert.AreEqual(90f, yaw, 1e-3f);
        }

        [TestCase(30f)]
        [TestCase(144f)]
        public void HalfTurnAt300DegreesPerSecondTakesPointSixSeconds(float fps)
        {
            float dt = 1f / fps;
            float yaw = 0f;
            float elapsed = 0f;

            while (Mathf.Abs(Mathf.DeltaAngle(yaw, 180f)) > 1e-3f && elapsed < 2f)
            {
                yaw = FacingSolver.Step(yaw, Vector3.back, 300f, dt);
                elapsed += dt;
            }

            Assert.AreEqual(0.6f, elapsed, dt + 1e-3f);
        }

        [Test]
        public void TakesTheShortWayRound()
        {
            float yaw = FacingSolver.Step(350f, new Vector3(Mathf.Sin(10f * Mathf.Deg2Rad), 0f, Mathf.Cos(10f * Mathf.Deg2Rad)), 1000f, 1f);

            Assert.AreEqual(10f, Mathf.Repeat(yaw, 360f), 1e-3f);

            float partial = FacingSolver.Step(350f, new Vector3(Mathf.Sin(10f * Mathf.Deg2Rad), 0f, Mathf.Cos(10f * Mathf.Deg2Rad)), 10f, 1f);
            Assert.AreEqual(360f, partial, 1e-3f);
        }

        [Test]
        public void ZeroDirectionKeepsTheYaw()
        {
            Assert.AreEqual(123f, FacingSolver.Step(123f, Vector3.zero, 540f, 0.1f));
        }

        [Test]
        public void VerticalDirectionIsIgnored()
        {
            Assert.AreEqual(77f, FacingSolver.Step(77f, Vector3.up, 540f, 0.1f));

            float flat = FacingSolver.Step(0f, new Vector3(1f, 0f, 1f), 1000f, 1f);
            float tilted = FacingSolver.Step(0f, new Vector3(1f, 5f, 1f), 1000f, 1f);
            Assert.AreEqual(flat, tilted, 1e-4f);
        }
    }
}
