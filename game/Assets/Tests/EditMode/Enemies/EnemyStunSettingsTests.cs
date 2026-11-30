using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for "Each enemy type has its own stun tuning" (scale and post-stun delay validation).</summary>
    public sealed class EnemyStunSettingsTests
    {
        [TestCase(0f, 0f)]
        [TestCase(0.5f, 0.3f)]
        [TestCase(1f, 0.5f)]
        public void ValidSettingsAreUnchangedWithNoError(float scale, float delay)
        {
            var settings = new EnemyStunSettings(scale, delay);

            EnemyStunSettings result = settings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreSame(settings, result);
        }

        [Test]
        public void DelayDefaultsToZero()
        {
            Assert.AreEqual(0f, new EnemyStunSettings(1f).PostStunDelaySeconds);
        }

        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        public void NegativeAndNaNScaleBecomeZeroAndAreNamed(float scale)
        {
            EnemyStunSettings result = new EnemyStunSettings(scale, 0.5f).Sanitize(out string error);

            StringAssert.Contains("Stun scale", error);
            Assert.AreEqual(0f, result.StunScale);
            Assert.AreEqual(0.5f, result.PostStunDelaySeconds);
        }

        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        public void NegativeAndNaNDelayBecomeZeroAndAreNamed(float delay)
        {
            EnemyStunSettings result = new EnemyStunSettings(1f, delay).Sanitize(out string error);

            StringAssert.Contains("Post-stun delay", error);
            Assert.AreEqual(0f, result.PostStunDelaySeconds);
            Assert.AreEqual(1f, result.StunScale);
        }
    }
}
