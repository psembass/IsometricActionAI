using System.Collections.Generic;
using Game.Combat.Moves;
using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>Builds enemy swings for tests: a Hit window over the whole active phase, like the orc assets.</summary>
    internal static class TestSwings
    {
        public static readonly Vector3 Center = new Vector3(0f, 1f, 1f);
        public static readonly Vector3 Size = new Vector3(1.2f, 1.5f, 1.4f);

        public static MoveData Swing(int windUp, int active, int recovery)
        {
            return new MoveData
            {
                startupFrames = windUp,
                activeFrames = active,
                recoveryFrames = recovery,
                windows = new List<MoveWindow> { MoveWindow.Phase(MoveWindowType.Hit, MovePointPhase.Active) },
            };
        }

        /// <summary>The Orc Assassin example swing: wind-up 21 (0.35 s), active 6 (0.10 s), recovery 24 (0.40 s), cooldown 36 (0.60 s).</summary>
        public static EnemyAttackSettings AssassinExample(int playerStunFrames = 0)
        {
            return new EnemyAttackSettings(8, Swing(21, 6, 24), 36, Center, Size, 20f, playerStunFrames);
        }
    }

    /// <summary>EditMode coverage for "Swing tuning is validated", using the Orc Assassin example values.</summary>
    public sealed class EnemyAttackSettingsTests
    {
        private static EnemyAttackSettings Make(
            int damage = 8,
            int windUp = 21,
            int active = 6,
            int recovery = 24,
            int cooldown = 36,
            float tolerance = 20f,
            Vector3? center = null,
            Vector3? size = null,
            int playerStun = 18)
        {
            return new EnemyAttackSettings(
                damage, TestSwings.Swing(windUp, active, recovery), cooldown,
                center ?? TestSwings.Center, size ?? TestSwings.Size, tolerance, playerStun);
        }

        [Test]
        public void StunDefaultsToNoStun()
        {
            var settings = new EnemyAttackSettings(8, TestSwings.Swing(21, 6, 24), 36, TestSwings.Center, TestSwings.Size, 20f);

            Assert.AreEqual(0, settings.PlayerStunFrames);
            Assert.AreEqual(0f, settings.PlayerStunSeconds);
        }

        [TestCase(-30)]
        [TestCase(-1)]
        public void NegativePlayerStunBecomesZeroAndIsNamed(int stun)
        {
            EnemyAttackSettings result = Make(playerStun: stun).Sanitize(out string error);

            StringAssert.Contains("Player stun", error);
            Assert.AreEqual(0, result.PlayerStunFrames);
        }

        [Test]
        public void ZeroAndPositivePlayerStunAreAccepted()
        {
            Make(playerStun: 0).Sanitize(out string zeroError);
            Make(playerStun: 30).Sanitize(out string positiveError);

            Assert.IsNull(zeroError);
            Assert.IsNull(positiveError);
        }

        [Test]
        public void SanitizingKeepsTheStun()
        {
            EnemyAttackSettings result = Make(windUp: 6, playerStun: 24).Sanitize(out _);

            Assert.AreEqual(24, result.PlayerStunFrames);
            Assert.AreEqual(0.4f, result.PlayerStunSeconds, 1e-5f);
        }

        [Test]
        public void ValidSettingsAreUnchangedAndHaveNoError()
        {
            EnemyAttackSettings settings = Make();

            EnemyAttackSettings result = settings.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.AreSame(settings, result);
            Assert.IsTrue(result.HasValidHitbox);
            Assert.IsTrue(result.HasValidMove);
            Assert.IsTrue(result.CanSwing);
        }

        [Test]
        public void SecondsAreDerivedFromTheFrames()
        {
            EnemyAttackSettings settings = Make();

            Assert.AreEqual(0.35f, settings.WindUp, 1e-5f);
            Assert.AreEqual(0.10f, settings.Active, 1e-5f);
            Assert.AreEqual(0.40f, settings.Recovery, 1e-5f);
            Assert.AreEqual(0.60f, settings.Cooldown, 1e-5f);
        }

        [Test]
        public void MinimumTelegraphIsFifteenFrames()
        {
            Assert.AreEqual(15, EnemyAttackSettings.MinStartupFrames);
            Assert.AreEqual(1, EnemyAttackSettings.MinActiveFrames);
        }

        [Test]
        public void WindUpTooShortToReadIsRaisedAndNamed()
        {
            EnemyAttackSettings result = Make(windUp: 6).Sanitize(out string error);

            StringAssert.Contains("Wind-up", error);
            Assert.AreEqual(15, result.Swing.startupFrames);
        }

        [Test]
        public void RaisingTheWindUpMovesTheHitWindowWithTheActivePhase()
        {
            EnemyAttackSettings result = Make(windUp: 6).Sanitize(out _);

            Assert.IsTrue(result.CanSwing, "the swing must stay valid");
            Assert.IsTrue(MoveTimeline.TryGetFirstWindow(result.Swing, MoveWindowType.Hit, out MoveWindowFrames hit));
            Assert.AreEqual(15, hit.startFrame);
            Assert.AreEqual(21, hit.endFrame);
        }

        [Test]
        public void WindUpAtMinimumIsAccepted()
        {
            Make(windUp: 15).Sanitize(out string error);

            Assert.IsNull(error);
        }

        [Test]
        public void NegativeRecoveryIsNamedAndBlocksTheSwing()
        {
            EnemyAttackSettings result = Make(recovery: -1).Sanitize(out string error);

            StringAssert.Contains("Recovery", error);
            Assert.AreEqual(0, result.Swing.recoveryFrames);
            Assert.IsFalse(result.HasValidMove, "a move needs at least 1 recovery frame");
            Assert.IsFalse(result.CanSwing);
        }

        [Test]
        public void NegativeCooldownBecomesZeroAndIsNamed()
        {
            EnemyAttackSettings result = Make(cooldown: -30).Sanitize(out string error);

            StringAssert.Contains("Cooldown", error);
            Assert.AreEqual(0, result.CooldownFrames);
        }

        [Test]
        public void NegativeToleranceBecomesZeroAndIsNamed()
        {
            EnemyAttackSettings result = Make(tolerance: -5f).Sanitize(out string error);

            StringAssert.Contains("Start-facing tolerance", error);
            Assert.AreEqual(0f, result.StartFacingToleranceDegrees);
        }

        [Test]
        public void NaNToleranceBecomesZeroAndIsNamed()
        {
            EnemyAttackSettings result = Make(tolerance: float.NaN).Sanitize(out string error);

            StringAssert.Contains("Start-facing tolerance", error);
            Assert.AreEqual(0f, result.StartFacingToleranceDegrees);
        }

        [Test]
        public void NegativeWindUpIsNamedAndEndsAtMinimum()
        {
            EnemyAttackSettings result = Make(windUp: -3).Sanitize(out string error);

            StringAssert.Contains("Wind-up", error);
            StringAssert.Contains("negative", error);
            Assert.AreEqual(EnemyAttackSettings.MinStartupFrames, result.Swing.startupFrames);
        }

        [Test]
        public void ZeroActivePhaseIsRaisedToOneFrameAndNamed()
        {
            EnemyAttackSettings result = Make(active: 0).Sanitize(out string error);

            StringAssert.Contains("Active", error);
            Assert.AreEqual(EnemyAttackSettings.MinActiveFrames, result.Swing.activeFrames);
        }

        [Test]
        public void RaisedActivePhaseKeepsAValidHitWindow()
        {
            EnemyAttackSettings result = Make(active: 0).Sanitize(out _);

            Assert.IsTrue(result.CanSwing);
            Assert.IsTrue(MoveTimeline.TryGetFirstWindow(result.Swing, MoveWindowType.Hit, out MoveWindowFrames hit));
            Assert.AreEqual(21, hit.startFrame);
            Assert.AreEqual(22, hit.endFrame);
        }

        [Test]
        public void NegativeActivePhaseIsRaisedToOneFrameAndNamed()
        {
            EnemyAttackSettings result = Make(active: -4).Sanitize(out string error);

            StringAssert.Contains("Active", error);
            StringAssert.Contains("negative", error);
            Assert.AreEqual(EnemyAttackSettings.MinActiveFrames, result.Swing.activeFrames);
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
            Assert.IsFalse(result.CanSwing);
        }

        [Test]
        public void NaNHitboxCenterIsNamedAndBlocksSwing()
        {
            EnemyAttackSettings result = Make(center: new Vector3(0f, float.NaN, 1f)).Sanitize(out string error);

            StringAssert.Contains("Hitbox center", error);
            Assert.IsFalse(result.HasValidHitbox);
        }

        [Test]
        public void HitWindowEndingAfterTheActivePhaseIsNamedAndBlocksTheSwing()
        {
            MoveData swing = TestSwings.Swing(21, 6, 24);
            swing.windows[0] = MoveWindow.FromFrames(swing, MoveWindowType.Hit, 21, 30);
            var settings = new EnemyAttackSettings(8, swing, 36, TestSwings.Center, TestSwings.Size, 20f, 18);

            EnemyAttackSettings result = settings.Sanitize(out string error);

            StringAssert.Contains("Swing.windows[0]", error);
            StringAssert.Contains("Hit window end (frame 30)", error);
            StringAssert.Contains("active phase end (27)", error);
            Assert.IsFalse(settings.HasValidMove, "the raw settings already know");
            Assert.IsFalse(result.HasValidMove);
            Assert.IsFalse(result.CanSwing);
            Assert.IsTrue(result.HasValidHitbox);
        }

        [Test]
        public void WindowPastTheEndOfTheMoveBlocksTheSwing()
        {
            MoveData swing = TestSwings.Swing(21, 6, 24);
            swing.windows.Add(MoveWindow.FromFrames(swing, MoveWindowType.Armor, 40, 80));
            var settings = new EnemyAttackSettings(8, swing, 36, TestSwings.Center, TestSwings.Size, 20f, 18);

            settings.Sanitize(out string error);

            StringAssert.Contains("Swing.windows[1]", error);
            Assert.IsFalse(settings.CanSwing);
        }

        [Test]
        public void NullSwingBlocksTheSwing()
        {
            var settings = new EnemyAttackSettings(8, null, 36, TestSwings.Center, TestSwings.Size, 20f);

            Assert.IsFalse(settings.HasValidMove);
            Assert.IsNotNull(settings.Swing);
        }

        [Test]
        public void SettingsDoNotShareTheirMoveWithTheConfig()
        {
            MoveData swing = TestSwings.Swing(21, 6, 24);
            var settings = new EnemyAttackSettings(8, swing, 36, TestSwings.Center, TestSwings.Size, 20f);

            swing.startupFrames = 99;
            swing.windows.Clear();

            Assert.AreEqual(21, settings.Swing.startupFrames);
            Assert.AreEqual(1, settings.Swing.windows.Count);
        }

        [Test]
        public void FirstOffendingFieldIsNamed()
        {
            MoveData swing = TestSwings.Swing(6, 6, -1);
            var settings = new EnemyAttackSettings(8, swing, 36, TestSwings.Center, TestSwings.Size, 20f);

            settings.Sanitize(out string error);

            // Negative values are checked before the wind-up floor, so Recovery is reported first.
            StringAssert.Contains("Recovery", error);
        }

        [Test]
        public void SanitizedCopyKeepsValidFields()
        {
            EnemyAttackSettings result = Make(windUp: 6).Sanitize(out _);

            Assert.AreEqual(8, result.Damage);
            Assert.AreEqual(6, result.Swing.activeFrames);
            Assert.AreEqual(24, result.Swing.recoveryFrames);
            Assert.AreEqual(36, result.CooldownFrames);
            Assert.AreEqual(20f, result.StartFacingToleranceDegrees);
            Assert.AreEqual(TestSwings.Center, result.HitboxCenter);
            Assert.AreEqual(TestSwings.Size, result.HitboxSize);
            Assert.IsTrue(result.HasValidHitbox);
        }

        [Test]
        public void SwingLengthIsWindUpPlusActivePlusRecovery()
        {
            Assert.AreEqual(0.85f, Make().SwingLength, 1e-5f);
        }
    }
}
