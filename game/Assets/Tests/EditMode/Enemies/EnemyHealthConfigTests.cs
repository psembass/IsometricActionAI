using Game.Combat;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>
    /// EditMode coverage for "Each orc type has its own max HP, and the Destroyer is tougher".
    /// Exact HP values are not asserted, so tuning the assets does not break the tests.
    /// </summary>
    public sealed class EnemyHealthConfigTests
    {
        private const string AssassinPath = "Assets/Data/Combat/OrcAssassinHealthConfig.asset";
        private const string DestroyerPath = "Assets/Data/Combat/OrcDestroyerHealthConfig.asset";

        [Test]
        public void BothOrcHealthConfigsExist()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<HealthConfig>(AssassinPath), AssassinPath);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<HealthConfig>(DestroyerPath), DestroyerPath);
        }

        [Test]
        public void DestroyerHasMoreHpThanAssassin()
        {
            var assassin = AssetDatabase.LoadAssetAtPath<HealthConfig>(AssassinPath);
            var destroyer = AssetDatabase.LoadAssetAtPath<HealthConfig>(DestroyerPath);

            Assert.IsNotNull(assassin);
            Assert.IsNotNull(destroyer);
            Assert.Greater(destroyer.MaxHp, assassin.MaxHp);
        }
    }
}
