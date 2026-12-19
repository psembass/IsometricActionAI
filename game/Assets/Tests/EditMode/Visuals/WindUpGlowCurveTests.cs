using Game.Visuals;
using NUnit.Framework;

namespace Game.Tests.EditMode.Visuals
{
    public sealed class WindUpGlowCurveTests
    {
        private const float BuildUpMax = 0.5f;
        private const float FlashStart = 0.8f;

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void IsOffWithoutProgress(float progress)
        {
            Assert.AreEqual(0f, WindUpGlowCurve.Evaluate(progress, BuildUpMax, FlashStart));
        }

        [Test]
        public void BuildsUpSlowlyThenFaster()
        {
            float quarter = WindUpGlowCurve.Evaluate(0.2f, BuildUpMax, FlashStart);
            float half = WindUpGlowCurve.Evaluate(0.4f, BuildUpMax, FlashStart);
            Assert.Greater(half, quarter * 3f, "ease-in: doubling progress more than triples the glow");
            Assert.AreEqual(BuildUpMax * 0.25f, half, 1e-5f);
        }

        [Test]
        public void StaysBelowTheBuildUpMaxBeforeTheFlash()
        {
            Assert.Less(WindUpGlowCurve.Evaluate(0.79f, BuildUpMax, FlashStart), BuildUpMax);
        }

        [TestCase(0.8f)]
        [TestCase(0.95f)]
        [TestCase(1f)]
        [TestCase(2f)]
        public void FlashesAtFullStrengthAtTheEnd(float progress)
        {
            Assert.AreEqual(1f, WindUpGlowCurve.Evaluate(progress, BuildUpMax, FlashStart));
        }
    }
}
