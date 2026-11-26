using Game.Enemies;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for "Each enemy type has its own AI tuning". Exact values are not asserted.</summary>
    public sealed class EnemyAiConfigTests
    {
        private const string AssassinPath = "Assets/Data/Combat/OrcAssassinAiConfig.asset";
        private const string DestroyerPath = "Assets/Data/Combat/OrcDestroyerAiConfig.asset";

        private static EnemyAiSettings Load(string path)
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyAiConfig>(path);
            Assert.IsNotNull(config, $"{path} must load");
            return config.ToSettings();
        }

        [TestCase(AssassinPath)]
        [TestCase(DestroyerPath)]
        public void OrcConfigsSanitizeWithNoError(string path)
        {
            Load(path).Sanitize(out string error);

            Assert.IsNull(error);
        }

        [Test]
        public void AssassinIsFasterAndMoreAgileThanDestroyer()
        {
            EnemyAiSettings assassin = Load(AssassinPath);
            EnemyAiSettings destroyer = Load(DestroyerPath);

            Assert.Greater(assassin.MoveSpeed, destroyer.MoveSpeed);
            Assert.Greater(assassin.TurnSpeedDegrees, destroyer.TurnSpeedDegrees);
        }

        [Test]
        public void DestroyerReachesFurtherThanAssassin()
        {
            Assert.Greater(Load(DestroyerPath).AttackRange, Load(AssassinPath).AttackRange);
        }
    }
}
