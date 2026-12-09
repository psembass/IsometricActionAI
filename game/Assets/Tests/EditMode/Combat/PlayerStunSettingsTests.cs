using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for "Stun tuning comes from a validated configuration".</summary>
    public sealed class PlayerStunSettingsTests
    {
        [Test]
        public void ValidSettingsAreUnchangedWithNoError()
        {
            var settings = new PlayerStunSettings(0.6f, 1f, 0.05f);

            PlayerStunSettings result = settings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreSame(settings, result);
        }

        [TestCase(-1f, "Max stun")]
        [TestCase(float.NaN, "Max stun")]
        public void BadMaxStunIsNamedAndUsedAsZero(float value, string field)
        {
            PlayerStunSettings result = new PlayerStunSettings(value, 1f, 0.05f).Sanitize(out string error);

            StringAssert.Contains(field, error);
            Assert.AreEqual(0f, result.MaxStunSeconds);
            Assert.AreEqual(1f, result.ImmunitySeconds);
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void BadImmunityIsNamedAndUsedAsZero(float value)
        {
            PlayerStunSettings result = new PlayerStunSettings(0.6f, value, 0.05f).Sanitize(out string error);

            StringAssert.Contains("Stun immunity", error);
            Assert.AreEqual(0f, result.ImmunitySeconds);
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        public void BadHitCrossfadeIsNamedAndUsedAsZero(float value)
        {
            PlayerStunSettings result = new PlayerStunSettings(0.6f, 1f, value).Sanitize(out string error);

            StringAssert.Contains("Hit crossfade", error);
            Assert.AreEqual(0f, result.HitCrossfadeSeconds);
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void BadPostHitInvulnerabilityIsNamedAndUsedAsZero(float value)
        {
            PlayerStunSettings result = new PlayerStunSettings(0.6f, 1f, 0.05f, value).Sanitize(out string error);

            StringAssert.Contains("Post-hit invulnerability", error);
            Assert.AreEqual(0f, result.PostHitInvulnerabilitySeconds);
        }
    }
}
