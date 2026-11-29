using Game.Movement;
using NUnit.Framework;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>EditMode coverage for the jump height requirement: the apex must not depend on the frame rate.</summary>
    public sealed class VerticalMotionTests
    {
        private const float Gravity = -25f;
        private const float Height = 1.2f;

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void JumpPeaksAtItsConfiguredHeightAtAnyFrameRate(int fps)
        {
            float dt = 1f / fps;
            var timings = new MobilityTimings(jumpHeight: Height, gravity: Gravity);
            float velocity = timings.LaunchSpeed;
            float y = 0f;
            float peak = 0f;

            for (int i = 0; i < fps * 2 && (i == 0 || y > 0f); i++)
            {
                VerticalStep step = VerticalMotion.Step(velocity, Gravity, dt);
                y += step.Displacement;
                velocity = step.Velocity;
                peak = System.Math.Max(peak, y);
            }

            Assert.AreEqual(Height, peak, 0.05f);
        }

        [Test]
        public void JumpLandsBackOnTheGround()
        {
            float dt = 1f / 60f;
            float velocity = new MobilityTimings(jumpHeight: Height, gravity: Gravity).LaunchSpeed;
            float y = 0f;
            int ticks = 0;

            do
            {
                VerticalStep step = VerticalMotion.Step(velocity, Gravity, dt);
                y += step.Displacement;
                velocity = step.Velocity;
                ticks++;
            }
            while (y > 0f && ticks < 600);

            // Time of flight is 2 v0 / g, about 0.62 s.
            Assert.AreEqual(0.62f, ticks * dt, 0.03f);
        }

        [Test]
        public void GroundedClampMatchesTheOldBehaviour()
        {
            // Old code: grounded and falling sets the velocity to -2 and moves by -2 · dt, adding no gravity.
            VerticalStep step = VerticalMotion.Step(-7f, Gravity, 0.016f, grounded: true, groundedVelocity: -2f);

            Assert.AreEqual(-2f, step.Velocity);
            Assert.AreEqual(-2f * 0.016f, step.Displacement, 1e-7f);
        }

        [Test]
        public void GroundedWhileRisingIsNotClamped()
        {
            // The takeoff frame: the controller still reports grounded, but the launch speed must win.
            VerticalStep step = VerticalMotion.Step(7.7f, Gravity, 0.016f, grounded: true, groundedVelocity: -2f);

            Assert.AreEqual(7.7f + Gravity * 0.016f, step.Velocity, 1e-5f);
            Assert.Greater(step.Displacement, 0f);
        }

        [Test]
        public void AirborneStepIsTheMidpoint()
        {
            VerticalStep step = VerticalMotion.Step(10f, -20f, 0.5f);

            Assert.AreEqual(0f, step.Velocity, 1e-6f);
            Assert.AreEqual(2.5f, step.Displacement, 1e-6f);
        }
    }
}
