using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the shake scenarios of the enemy-hit-feedback spec.</summary>
    public sealed class HitShakeTests
    {
        private const float Tolerance = 0.0001f;

        private static HitShake Make(float shakeSeconds = 0.15f, float amplitude = 0.05f, float frequency = 30f, float push = 0.08f)
        {
            return new HitShake(new HitFeedbackTimings(0.1f, Color.white, shakeSeconds, amplitude, frequency, push));
        }

        [Test]
        public void StartsInactiveWithZeroOffset()
        {
            HitShake shake = Make();

            Assert.IsFalse(shake.IsActive);
            Assert.AreEqual(Vector3.zero, shake.Offset);
        }

        [Test]
        public void OffsetIsExactlyZeroAtAndAfterTheShakeTime()
        {
            HitShake shake = Make();
            shake.Trigger(Vector3.forward);

            shake.Tick(0.15f);
            Assert.IsFalse(shake.IsActive);
            Assert.AreEqual(Vector3.zero, shake.Offset);

            shake.Tick(1f);
            Assert.AreEqual(Vector3.zero, shake.Offset);
        }

        [Test]
        public void SizeNeverExceedsPushPlusAmplitudeWhenSampledEveryMillisecond()
        {
            HitShake shake = Make();
            shake.Trigger(new Vector3(1f, 0f, 1f));
            float max = shake.Offset.magnitude;

            for (int i = 0; i < 200; i++)
            {
                shake.Tick(0.001f);
                max = Mathf.Max(max, shake.Offset.magnitude);
            }

            Assert.LessOrEqual(max, 0.13f + Tolerance);
            Assert.Greater(max, 0f);
        }

        [Test]
        public void PushPartPointsAlongTheGivenDirection()
        {
            // Frequency 0 removes the jitter, leaving only the push.
            HitShake shake = Make(frequency: 0f);

            shake.Trigger(new Vector3(0f, 0f, 2f));

            Assert.AreEqual(0.08f, shake.Offset.z, Tolerance);
            Assert.AreEqual(0f, shake.Offset.x, Tolerance);
            Assert.AreEqual(0f, shake.Offset.y, Tolerance);
        }

        [Test]
        public void PushIsFlattenedToTheGroundPlane()
        {
            HitShake shake = Make(frequency: 0f);

            shake.Trigger(new Vector3(0f, 5f, 1f));

            Assert.AreEqual(0f, shake.Offset.y, Tolerance);
            Assert.AreEqual(0.08f, shake.Offset.z, Tolerance);
        }

        [Test]
        public void ZeroDirectionHasNoPush()
        {
            HitShake shake = Make(frequency: 0f);

            shake.Trigger(Vector3.zero);

            Assert.AreEqual(Vector3.zero, shake.Offset);
        }

        [Test]
        public void ZeroDirectionStillJittersSideways()
        {
            HitShake shake = Make();
            shake.Trigger(Vector3.zero);
            float maxX = 0f;

            for (int i = 0; i < 100; i++)
            {
                shake.Tick(0.001f);
                maxX = Mathf.Max(maxX, Mathf.Abs(shake.Offset.x));
                Assert.AreEqual(0f, shake.Offset.z, Tolerance);
            }

            Assert.Greater(maxX, 0f);
        }

        [Test]
        public void JitterIsPerpendicularToThePush()
        {
            HitShake shake = Make(push: 0f);
            shake.Trigger(Vector3.forward);
            shake.Tick(0.005f);

            // With no push the whole offset is the jitter, which must lie along world X for a +Z push.
            Assert.AreEqual(0f, shake.Offset.z, Tolerance);
            Assert.AreNotEqual(0f, shake.Offset.x);
        }

        [Test]
        public void ReTriggerRestartsTheEnvelope()
        {
            HitShake shake = Make(frequency: 0f);
            shake.Trigger(Vector3.forward);
            shake.Tick(0.1f);
            Assert.Less(shake.Offset.z, 0.08f);

            shake.Trigger(Vector3.forward);

            Assert.AreEqual(0.08f, shake.Offset.z, Tolerance);
            shake.Tick(0.075f);
            Assert.AreEqual(0.04f, shake.Offset.z, Tolerance);
        }

        [Test]
        public void ShakeTimeOfZeroNeverActivates()
        {
            HitShake shake = Make(shakeSeconds: 0f);

            shake.Trigger(Vector3.forward);

            Assert.IsFalse(shake.IsActive);
            Assert.AreEqual(Vector3.zero, shake.Offset);
        }

        [Test]
        public void TickBeforeTriggerDoesNothing()
        {
            HitShake shake = Make();

            shake.Tick(10f);

            Assert.IsFalse(shake.IsActive);
            Assert.AreEqual(Vector3.zero, shake.Offset);
        }
    }
}
