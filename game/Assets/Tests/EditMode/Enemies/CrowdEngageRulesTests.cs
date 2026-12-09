using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    public sealed class CrowdEngageRulesTests
    {
        [Test]
        public void FrontArcIsCentredOnThePlayersFacing()
        {
            Vector3 forward = Vector3.forward;

            Assert.IsTrue(CrowdEngageRules.InFrontArc(forward, new Vector3(0f, 0f, 2f), 150f));
            Assert.IsTrue(CrowdEngageRules.InFrontArc(forward, Quaternion.Euler(0f, 74f, 0f) * Vector3.forward, 150f));
            Assert.IsFalse(CrowdEngageRules.InFrontArc(forward, Quaternion.Euler(0f, 76f, 0f) * Vector3.forward, 150f));
            Assert.IsFalse(CrowdEngageRules.InFrontArc(forward, new Vector3(0f, 0f, -2f), 150f));
        }

        [Test]
        public void HeightIsIgnoredAndNoFacingCountsAsFront()
        {
            Assert.IsTrue(CrowdEngageRules.InFrontArc(new Vector3(0f, 1f, 1f), new Vector3(0f, -3f, 2f), 150f));
            Assert.IsTrue(CrowdEngageRules.InFrontArc(Vector3.up, new Vector3(0f, 0f, -2f), 150f));
        }

        [Test]
        public void BehindTheEnemyMustWaitForTheDelay()
        {
            Assert.IsTrue(CrowdEngageRules.MayEngage(true, 0f, 3f));
            Assert.IsFalse(CrowdEngageRules.MayEngage(false, 2.9f, 3f));
            Assert.IsTrue(CrowdEngageRules.MayEngage(false, 3f, 3f));
        }

        [Test]
        public void TowardFrontSignStrafesAroundToTheFront()
        {
            // The player faces north; an enemy due south strafing clockwise (+1) goes west, then north.
            Vector3 forward = Vector3.forward;
            Vector3 eastOfPlayer = new Vector3(2f, 0f, -0.5f);
            Vector3 westOfPlayer = new Vector3(-2f, 0f, -0.5f);

            Assert.AreEqual(-1, CrowdEngageRules.TowardFrontSign(eastOfPlayer, forward), "east side: counter-clockwise goes north");
            Assert.AreEqual(1, CrowdEngageRules.TowardFrontSign(westOfPlayer, forward), "west side: clockwise goes north");

            Vector3 step = CrowdSteering.Tangent(eastOfPlayer, -1);
            Assert.Greater(step.z, 0f);
        }
    }
}
