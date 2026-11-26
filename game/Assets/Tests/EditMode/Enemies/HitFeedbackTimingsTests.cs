using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for "Invalid or missing hit feedback configuration is reported" (negative values).</summary>
    public sealed class HitFeedbackTimingsTests
    {
        private static HitFeedbackTimings Make(float flash = 0.1f, float shake = 0.15f, float amplitude = 0.05f, float frequency = 30f, float push = 0.08f)
        {
            return new HitFeedbackTimings(flash, Color.white, shake, amplitude, frequency, push);
        }

        [Test]
        public void ValidTimingsAreUnchangedAndHaveNoError()
        {
            HitFeedbackTimings timings = Make();

            HitFeedbackTimings result = timings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreSame(timings, result);
            Assert.AreEqual(0.1f, result.FlashSeconds);
            Assert.AreEqual(0.15f, result.ShakeSeconds);
            Assert.AreEqual(0.05f, result.ShakeAmplitude);
            Assert.AreEqual(30f, result.ShakeFrequency);
            Assert.AreEqual(0.08f, result.PushDistance);
            Assert.AreEqual(Color.white, result.FlashColor);
        }

        [Test]
        public void ZeroIsValid()
        {
            HitFeedbackTimings result = Make(0f, 0f, 0f, 0f, 0f).Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreEqual(0f, result.FlashSeconds);
        }

        [Test]
        public void NegativeFlashSecondsBecomesZeroAndIsNamed()
        {
            HitFeedbackTimings result = Make(flash: -1f).Sanitize(out string error);

            Assert.AreEqual(0f, result.FlashSeconds);
            Assert.AreEqual(0.15f, result.ShakeSeconds);
            StringAssert.Contains("Flash seconds", error);
        }

        [Test]
        public void NegativeShakeSecondsBecomesZeroAndIsNamed()
        {
            HitFeedbackTimings result = Make(shake: -1f).Sanitize(out string error);

            Assert.AreEqual(0f, result.ShakeSeconds);
            StringAssert.Contains("Shake seconds", error);
        }

        [Test]
        public void NegativeAmplitudeBecomesZeroAndIsNamed()
        {
            HitFeedbackTimings result = Make(amplitude: -0.1f).Sanitize(out string error);

            Assert.AreEqual(0f, result.ShakeAmplitude);
            StringAssert.Contains("Shake amplitude", error);
        }

        [Test]
        public void NegativeFrequencyBecomesZeroAndIsNamed()
        {
            HitFeedbackTimings result = Make(frequency: -5f).Sanitize(out string error);

            Assert.AreEqual(0f, result.ShakeFrequency);
            StringAssert.Contains("Shake frequency", error);
        }

        [Test]
        public void NegativePushDistanceBecomesZeroAndIsNamed()
        {
            HitFeedbackTimings result = Make(push: -0.1f).Sanitize(out string error);

            Assert.AreEqual(0f, result.PushDistance);
            StringAssert.Contains("Push distance", error);
        }

        [Test]
        public void NanBecomesZeroAndIsNamed()
        {
            HitFeedbackTimings result = Make(flash: float.NaN).Sanitize(out string error);

            Assert.AreEqual(0f, result.FlashSeconds);
            StringAssert.Contains("Flash seconds", error);
        }

        [Test]
        public void SeveralBadFieldsAreAllZeroedAndTheFirstIsNamed()
        {
            HitFeedbackTimings result = Make(-1f, -2f, -3f, -4f, -5f).Sanitize(out string error);

            Assert.AreEqual(0f, result.FlashSeconds);
            Assert.AreEqual(0f, result.ShakeSeconds);
            Assert.AreEqual(0f, result.ShakeAmplitude);
            Assert.AreEqual(0f, result.ShakeFrequency);
            Assert.AreEqual(0f, result.PushDistance);
            StringAssert.Contains("Flash seconds", error);
        }
    }
}
