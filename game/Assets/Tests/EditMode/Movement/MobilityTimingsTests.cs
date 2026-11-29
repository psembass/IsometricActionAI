using Game.Movement;
using NUnit.Framework;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>EditMode coverage for "Invalid dash tuning is rejected" and the jump configuration rules.</summary>
    public sealed class MobilityTimingsTests
    {
        [Test]
        public void DefaultsAreValid()
        {
            Assert.IsNull(new MobilityTimings().Validate());
        }

        [Test]
        public void DefaultsMatchTheDesign()
        {
            var timings = new MobilityTimings();

            Assert.AreEqual(4f, timings.DashDistance);
            Assert.AreEqual(0.3f, timings.DashDuration);
            Assert.AreEqual(0.15f, timings.DashRecovery);
            Assert.AreEqual(0f, timings.InvulnerabilityStart);
            Assert.AreEqual(0.25f, timings.InvulnerabilityEnd);
            Assert.AreEqual(0.4f, timings.DashCooldown);
            Assert.AreEqual(1.2f, timings.JumpHeight);
            Assert.AreEqual(0.1f, timings.LandingDuration);
        }

        [Test]
        public void LaunchSpeedReachesTheJumpHeight()
        {
            var timings = new MobilityTimings(jumpHeight: 1.2f, gravity: -25f);

            // v² / (2g) = h
            Assert.AreEqual(1.2f, timings.LaunchSpeed * timings.LaunchSpeed / 50f, 1e-4f);
        }

        [Test]
        public void ZeroDurationNamesTheDashDuration()
        {
            StringAssert.Contains("Dash duration", new MobilityTimings(dashDuration: 0f).Validate());
        }

        [Test]
        public void WindowEndPastTheDashNamesTheWindowEnd()
        {
            string error = new MobilityTimings(dashDuration: 0.3f, invulnerabilityEnd: 0.4f).Validate();

            StringAssert.Contains("invulnerability window end", error);
        }

        [Test]
        public void WindowEndingExactlyAtTheDashEndIsValid()
        {
            Assert.IsNull(new MobilityTimings(dashDuration: 0.3f, invulnerabilityEnd: 0.3f).Validate());
        }

        [Test]
        public void WindowStartAfterItsEndIsRejected()
        {
            string error = new MobilityTimings(invulnerabilityStart: 0.2f, invulnerabilityEnd: 0.1f).Validate();

            StringAssert.Contains("invulnerability window start", error);
        }

        [Test]
        public void NegativeWindowStartIsRejected()
        {
            StringAssert.Contains("invulnerability window start", new MobilityTimings(invulnerabilityStart: -0.1f).Validate());
        }

        [Test]
        public void NegativeDashValuesAreRejectedByName()
        {
            StringAssert.Contains("Dash distance", new MobilityTimings(dashDistance: -1f).Validate());
            StringAssert.Contains("Dash recovery", new MobilityTimings(dashRecovery: -0.1f).Validate());
            StringAssert.Contains("Dash cooldown", new MobilityTimings(dashCooldown: -0.1f).Validate());
            StringAssert.Contains("Dash crossfade", new MobilityTimings(dashCrossfade: -0.1f).Validate());
        }

        [Test]
        public void ZeroRecoveryCooldownAndDistanceAreValid()
        {
            Assert.IsNull(new MobilityTimings(dashDistance: 0f, dashRecovery: 0f, dashCooldown: 0f, dashCrossfade: 0f).Validate());
        }

        [Test]
        public void ZeroJumpHeightNamesTheJumpHeight()
        {
            StringAssert.Contains("Jump height", new MobilityTimings(jumpHeight: 0f).Validate());
        }

        [Test]
        public void NegativeJumpValuesAreRejectedByName()
        {
            StringAssert.Contains("Landing duration", new MobilityTimings(landingDuration: -0.1f).Validate());
            StringAssert.Contains("Jump crossfade", new MobilityTimings(jumpCrossfade: -0.1f).Validate());
            StringAssert.Contains("Land crossfade", new MobilityTimings(landCrossfade: -0.1f).Validate());
        }

        [Test]
        public void ZeroLandingDurationIsValid()
        {
            Assert.IsNull(new MobilityTimings(landingDuration: 0f).Validate());
        }

        [Test]
        public void NonNegativeGravityIsRejected()
        {
            StringAssert.Contains("Gravity", new MobilityTimings(gravity: 0f).Validate());
        }

        [Test]
        public void NaNIsRejected()
        {
            Assert.IsNotNull(new MobilityTimings(dashDuration: float.NaN).Validate());
            Assert.IsNotNull(new MobilityTimings(jumpHeight: float.NaN).Validate());
        }
    }
}
