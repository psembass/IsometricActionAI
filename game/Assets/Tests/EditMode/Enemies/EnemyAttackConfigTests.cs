using Game.Enemies;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>
    /// EditMode coverage for the shipped orc swing configs: "Each orc's swing is tuned by its own configuration",
    /// "Swing tuning is validated" and "A swing reaches at least the enemy's attack range". Exact values are not asserted.
    /// </summary>
    public sealed class EnemyAttackConfigTests
    {
        private const string AssassinAttack = "Assets/Data/Combat/OrcAssassinAttackConfig.asset";
        private const string DestroyerAttack = "Assets/Data/Combat/OrcDestroyerAttackConfig.asset";
        private const string AssassinAi = "Assets/Data/Combat/OrcAssassinAiConfig.asset";
        private const string DestroyerAi = "Assets/Data/Combat/OrcDestroyerAiConfig.asset";
        private const float MaxReachBeyondRange = 0.5f;

        private static EnemyAttackSettings LoadAttack(string path)
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyAttackConfig>(path);
            Assert.IsNotNull(config, $"{path} must load");
            return config.ToSettings();
        }

        private static EnemyAiSettings LoadAi(string path)
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyAiConfig>(path);
            Assert.IsNotNull(config, $"{path} must load");
            return config.ToSettings();
        }

        [TestCase(AssassinAttack)]
        [TestCase(DestroyerAttack)]
        public void OrcConfigsSanitizeWithNoError(string path)
        {
            EnemyAttackSettings settings = LoadAttack(path).Sanitize(out string error);

            Assert.IsNull(error, path);
            Assert.IsTrue(settings.HasValidHitbox, path);
        }

        [TestCase(AssassinAttack)]
        [TestCase(DestroyerAttack)]
        public void WindUpIsAtLeastTheMinimumTelegraph(string path)
        {
            Assert.GreaterOrEqual(LoadAttack(path).WindUp, EnemyAttackSettings.MinWindUp, path);
        }

        [Test]
        public void AssassinIsQuickerAndLighterThanDestroyer()
        {
            EnemyAttackSettings assassin = LoadAttack(AssassinAttack);
            EnemyAttackSettings destroyer = LoadAttack(DestroyerAttack);

            Assert.Less(assassin.WindUp, destroyer.WindUp, "wind-up");
            Assert.Less(assassin.Recovery, destroyer.Recovery, "recovery");
            Assert.Less(assassin.Cooldown, destroyer.Cooldown, "cooldown");
            Assert.Less(assassin.Damage, destroyer.Damage, "damage");
        }

        [TestCase("Orc Assassin", AssassinAttack, AssassinAi)]
        [TestCase("Orc Destroyer", DestroyerAttack, DestroyerAi)]
        public void HitboxReachesAttackRangeAndNoMoreThanHalfMetreBeyond(string orc, string attackPath, string aiPath)
        {
            EnemyAttackSettings attack = LoadAttack(attackPath);
            float range = LoadAi(aiPath).AttackRange;
            float reach = attack.HitboxCenter.z + attack.HitboxSize.z * 0.5f;

            Assert.GreaterOrEqual(reach, range, $"{orc}: hitbox reach {reach} m is short of its attack range {range} m");
            Assert.LessOrEqual(reach, range + MaxReachBeyondRange, $"{orc}: hitbox reach {reach} m is more than {MaxReachBeyondRange} m beyond its attack range {range} m");
        }

        [TestCase("Orc Assassin", AssassinAttack)]
        [TestCase("Orc Destroyer", DestroyerAttack)]
        public void HitboxDoesNotReachBehindTheOrc(string orc, string path)
        {
            EnemyAttackSettings attack = LoadAttack(path);

            Assert.GreaterOrEqual(attack.HitboxCenter.z - attack.HitboxSize.z * 0.5f, 0f, $"{orc}: hitbox back edge is behind the orc");
        }
    }
}
