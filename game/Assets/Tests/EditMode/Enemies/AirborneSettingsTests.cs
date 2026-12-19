using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for launcher-juggle's per-type airborne tuning: the launch rule and validation.</summary>
    public sealed class AirborneSettingsTests
    {
        private static AirborneSettings With(
            float launchScale = 1f, float rise = 0.3f, float hang = 0.5f, float gravity = 20f, float slam = 20f, float landing = 0.5f)
        {
            return new AirborneSettings(launchScale, rise, hang, gravity, slam, landing);
        }

        [Test]
        public void LaunchHeightIsTheHitsHeightTimesTheScale()
        {
            Assert.AreEqual(2f, With().LaunchHeightFor(2f, 50, false), 1e-6f);
            Assert.AreEqual(1f, With(launchScale: 0.5f).LaunchHeightFor(2f, 50, false), 1e-6f);
        }

        [Test]
        public void LaunchScaleZeroIsNeverLaunched()
        {
            Assert.AreEqual(0f, With(launchScale: 0f).LaunchHeightFor(2f, 50, false));
        }

        [Test]
        public void ArmoredSwingIsNotLaunched()
        {
            Assert.AreEqual(0f, With().LaunchHeightFor(2f, 50, true));
        }

        [Test]
        public void LethalHitIsNotLaunched()
        {
            Assert.AreEqual(0f, With().LaunchHeightFor(2f, 0, false));
        }

        [Test]
        public void DefaultsAreValid()
        {
            var settings = new EnemyStunSettings(1f);

            settings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreEqual(14f, settings.Airborne.FallGravity);
            Assert.AreEqual(18f / 60f, settings.Airborne.RiseSeconds, 1e-6f);
            Assert.AreEqual(0f, settings.Airborne.HangSeconds, "no hang: the rise slows into the fall");
            Assert.AreEqual(45f / 60f, settings.Airborne.LandingStunSeconds, 1e-6f);
        }

        [Test]
        public void ZeroGravityIsReportedAndReplacedByTheDefault()
        {
            EnemyStunSettings result = new EnemyStunSettings(1f, 0f, 1f, With(gravity: 0f)).Sanitize(out string error);

            StringAssert.Contains("Fall gravity", error);
            Assert.AreEqual(EnemyStunSettings.DefaultFallGravity, result.Airborne.FallGravity);
        }

        [Test]
        public void ZeroRiseAndSlamSpeedAreReported()
        {
            StringAssert.Contains("Launch rise", Error(With(rise: 0f)));
            StringAssert.Contains("Slam speed", Error(With(slam: -1f)));
        }

        [Test]
        public void NegativeLaunchScaleHangAndLandingStunAreReportedAsZero()
        {
            StringAssert.Contains("Launch scale", Error(With(launchScale: -1f)));
            StringAssert.Contains("Launch hang", Error(With(hang: -1f)));
            StringAssert.Contains("Landing stun", Error(With(landing: -1f)));

            EnemyStunSettings result = new EnemyStunSettings(1f, 0f, 1f, With(landing: -1f)).Sanitize(out _);
            Assert.AreEqual(0f, result.Airborne.LandingStunSeconds);
        }

        private static string Error(AirborneSettings airborne)
        {
            new EnemyStunSettings(1f, 0f, 1f, airborne).Sanitize(out string error);
            return error;
        }

        [Test]
        public void HitstopFreezesALivingEnemysMotion()
        {
            Assert.IsTrue(EnemyAirborne.MotionFrozen(false, true));
            Assert.IsFalse(EnemyAirborne.MotionFrozen(false, false));
        }

        [Test]
        public void ACorpseFallsThroughHitstop()
        {
            Assert.IsFalse(EnemyAirborne.MotionFrozen(true, true), "a dead enemy's hitstop is never counted down");
        }
    }
}
