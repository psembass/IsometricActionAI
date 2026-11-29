using Game.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>EditMode coverage for "The dash direction relative to facing picks the dash kind" and the direction rules.</summary>
    public sealed class DashDirectionTests
    {
        // Facing yaw 0 looks along world +Z. Positive relative angles are to the right (+X).
        private static Vector3 Dir(float x, float z) => new Vector3(x, 0f, z).normalized;

        [Test]
        public void ForwardLeftBackAndRightAreClassified()
        {
            Assert.AreEqual(DashKind.Forward, DashDirection.Classify(Dir(0f, 1f), 0f));
            Assert.AreEqual(DashKind.Back, DashDirection.Classify(Dir(0f, -1f), 0f));
            Assert.AreEqual(DashKind.Right, DashDirection.Classify(Dir(1f, 0f), 0f));
            Assert.AreEqual(DashKind.Left, DashDirection.Classify(Dir(-1f, 0f), 0f));
        }

        [Test]
        public void ExactlyFortyFiveDegreesCountsAsASide()
        {
            Assert.AreEqual(DashKind.Right, DashDirection.Classify(Dir(1f, 1f), 0f));
            Assert.AreEqual(DashKind.Left, DashDirection.Classify(Dir(-1f, 1f), 0f));
        }

        [Test]
        public void ExactlyOneHundredThirtyFiveDegreesCountsAsASide()
        {
            Assert.AreEqual(DashKind.Right, DashDirection.Classify(Dir(1f, -1f), 0f));
            Assert.AreEqual(DashKind.Left, DashDirection.Classify(Dir(-1f, -1f), 0f));
        }

        [Test]
        public void JustInsideTheForwardAndBackConesAreForwardAndBack()
        {
            Assert.AreEqual(DashKind.Forward, DashDirection.Classify(Rotated(44f), 0f));
            Assert.AreEqual(DashKind.Right, DashDirection.Classify(Rotated(46f), 0f));
            Assert.AreEqual(DashKind.Right, DashDirection.Classify(Rotated(134f), 0f));
            Assert.AreEqual(DashKind.Back, DashDirection.Classify(Rotated(136f), 0f));
            Assert.AreEqual(DashKind.Forward, DashDirection.Classify(Rotated(-44f), 0f));
            Assert.AreEqual(DashKind.Back, DashDirection.Classify(Rotated(-136f), 0f));
        }

        [Test]
        public void KindIsRelativeToTheFacing()
        {
            Assert.AreEqual(DashKind.Back, DashDirection.Classify(Dir(0f, 1f), 180f));
            Assert.AreEqual(DashKind.Forward, DashDirection.Classify(Dir(1f, 0f), 90f));
            Assert.AreEqual(DashKind.Left, DashDirection.Classify(Dir(0f, 1f), 90f));
        }

        [Test]
        public void NoInputDashesStraightBackAndIsBack()
        {
            Vector3 direction = DashDirection.Resolve(Vector2.zero, 0f, 0f);

            Assert.AreEqual(0f, direction.x, 1e-5f);
            Assert.AreEqual(-1f, direction.z, 1e-5f);
            Assert.AreEqual(DashKind.Back, DashDirection.Classify(direction, 0f));
        }

        [Test]
        public void NoInputIsOppositeToAnyFacing()
        {
            Vector3 direction = DashDirection.Resolve(Vector2.zero, 33f, 90f);

            Assert.AreEqual(-1f, direction.x, 1e-5f);
            Assert.AreEqual(0f, direction.z, 1e-5f);
            Assert.AreEqual(DashKind.Back, DashDirection.Classify(direction, 90f));
        }

        [Test]
        public void ZeroDirectionIsBack()
        {
            Assert.AreEqual(DashKind.Back, DashDirection.Classify(Vector3.zero, 0f));
        }

        [Test]
        public void InputIsReadRelativeToTheCameraYaw()
        {
            // Camera yawed 90 degrees: screen-up is world +X, screen-right is world -Z.
            Vector3 up = DashDirection.Resolve(new Vector2(0f, 1f), 90f, 0f);
            Vector3 right = DashDirection.Resolve(new Vector2(1f, 0f), 90f, 0f);

            Assert.AreEqual(1f, up.x, 1e-5f);
            Assert.AreEqual(0f, up.z, 1e-5f);
            Assert.AreEqual(0f, right.x, 1e-5f);
            Assert.AreEqual(-1f, right.z, 1e-5f);

            // A player facing the camera's up (+X, yaw 90) dashing toward screen-right dodges to its right.
            Assert.AreEqual(DashKind.Right, DashDirection.Classify(right, 90f));
            Assert.AreEqual(DashKind.Forward, DashDirection.Classify(up, 90f));
        }

        [Test]
        public void PartialDeflectionGivesAUnitDirection()
        {
            Vector3 direction = DashDirection.Resolve(new Vector2(0.5f, 0f), 0f, 0f);

            Assert.AreEqual(1f, direction.magnitude, 1e-5f);
            Assert.AreEqual(1f, direction.x, 1e-5f);
        }

        private static Vector3 Rotated(float degreesFromForward)
        {
            float radians = degreesFromForward * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }
    }
}
