using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for "Swing tuning is validated", using the Orc Assassin example values.</summary>
    public sealed class EnemyAttackSettingsTests
    {
        private static readonly Vector3 Center = new Vector3(0f, 1f, 1f);
        private static readonly Vector3 Size = new Vector3(1.2f, 1.5f, 1.4f);

        private static EnemyAttackSettings Make(
            int damage = 8,
            float windUp = 0.35f,
            float active = 0.10f,
            float recovery = 0.40f,
            float cooldown = 0.60f,
            float tolerance = 20f,
            Vector3? center = null,
            Vector3? size = null,
            float playerStun = 0.3f)
        {
            return new EnemyAttackSettings(damage, windUp, active, recovery, cooldown, center ?? Center, size ?? Size, tolerance, playerStun);
        }

        [Test]
        public void StunDefaultsToNoStun()
        {
            var settings = new EnemyAttackSettings(8, 0.35f, 0.10f, 0.40f, 0.60f, Center, Size, 20f);

            Assert.AreEqual(0f, settings.PlayerStunSeconds);
        }

        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        public void NegativePlayerStunBecomesZeroAndIsNamed(float stun)
        {
            EnemyAttackSettings result = Make(playerStun: stun).Sanitize(out string error);

            StringAssert.Contains("Player stun", error);
            Assert.AreEqual(0f, result.PlayerStunSeconds);
        }

        [Test]
        public void ZeroAndPositivePlayerStunAreAccepted()
        {
            Make(playerStun: 0f).Sanitize(out string zeroError);
            Make(playerStun: 0.5f).Sanitize(out string positiveError);

            Assert.IsNull(zeroError);
            Assert.IsNull(positiveError);
        }

        [Test]
        public void SanitizingKeepsTheStun()
        {
            EnemyAttackSettings result = Make(windUp: 0.1f, playerStun: 0.4f).Sanitize(out _);

            Assert.AreEqual(0.4f, result.PlayerStunSeconds);
        }

        [Test]
        public void ValidSettingsAreUnchangedAndHaveNoError()
        {
            EnemyAttackSettings settings = Make();

            EnemyAttackSettings result = settings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreSame(settings, result);
            Assert.IsTrue(result.HasValidHitbox);
        }

        [Test]
        public void MinimumWindUpIsQuarterSecond()
        {
            Assert.AreEqual(0.25f, EnemyAttackSettings.MinWindUp);
        }

        [Test]
        public void WindUpTooShortToReadIsRaisedAndNamed()
        {
            EnemyAttackSettings result = Make(windUp: 0.1f).Sanitize(out string error);

            StringAssert.Contains("Wind-up", error);
            Assert.AreEqual(0.25f, result.WindUp);
        }

        [Test]
        public void WindUpAtMinimumIsAccepted()
        {
            Make(windUp: 0.25f).Sanitize(out string error);

            Assert.IsNull(error);
        }

        [Test]
        public void NegativeRecoveryBecomesZeroAndIsNamed()
        {
            EnemyAttackSettings result = Make(recovery: -1f).Sanitize(out string error);

            StringAssert.Contains("Recovery", error);
            Assert.AreEqual(0f, result.Recovery);
        }

        [Test]
        public void NegativeCooldownBecomesZeroAndIsNamed()
        {
            EnemyAttackSettings result = Make(cooldown: -0.5f).Sanitize(out string error);

            StringAssert.Contains("Cooldown", error);
            Assert.AreEqual(0f, result.Cooldown);
        }

        [Test]
        public void NegativeToleranceBecomesZeroAndIsNamed()
        {
            EnemyAttackSettings result = Make(tolerance: -5f).Sanitize(out string error);

            StringAssert.Contains("Start-facing tolerance", error);
            Assert.AreEqual(0f, result.StartFacingToleranceDegrees);
        }

        [Test]
        public void NegativeWindUpIsNamedAndEndsAtMinimum()
        {
            EnemyAttackSettings result = Make(windUp: -1f).Sanitize(out string error);

            StringAssert.Contains("Wind-up", error);
            StringAssert.Contains("negative", error);
            Assert.AreEqual(EnemyAttackSettings.MinWindUp, result.WindUp);
        }

        [Test]
        public void NaNRecoveryBecomesZeroAndIsNamed()
        {
            EnemyAttackSettings result = Make(recovery: float.NaN).Sanitize(out string error);

            StringAssert.Contains("Recovery", error);
            Assert.AreEqual(0f, result.Recovery);
        }

        [Test]
        public void NaNWindUpIsNamedAndEndsAtMinimum()
        {
            EnemyAttackSettings result = Make(windUp: float.NaN).Sanitize(out string error);

            StringAssert.Contains("Wind-up", error);
            Assert.AreEqual(EnemyAttackSettings.MinWindUp, result.WindUp);
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        public void EmptyHitWindowIsRaisedAndNamed(float active)
        {
            EnemyAttackSettings result = Make(active: active).Sanitize(out string error);

            StringAssert.Contains("Hit window", error);
            Assert.Greater(result.Active, 0f);
            Assert.AreEqual(EnemyAttackSettings.MinActive, result.Active);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void DamageBelowOneIsRaisedAndNamed(int damage)
        {
            EnemyAttackSettings result = Make(damage: damage).Sanitize(out string error);

            StringAssert.Contains("Damage", error);
            Assert.AreEqual(1, result.Damage);
        }

        [TestCase(0f, 1f, 1f)]
        [TestCase(1f, 0f, 1f)]
        [TestCase(1f, 1f, -1f)]
        [TestCase(float.NaN, 1f, 1f)]
        public void BadHitboxSizeIsNamedAndBlocksSwing(float x, float y, float z)
        {
            EnemyAttackSettings result = Make(size: new Vector3(x, y, z)).Sanitize(out string error);

            StringAssert.Contains("Hitbox size", error);
            Assert.IsFalse(result.HasValidHitbox);
        }

        [Test]
        public void NaNHitboxCenterIsNamedAndBlocksSwing()
        {
            EnemyAttackSettings result = Make(center: new Vector3(0f, float.NaN, 1f)).Sanitize(out string error);

            StringAssert.Contains("Hitbox center", error);
            Assert.IsFalse(result.HasValidHitbox);
        }

        [Test]
        public void FirstOffendingFieldIsNamed()
        {
            Make(windUp: 0.1f, recovery: -1f).Sanitize(out string error);

            // Negative values are checked before the wind-up floor, so Recovery is reported first.
            StringAssert.Contains("Recovery", error);
        }

        [Test]
        public void SanitizedCopyKeepsValidFields()
        {
            EnemyAttackSettings result = Make(windUp: 0.1f).Sanitize(out _);

            Assert.AreEqual(8, result.Damage);
            Assert.AreEqual(0.10f, result.Active);
            Assert.AreEqual(0.40f, result.Recovery);
            Assert.AreEqual(0.60f, result.Cooldown);
            Assert.AreEqual(20f, result.StartFacingToleranceDegrees);
            Assert.AreEqual(Center, result.HitboxCenter);
            Assert.AreEqual(Size, result.HitboxSize);
            Assert.IsTrue(result.HasValidHitbox);
        }

        [Test]
        public void SwingLengthIsWindUpPlusActivePlusRecovery()
        {
            Assert.AreEqual(0.85f, Make().SwingLength, 1e-5f);
        }
    }
}
