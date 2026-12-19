using Game.Enemies;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode.Enemies
{
    public sealed class EnemyCrowdSettingsTests
    {
        [Test]
        public void DefaultsAreValid()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings();

            Assert.AreSame(s, s.Sanitize(out string error));
            Assert.IsNull(error);
            Assert.IsTrue(s.Enabled);
        }

        [TestCase("Assets/Data/Combat/OrcAssassinAiConfig.asset")]
        [TestCase("Assets/Data/Combat/OrcDestroyerAiConfig.asset")]
        public void OrcCrowdTuningSanitizesWithNoErrorAndIsOn(string path)
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyAiConfig>(path);
            Assert.IsNotNull(config, $"{path} must load");

            EnemyCrowdSettings s = config.Crowd.Sanitize(out string error);

            Assert.IsNull(error);
            Assert.IsTrue(s.Enabled);
            Assert.Greater(s.RingMargin, 0f, "waiting enemies stand outside attack range");
        }

        [Test]
        public void NegativeValuesBecomeZero()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSpeed\":-1}").Sanitize(out string error);

            Assert.AreEqual(0f, s.StrafeSpeed);
            StringAssert.Contains("Strafe speed", error);
        }

        [Test]
        public void ChancesAreClampedToOne()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"feintChance\":2}").Sanitize(out string error);

            Assert.AreEqual(1f, s.FeintChance);
            StringAssert.Contains("Feint chance", error);
        }

        [Test]
        public void AMaximumBelowItsMinimumIsRaised()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSecondsMin\":2,\"strafeSecondsMax\":1}").Sanitize(out string error);

            Assert.AreEqual(2f, s.StrafeSecondsMax);
            Assert.IsNotNull(error);
        }

        [Test]
        public void ExitBandIsAtLeastTheEnterBand()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"enterBand\":1,\"exitBand\":0.5}").Sanitize(out string error);

            Assert.AreEqual(1f, s.ExitBand);
            Assert.IsNotNull(error);
        }

        [Test]
        public void SanitizeDoesNotChangeTheOriginal()
        {
            EnemyCrowdSettings original = CrowdTestSupport.Settings("{\"strafeSpeed\":-1}");

            original.Sanitize(out _);

            Assert.AreEqual(-1f, original.StrafeSpeed);
        }

        [Test]
        public void FeintOutSpeedIsZeroWithoutAWayOutTime()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"feintOutSeconds\":0}");

            Assert.AreEqual(0f, s.FeintOutSpeed);
        }
    }
}
