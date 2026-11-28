using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for "Death tuning is designer-editable and validated".</summary>
    public sealed class PlayerDeathTimingsTests
    {
        [Test]
        public void DefaultsAreValid()
        {
            PlayerDeathTimings result = new PlayerDeathTimings(2f, 0.1f).Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreEqual(2f, result.PromptDelaySeconds);
            Assert.AreEqual(0.1f, result.DeathCrossfadeSeconds);
        }

        [Test]
        public void NegativeDelayBecomesZeroAndIsNamed()
        {
            PlayerDeathTimings result = new PlayerDeathTimings(-1f, 0.1f).Sanitize(out string error);

            Assert.AreEqual(0f, result.PromptDelaySeconds);
            Assert.AreEqual(0.1f, result.DeathCrossfadeSeconds);
            StringAssert.Contains("Prompt delay", error);
        }

        [Test]
        public void NanCrossfadeBecomesZeroAndIsNamed()
        {
            PlayerDeathTimings result = new PlayerDeathTimings(2f, float.NaN).Sanitize(out string error);

            Assert.AreEqual(0f, result.DeathCrossfadeSeconds);
            Assert.AreEqual(2f, result.PromptDelaySeconds);
            StringAssert.Contains("Death crossfade", error);
        }

        [Test]
        public void ZeroFallbackIsValid()
        {
            PlayerDeathTimings result = PlayerDeathTimings.Zero.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreEqual(0f, result.PromptDelaySeconds);
            Assert.AreEqual(0f, result.DeathCrossfadeSeconds);
        }
    }
}
