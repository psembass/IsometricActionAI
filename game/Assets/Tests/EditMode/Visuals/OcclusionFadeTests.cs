using Game.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Visuals
{
    public sealed class OcclusionFadeTests
    {
        // The game camera looks down and north-east.
        private static readonly Vector3 Forward = new Vector3(12.04f, -19.33f, 12.61f).normalized;
        private static readonly Vector3 Center = new Vector3(30f, 1f, 20f);
        private const float Radius = 1.6f;
        private const float Softness = 0.5f;
        private const float Margin = 0.5f;

        private static float Amount(Vector3 point, float radius = Radius) =>
            OcclusionFade.Amount(point, Center, Forward, radius, Softness, Margin);

        [Test]
        public void APointOnTheViewLineBetweenCameraAndCentreIsCut()
        {
            Assert.That(Amount(Center - Forward * 2f), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void APointBehindTheCentreIsNotCut()
        {
            Assert.That(Amount(Center + Forward * 2f), Is.EqualTo(0f));
        }

        [Test]
        public void APointWithinTheMarginIsNotCut()
        {
            Assert.That(Amount(Center - Forward * (Margin * 0.5f)), Is.EqualTo(0f));
        }

        [Test]
        public void APointOutsideTheRadiusIsNotCut()
        {
            Vector3 sideways = Vector3.Cross(Forward, Vector3.up).normalized;
            Assert.That(Amount(Center - Forward * 2f + sideways * (Radius + 0.1f)), Is.EqualTo(0f));
        }

        [Test]
        public void TheEdgeFadesSmoothlyInsideTheRadius()
        {
            Vector3 sideways = Vector3.Cross(Forward, Vector3.up).normalized;
            float amount = Amount(Center - Forward * 2f + sideways * (Radius - Softness * 0.5f));

            Assert.That(amount, Is.GreaterThan(0f).And.LessThan(1f));
        }

        [Test]
        public void ARadiusOfZeroCutsNothing()
        {
            Assert.That(Amount(Center - Forward * 2f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void ASouthWallFaceInFrontOfThePlayerIsCutWhereTheViewLineCrossesIt()
        {
            // A wall face 1 m south of the centre: the view line through the chest crosses it here.
            Vector3 onWall = Center - Forward * (1f / Forward.z);

            Assert.That(onWall.z, Is.EqualTo(Center.z - 1f).Within(0.001f));
            Assert.That(Amount(onWall), Is.EqualTo(1f).Within(0.001f));
            Assert.That(Amount(onWall + Vector3.down * 3f), Is.EqualTo(0f), "3 m lower on the same face is outside the radius");
        }
    }
}
