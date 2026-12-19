using System.Collections.Generic;
using Game.Enemies.Waves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies.Waves
{
    /// <summary>EditMode coverage for summon config validation (enemy-summon spec).</summary>
    public sealed class SummonTimingsTests
    {
        private readonly List<string> errors = new List<string>();

        [SetUp]
        public void SetUp() => errors.Clear();

        [Test]
        public void ValidValues_AreKeptWithNoErrors()
        {
            SummonTimings result = new SummonTimings(0.8f, 0.4f, 1f).Sanitize(true, errors, out bool enabled);

            Assert.That(enabled, Is.True);
            Assert.That(errors, Is.Empty);
            Assert.That(result.SummonTime, Is.EqualTo(0.8f));
            Assert.That(result.FadeTime, Is.EqualTo(0.4f));
            Assert.That(result.CircleRadius, Is.EqualTo(1f));
        }

        [Test]
        public void NegativeFadeTime_IsReportedAndClampedToZero()
        {
            SummonTimings result = new SummonTimings(0.8f, -1f, 1f).Sanitize(true, errors, out bool enabled);

            Assert.That(enabled, Is.True);
            Assert.That(result.FadeTime, Is.EqualTo(0f));
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0], Does.Contain("fade time"));
        }

        [Test]
        public void NegativeSummonTime_IsReportedAndClampedToZero()
        {
            SummonTimings result = new SummonTimings(-0.5f, 0.4f, 1f).Sanitize(true, errors, out _);

            Assert.That(result.SummonTime, Is.EqualTo(0f));
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0], Does.Contain("summon time"));
        }

        [Test]
        public void NaNSummonTime_IsReportedAndClampedToZero()
        {
            SummonTimings result = new SummonTimings(float.NaN, 0.4f, 1f).Sanitize(true, errors, out _);

            Assert.That(result.SummonTime, Is.EqualTo(0f));
            Assert.That(errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void MissingPrefab_IsReportedAndTurnsSummoningOff()
        {
            new SummonTimings(0.8f, 0.4f, 1f).Sanitize(false, errors, out bool enabled);

            Assert.That(enabled, Is.False);
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0], Does.Contain("circle prefab"));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void RadiusNotAboveZero_IsReportedAndTurnsSummoningOff(float radius)
        {
            new SummonTimings(0.8f, 0.4f, radius).Sanitize(true, errors, out bool enabled);

            Assert.That(enabled, Is.False);
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0], Does.Contain("circle radius"));
        }
    }
}
