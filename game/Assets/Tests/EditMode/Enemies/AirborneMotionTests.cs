using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>
    /// EditMode coverage for the launcher-juggle enemy-airborne rules on the plain C# motion: launch, hang, fall,
    /// hold, slam, drop and freezing. Times are 60 fps frames.
    /// </summary>
    public sealed class AirborneMotionTests
    {
        private const float Tolerance = 1e-4f;
        private const float Gravity = 20f;

        private static float F(int frames) => frames / 60f;

        private static AirborneMotion Launched(float height = 2f, int rise = 18, int hang = 30)
        {
            var motion = new AirborneMotion();
            motion.Launch(height, F(rise), F(hang), Gravity);
            return motion;
        }

        private static void Frames(AirborneMotion motion, int count)
        {
            for (int i = 0; i < count; i++)
            {
                motion.Tick(F(1));
            }
        }

        [Test]
        public void LaunchRisesToItsHeightHangsThenFalls()
        {
            AirborneMotion motion = Launched();
            Assert.IsTrue(motion.IsAirborne);

            motion.Tick(F(18));
            Assert.AreEqual(2f, motion.Height, Tolerance);
            Assert.AreEqual(AirborneMotion.Phase.Hanging, motion.State);

            motion.Tick(F(29));
            Assert.AreEqual(2f, motion.Height, Tolerance, "still hanging one frame before the hang ends");

            motion.Tick(F(2));
            Assert.AreEqual(AirborneMotion.Phase.Falling, motion.State);
            Assert.Less(motion.Height, 2f);
        }

        [Test]
        public void WithoutAHangItFallsRightAfterTheRise()
        {
            AirborneMotion motion = Launched(hang: 0);

            motion.Tick(F(18));
            Assert.AreEqual(2f, motion.Height, Tolerance);

            motion.Tick(F(1));
            Assert.AreEqual(AirborneMotion.Phase.Falling, motion.State);
            Assert.Less(motion.Height, 2f);
        }

        [Test]
        public void RiseEasesOut()
        {
            AirborneMotion motion = Launched();

            motion.Tick(F(9));

            Assert.AreEqual(1.5f, motion.Height, Tolerance, "halfway through the rise it has covered three quarters");
        }

        [Test]
        public void FallLandsUnderGravityAndRaisesLandedOnce()
        {
            AirborneMotion motion = Launched();
            int landed = 0;
            motion.Landed += () => landed++;
            motion.Tick(F(18 + 30));

            // 2 m at 20 m/s² takes about 0.45 s (27 frames); allow a few frames of step error.
            Frames(motion, 25);
            Assert.IsTrue(motion.IsAirborne);
            Frames(motion, 5);

            Assert.IsFalse(motion.IsAirborne);
            Assert.AreEqual(0f, motion.Height);
            Assert.AreEqual(1, landed);
            Frames(motion, 5);
            Assert.AreEqual(1, landed);
        }

        [Test]
        public void HoldStopsTheFallWhereItIs()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18 + 30));
            Frames(motion, 10);
            float height = motion.Height;
            Assert.Less(height, 2f);

            motion.Hold(F(24));
            Frames(motion, 23);
            Assert.AreEqual(height, motion.Height, Tolerance);

            Frames(motion, 2);
            Assert.Less(motion.Height, height);
        }

        [Test]
        public void HoldNeverShortensAHang()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18));

            motion.Hold(F(5));
            Frames(motion, 29);

            Assert.AreEqual(AirborneMotion.Phase.Hanging, motion.State);
        }

        [Test]
        public void HoldExtendsAShorterHang()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18 + 20)); // 10 frames of hang left

            motion.Hold(F(24));
            Frames(motion, 23);

            Assert.AreEqual(AirborneMotion.Phase.Hanging, motion.State);
            Assert.AreEqual(2f, motion.Height, Tolerance);
        }

        [Test]
        public void HoldOnTheGroundDoesNothing()
        {
            var motion = new AirborneMotion();

            motion.Hold(F(24));
            motion.Tick(F(1));

            Assert.IsFalse(motion.IsAirborne);
            Assert.AreEqual(0f, motion.Height);
        }

        [Test]
        public void SlamReachesTheGroundAtItsSpeed()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18));
            int landed = 0;
            motion.Landed += () => landed++;

            motion.Slam(20f);
            motion.Tick(0.05f);
            Assert.AreEqual(1f, motion.Height, Tolerance);

            motion.Tick(0.05f);
            Assert.IsFalse(motion.IsAirborne);
            Assert.AreEqual(1, landed);
        }

        [Test]
        public void SlamOnTheGroundDoesNothing()
        {
            var motion = new AirborneMotion();

            motion.Slam(20f);

            Assert.IsFalse(motion.IsAirborne);
        }

        [Test]
        public void HoldDoesNotStopASlam()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18));
            motion.Slam(20f);

            motion.Hold(F(24));
            motion.Tick(0.05f);

            Assert.AreEqual(1f, motion.Height, Tolerance);
        }

        [Test]
        public void LaunchInTheAirLiftsFromTheCurrentHeight()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18 + 30));
            Frames(motion, 15);
            float height = motion.Height;

            motion.Launch(2f, F(18), F(30), Gravity);
            Assert.AreEqual(AirborneMotion.Phase.Rising, motion.State);
            motion.Tick(F(9));
            Assert.AreEqual(height + (2f - height) * 0.75f, motion.Height, Tolerance);

            motion.Tick(F(9));
            Assert.AreEqual(2f, motion.Height, Tolerance);
        }

        [Test]
        public void LaunchBelowTheCurrentHeightHangsWhereItIs()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18));

            motion.Launch(1f, F(18), F(30), Gravity);

            Assert.AreEqual(AirborneMotion.Phase.Hanging, motion.State);
            Assert.AreEqual(2f, motion.Height, Tolerance);
        }

        [Test]
        public void DropEndsTheHangAndFalls()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(18));

            motion.Drop(Gravity);
            motion.Tick(F(1));

            Assert.AreEqual(AirborneMotion.Phase.Falling, motion.State);
            Assert.Less(motion.Height, 2f);
        }

        [Test]
        public void NonPositiveDeltaTimeFreezesTheMotion()
        {
            AirborneMotion motion = Launched();
            motion.Tick(F(5));
            float height = motion.Height;

            motion.Tick(0f);
            motion.Tick(-1f);

            Assert.AreEqual(height, motion.Height);
        }

        [Test]
        public void NonPositiveLaunchHeightDoesNothing()
        {
            var motion = new AirborneMotion();

            motion.Launch(0f, F(18), F(30), Gravity);

            Assert.IsFalse(motion.IsAirborne);
        }
    }
}
