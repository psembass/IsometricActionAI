using Game.Combat;
using Game.Enemies;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for the knockback tuning of player attacks: validation, and the shipped crowd-control balance.</summary>
    public sealed class AttackKnockbackConfigTests
    {
        private const string ComboPath = "Assets/Data/Combat/PlayerComboConfig.asset";
        private const string AssassinStunPath = "Assets/Data/Combat/OrcAssassinStunConfig.asset";
        private const string DestroyerStunPath = "Assets/Data/Combat/OrcDestroyerStunConfig.asset";

        [Test]
        public void NegativeKnockbackDistanceIsRejected()
        {
            AttackStepConfig attack1 = TestTimings.Attack1;
            attack1.knockbackDistance = -1f;
            attack1.knockbackFrames = 10;

            StringAssert.Contains("knockback distance", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void KnockbackWithoutFramesIsRejected()
        {
            AttackStepConfig attack2 = TestTimings.Attack2;
            attack2.knockbackDistance = 1f;
            attack2.knockbackFrames = 0;

            StringAssert.Contains("knockback frames", TestTimings.With(attack2: attack2).Validate());
        }

        [Test]
        public void NegativeKnockbackFramesAreRejected()
        {
            AttackStepConfig attack3 = TestTimings.Attack3;
            attack3.knockbackFrames = -2;

            StringAssert.Contains("knockback frames", TestTimings.With(attack3: attack3).Validate());
        }

        [Test]
        public void KnockbackSecondsConvertFrames()
        {
            AttackStepConfig step = TestTimings.Attack1;
            step.knockbackFrames = 15;

            Assert.AreEqual(0.25f, step.KnockbackSeconds, 1e-5f);
        }

        [Test]
        public void DefaultDashAttackAndPlungePush()
        {
            Assert.Greater(ComboTimings.DefaultDashAttack.knockbackDistance, 0f);
            Assert.Greater(ComboTimings.DefaultPlunge.knockbackDistance, 0f);
            Assert.IsNull(TestTimings.Default().Validate());
        }

        [Test]
        public void HeavyHitsPushHarderThanLightSwings()
        {
            var config = AssetDatabase.LoadAssetAtPath<ComboConfig>(ComboPath);
            Assert.IsNotNull(config, $"{ComboPath} is missing.");
            ComboTimings timings = config.ToTimings();
            Assert.IsNull(timings.Validate());

            float light = System.Math.Max(timings.GetStep(1).knockbackDistance, timings.GetStep(2).knockbackDistance);
            Assert.Greater(timings.GetStep(1).knockbackDistance, 0f, "light swings push a little");
            Assert.Greater(timings.GetStep(3).knockbackDistance, light * 2f, "finisher");
            Assert.Greater(timings.DashAttack.knockbackDistance, light * 2f, "dash attack");
            Assert.Greater(timings.Plunge.knockbackDistance, light * 2f, "plunge");
        }

        [Test]
        public void DestroyerResistsMoreThanAssassin()
        {
            var assassin = AssetDatabase.LoadAssetAtPath<EnemyStunConfig>(AssassinStunPath);
            var destroyer = AssetDatabase.LoadAssetAtPath<EnemyStunConfig>(DestroyerStunPath);
            Assert.IsNotNull(assassin);
            Assert.IsNotNull(destroyer);

            Assert.Less(destroyer.ToSettings().KnockbackScale, assassin.ToSettings().KnockbackScale);
            Assert.Greater(destroyer.ToSettings().KnockbackScale, 0f);
        }
    }
}
