using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for "Death timing is designer-editable and validated" (negative values).</summary>
    public sealed class DeathTimingsTests
    {
        [Test]
        public void ValidTimingsAreUnchangedAndHaveNoError()
        {
            var timings = new DeathTimings(2.5f, 1f, 0.6f);

            DeathTimings result = timings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreEqual(2.5f, result.LingerSeconds);
            Assert.AreEqual(1f, result.SinkSeconds);
            Assert.AreEqual(0.6f, result.SinkDistance);
        }

        [Test]
        public void ZeroIsValid()
        {
            DeathTimings result = new DeathTimings(0f, 0f, 0f).Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreEqual(0f, result.LingerSeconds);
        }

        [Test]
        public void NegativeLingerBecomesZeroAndIsNamed()
        {
            DeathTimings result = new DeathTimings(-1f, 1f, 0.6f).Sanitize(out string error);

            Assert.AreEqual(0f, result.LingerSeconds);
            Assert.AreEqual(1f, result.SinkSeconds);
            StringAssert.Contains("Linger", error);
        }

        [Test]
        public void NegativeSinkSecondsBecomesZeroAndIsNamed()
        {
            DeathTimings result = new DeathTimings(2.5f, -1f, 0.6f).Sanitize(out string error);

            Assert.AreEqual(0f, result.SinkSeconds);
            Assert.AreEqual(2.5f, result.LingerSeconds);
            StringAssert.Contains("Sink seconds", error);
        }

        [Test]
        public void NegativeSinkDistanceBecomesZeroAndIsNamed()
        {
            DeathTimings result = new DeathTimings(2.5f, 1f, -0.6f).Sanitize(out string error);

            Assert.AreEqual(0f, result.SinkDistance);
            StringAssert.Contains("Sink distance", error);
        }

        [Test]
        public void NanBecomesZeroAndIsNamed()
        {
            DeathTimings result = new DeathTimings(float.NaN, 1f, 0.6f).Sanitize(out string error);

            Assert.AreEqual(0f, result.LingerSeconds);
            StringAssert.Contains("Linger", error);
        }

        [Test]
        public void SeveralBadFieldsAreAllZeroedAndTheFirstIsNamed()
        {
            DeathTimings result = new DeathTimings(-1f, -2f, -3f).Sanitize(out string error);

            Assert.AreEqual(0f, result.LingerSeconds);
            Assert.AreEqual(0f, result.SinkSeconds);
            Assert.AreEqual(0f, result.SinkDistance);
            StringAssert.Contains("Linger", error);
        }
    }
}
