using System.Collections.Generic;
using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    public sealed class CrowdSteeringTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly List<Vector3> None = new List<Vector3>();

        [Test]
        public void RingIsJustOutsideTheAttackRange()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"ringMargin\":0.9}");

            Assert.AreEqual(2.5f, CrowdSteering.RingRadius(1.6f, s), Tolerance);
        }

        [Test]
        public void CircleZoneUsesTheEnterBandToJoinAndTheWiderExitBandToLeave()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"enterBand\":0.5,\"exitBand\":1.5}");

            Assert.IsTrue(CrowdSteering.InCircleZone(false, 3f, 2.5f, s));
            Assert.IsFalse(CrowdSteering.InCircleZone(false, 3.2f, 2.5f, s));
            Assert.IsTrue(CrowdSteering.InCircleZone(true, 3.9f, 2.5f, s), "an enemy already circling keeps going until the exit band");
            Assert.IsFalse(CrowdSteering.InCircleZone(true, 4.1f, 2.5f, s));
        }

        [Test]
        public void TangentIsClockwiseSeenFromAboveForAPositiveSign()
        {
            Vector3 north = new Vector3(0f, 0f, 2f);

            Assert.That(Vector3.Distance(Vector3.right, CrowdSteering.Tangent(north, 1)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(Vector3.left, CrowdSteering.Tangent(north, -1)), Is.LessThan(Tolerance));
        }

        [Test]
        public void StrafeOnTheRingMovesOnlySideways()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSpeed\":1.5,\"maxSpeed\":5}");
            Vector3 fromPlayer = new Vector3(0f, 0f, 2.5f);

            Vector3 v = CrowdSteering.Compose(fromPlayer, 2.5f, CrowdMode.Strafe, 1, s, Vector3.zero);

            Assert.AreEqual(1.5f, v.x, Tolerance);
            Assert.AreEqual(0f, v.z, Tolerance);
            Assert.AreEqual(0f, v.y, Tolerance);
        }

        [Test]
        public void StrafeAndPauseArePulledBackOntoTheRing()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"radialGain\":2,\"maxSpeed\":5}");

            Vector3 inside = CrowdSteering.Compose(new Vector3(0f, 0f, 2f), 2.5f, CrowdMode.Pause, 1, s, Vector3.zero);
            Vector3 outside = CrowdSteering.Compose(new Vector3(0f, 0f, 3f), 2.5f, CrowdMode.Strafe, 1, s, Vector3.zero);

            Assert.AreEqual(1f, inside.z, Tolerance, "0.5 m inside the ring, pushed out at gain x 0.5");
            Assert.AreEqual(-1f, outside.z, Tolerance, "0.5 m outside the ring, pulled in");
        }

        [Test]
        public void StepBackMovesAwayAndFeintInTowardThePlayer()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"stepBackSpeed\":2.6,\"feintSpeed\":3,\"maxSpeed\":5}");
            Vector3 fromPlayer = new Vector3(2f, 0f, 0f);

            Vector3 back = CrowdSteering.Compose(fromPlayer, 2.5f, CrowdMode.StepBack, 1, s, Vector3.zero);
            Vector3 feint = CrowdSteering.Compose(fromPlayer, 2.5f, CrowdMode.FeintIn, 1, s, Vector3.zero);

            Assert.AreEqual(2.6f, back.x, Tolerance);
            Assert.AreEqual(-3f, feint.x, Tolerance);
        }

        [Test]
        public void FeintOutCoversTheSameDistanceAsFeintIn()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"feintSpeed\":3,\"feintInSeconds\":0.2,\"feintOutSeconds\":0.4,\"maxSpeed\":5}");
            Vector3 fromPlayer = new Vector3(0f, 0f, 2.5f);

            Vector3 v = CrowdSteering.Compose(fromPlayer, 2.5f, CrowdMode.FeintOut, 1, s, Vector3.zero);

            Assert.AreEqual(3f * 0.2f, v.z * 0.4f, Tolerance);
        }

        [Test]
        public void TauntStandsStillApartFromTheSpacingPush()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"maxSpeed\":5}");
            Vector3 fromPlayer = new Vector3(0f, 0f, 1f);

            Vector3 still = CrowdSteering.Compose(fromPlayer, 2.5f, CrowdMode.Taunt, 1, s, Vector3.zero);
            Vector3 pushed = CrowdSteering.Compose(fromPlayer, 2.5f, CrowdMode.Taunt, 1, s, new Vector3(0.5f, 0f, 0f));

            Assert.AreEqual(Vector3.zero, still);
            Assert.AreEqual(0.5f, pushed.x, Tolerance);
        }

        [Test]
        public void VelocityIsClampedToTheMaxSpeed()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"stepBackSpeed\":10,\"maxSpeed\":2}");

            Vector3 v = CrowdSteering.Compose(new Vector3(1f, 0f, 0f), 2.5f, CrowdMode.StepBack, 1, s, new Vector3(0f, 0f, 10f));

            Assert.AreEqual(2f, v.magnitude, Tolerance);
        }

        [Test]
        public void AnEnemyOnThePlayersSpotStillGetsADirection()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"stepBackSpeed\":2,\"maxSpeed\":5}");

            Vector3 v = CrowdSteering.Compose(Vector3.zero, 2.5f, CrowdMode.StepBack, 1, s, Vector3.zero);

            Assert.AreEqual(2f, v.magnitude, Tolerance);
        }

        [Test]
        public void SeparationPushesAwayFromCloseNeighboursAndFadesWithDistance()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"spacingRadius\":2,\"spacingStrength\":4}");
            var neighbours = new List<Vector3> { new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 3f) };

            Vector3 push = CrowdSteering.Separation(Vector3.zero, neighbours, s);

            Assert.AreEqual(-2f, push.x, Tolerance, "1 m away out of 2: half the strength, away from it");
            Assert.AreEqual(0f, push.z, Tolerance, "a neighbour beyond the radius does not push");
        }

        [Test]
        public void SeparationIgnoresHeightAndANeighbourOnTheSameSpot()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"spacingRadius\":2,\"spacingStrength\":4}");
            var neighbours = new List<Vector3> { new Vector3(0f, 5f, 0f) };

            Assert.AreEqual(Vector3.zero, CrowdSteering.Separation(Vector3.zero, neighbours, s));
            Assert.AreEqual(Vector3.zero, CrowdSteering.Separation(Vector3.zero, None, s));
        }

        [Test]
        public void ANeighbourAheadInTheStrafeDirectionBlocksIt()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"spacingRadius\":1.5}");
            Vector3 self = new Vector3(0f, 0f, 2.5f);
            Vector3 fromPlayer = self;
            var east = new List<Vector3> { new Vector3(1f, 0f, 2.4f) };
            var farEast = new List<Vector3> { new Vector3(2f, 0f, 2.4f) };

            Assert.IsTrue(CrowdSteering.IsBlockedAhead(self, fromPlayer, 1, east, s), "clockwise from north goes east");
            Assert.IsFalse(CrowdSteering.IsBlockedAhead(self, fromPlayer, -1, east, s), "the neighbour is behind");
            Assert.IsFalse(CrowdSteering.IsBlockedAhead(self, fromPlayer, 1, farEast, s), "beyond the spacing radius");
        }
    }
}
