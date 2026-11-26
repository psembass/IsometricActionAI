using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for "AI tuning is validated".</summary>
    public sealed class EnemyAiSettingsTests
    {
        private static EnemyAiSettings Assassin() => new EnemyAiSettings(4.5f, 40f, 540f, 8f, 12f, 1.6f, 0.3f);

        [Test]
        public void ValidSettingsAreUnchangedAndHaveNoError()
        {
            EnemyAiSettings settings = Assassin();

            EnemyAiSettings result = settings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreSame(settings, result);
        }

        [TestCase(-1f, 40f, 540f, 8f, 12f, 1.6f, 0.3f, "Move speed")]
        [TestCase(4.5f, -1f, 540f, 8f, 12f, 1.6f, 0.3f, "Acceleration")]
        [TestCase(4.5f, 40f, -1f, 8f, 12f, 1.6f, 0.3f, "Turn speed")]
        [TestCase(4.5f, 40f, 540f, -1f, 12f, 1.6f, 0.3f, "Aggro radius")]
        [TestCase(4.5f, 40f, 540f, 8f, -1f, 1.6f, 0.3f, "Lose aggro radius")]
        [TestCase(4.5f, 40f, 540f, 8f, 12f, -1f, 0.3f, "Attack range")]
        [TestCase(4.5f, 40f, 540f, 8f, 12f, 1.6f, -1f, "Attack exit margin")]
        public void NegativeFieldBecomesZeroAndIsNamed(
            float move, float accel, float turn, float aggro, float lose, float range, float margin, string field)
        {
            var settings = new EnemyAiSettings(move, accel, turn, aggro, lose, range, margin);

            EnemyAiSettings result = settings.Sanitize(out string error);

            StringAssert.Contains(field, error);
            Assert.AreNotSame(settings, result);
            // A negative lose radius becomes 0 and is then raised to the aggro radius, so it is checked separately.
            if (field != "Lose aggro radius")
            {
                float[] fixedValues =
                {
                    result.MoveSpeed, result.Acceleration, result.TurnSpeedDegrees, result.AggroRadius,
                    result.LoseAggroRadius, result.AttackRange, result.AttackExitMargin,
                };
                Assert.Contains(0f, fixedValues);
            }
            else
            {
                Assert.AreEqual(8f, result.LoseAggroRadius);
            }
        }

        [Test]
        public void NaNFieldBecomesZeroAndIsNamed()
        {
            var settings = new EnemyAiSettings(float.NaN, 40f, 540f, 8f, 12f, 1.6f, 0.3f);

            EnemyAiSettings result = settings.Sanitize(out string error);

            StringAssert.Contains("Move speed", error);
            Assert.AreEqual(0f, result.MoveSpeed);
        }

        [Test]
        public void LoseRadiusBelowAggroRadiusIsRaisedAndNamed()
        {
            var settings = new EnemyAiSettings(4.5f, 40f, 540f, 8f, 5f, 1.6f, 0.3f);

            EnemyAiSettings result = settings.Sanitize(out string error);

            StringAssert.Contains("Lose aggro radius", error);
            Assert.AreEqual(8f, result.LoseAggroRadius);
        }

        [Test]
        public void AttackRangeAboveAggroRadiusIsLoweredAndNamed()
        {
            var settings = new EnemyAiSettings(4.5f, 40f, 540f, 8f, 12f, 9f, 0.3f);

            EnemyAiSettings result = settings.Sanitize(out string error);

            StringAssert.Contains("Attack range", error);
            Assert.AreEqual(8f, result.AttackRange);
        }
    }
}
