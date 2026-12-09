using System.Collections.Generic;
using Game.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>EditMode coverage for the dash magnet: target choice in the cone, and where the pulled movement goes and stops.</summary>
    public sealed class DashMagnetTests
    {
        private static readonly DashMagnetSettings Dash = new DashMagnetSettings(35f, 5f, 1.4f);
        private static readonly DashMagnetSettings DashAttack = new DashMagnetSettings(50f, 5.5f, 1.5f, 1.5f);

        private static int Select(Vector3 aim, DashMagnetSettings settings, params Vector3[] enemies)
        {
            var list = new List<Vector3>(enemies);
            return DashMagnet.SelectTarget(Vector3.zero, aim, list, list.Count, settings);
        }

        [Test]
        public void EnemyInsideTheConeIsPicked()
        {
            Assert.AreEqual(0, Select(Vector3.forward, Dash, new Vector3(1f, 0f, 3f)));
        }

        [Test]
        public void NoEnemyNoMagnet()
        {
            Assert.AreEqual(-1, Select(Vector3.forward, Dash));
        }

        [Test]
        public void EnemyOutsideTheConeOrBeyondRangeIsIgnored()
        {
            Assert.AreEqual(-1, Select(Vector3.forward, Dash, new Vector3(3f, 0f, 3f)), "45 degrees off a 35 degree cone");
            Assert.AreEqual(-1, Select(Vector3.forward, Dash, new Vector3(0f, 0f, 5.5f)), "beyond range");
        }

        [Test]
        public void DashAwayFromEveryEnemyStaysADodge()
        {
            Assert.AreEqual(-1, Select(Vector3.back, Dash, new Vector3(0f, 0f, 2f), new Vector3(1f, 0f, 3f)));
        }

        [Test]
        public void ZeroAimOrDisabledMagnetPicksNothing()
        {
            Assert.AreEqual(-1, Select(Vector3.zero, Dash, new Vector3(0f, 0f, 2f)));
            Assert.AreEqual(-1, Select(Vector3.forward, new DashMagnetSettings(0f, 5f, 1f), new Vector3(0f, 0f, 2f)));
            Assert.AreEqual(-1, Select(Vector3.forward, new DashMagnetSettings(30f, 0f, 1f), new Vector3(0f, 0f, 2f)));
        }

        [Test]
        public void EnemyClosestToTheAimLineWins()
        {
            // 1.0 m off the line at 3 m, against 0.3 m off the line at 4 m.
            Assert.AreEqual(1, Select(Vector3.forward, Dash, new Vector3(1f, 0f, 3f), new Vector3(-0.3f, 0f, 4f)));
        }

        [Test]
        public void TieOnTheLineGoesToTheNearerEnemy()
        {
            Assert.AreEqual(1, Select(Vector3.forward, Dash, new Vector3(0f, 0f, 4f), new Vector3(0f, 0f, 2f)));
        }

        [Test]
        public void HeightIsIgnored()
        {
            Assert.AreEqual(0, Select(new Vector3(0f, -3f, 1f), Dash, new Vector3(0f, 2f, 3f)));
        }

        [Test]
        public void WiderDashAttackConeCatchesWhatTheDashMisses()
        {
            var enemy = new Vector3(3f, 0f, 3f);
            Assert.AreEqual(-1, Select(Vector3.forward, Dash, enemy));
            Assert.AreEqual(0, Select(Vector3.forward, DashAttack, enemy));
        }

        [Test]
        public void CountLimitsTheCandidates()
        {
            var list = new List<Vector3> { new Vector3(5f, 0f, 0f), new Vector3(0f, 0f, 2f) };
            Assert.AreEqual(-1, DashMagnet.SelectTarget(Vector3.zero, Vector3.forward, list, 1, Dash));
        }

        [Test]
        public void PlanHeadsStraightAtTheEnemyAndStopsAtAttackRange()
        {
            DashMagnetPlan plan = DashMagnet.Plan(Vector3.zero, new Vector3(1.2f, 0f, 1.6f), 3f, Vector3.forward, Dash);

            Assert.AreEqual(0.6f, plan.Direction.x, 1e-5f);
            Assert.AreEqual(0.8f, plan.Direction.z, 1e-5f);
            Assert.AreEqual(0.6f, plan.Distance, 1e-5f, "2 m away, stops 1.4 m short");
        }

        [Test]
        public void PlanNeverRunsPastTheDashDistance()
        {
            DashMagnetPlan plan = DashMagnet.Plan(Vector3.zero, new Vector3(0f, 0f, 9f), 3f, Vector3.forward, Dash);

            Assert.AreEqual(3f, plan.Distance, 1e-5f);
        }

        [Test]
        public void PlanInsideAttackRangeDoesNotMoveBackwards()
        {
            DashMagnetPlan plan = DashMagnet.Plan(Vector3.zero, new Vector3(0f, 0f, 0.8f), 3f, Vector3.right, Dash);

            Assert.AreEqual(0f, plan.Distance);
            Assert.AreEqual(Vector3.forward, plan.Direction, "still turns to the enemy");
        }

        [Test]
        public void DashAttackExtraReachAddsToWhatWasLeft()
        {
            DashMagnetPlan plan = DashMagnet.Plan(Vector3.zero, new Vector3(0f, 0f, 5f), 1f, Vector3.forward, DashAttack);

            Assert.AreEqual(2.5f, plan.Distance, 1e-5f, "1 m left plus 1.5 m extra, short of the 3.5 m to range");
        }

        [Test]
        public void PlanOnTopOfTheEnemyKeepsTheFallbackDirection()
        {
            DashMagnetPlan plan = DashMagnet.Plan(Vector3.zero, new Vector3(0f, 1f, 0f), 3f, new Vector3(2f, 0f, 0f), Dash);

            Assert.AreEqual(Vector3.right, plan.Direction);
            Assert.AreEqual(0f, plan.Distance);
        }

        [TestCase(-1f, 5f, 1f, 0f, "cone")]
        [TestCase(190f, 5f, 1f, 0f, "cone")]
        [TestCase(30f, -1f, 1f, 0f, "range")]
        [TestCase(30f, 5f, -1f, 0f, "stop distance")]
        [TestCase(30f, 5f, 1f, -1f, "extra reach")]
        public void InvalidSettingsAreRejected(float cone, float range, float stop, float extra, string field)
        {
            StringAssert.Contains(field, new DashMagnetSettings(cone, range, stop, extra).Validate("Magnet"));
        }

        [Test]
        public void DefaultConfigMagnetsAreValid()
        {
            var config = ScriptableObject.CreateInstance<MobilityConfig>();
            try
            {
                Assert.IsNull(config.ToDashMagnet().Validate("Dash magnet"));
                Assert.IsNull(config.ToDashAttackMagnet().Validate("Dash attack magnet"));
                Assert.IsTrue(config.ToDashMagnet().IsEnabled);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
