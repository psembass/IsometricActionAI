using Game.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>
    /// EditMode coverage for the player-movement spec delta. Every test drives the solver at a fixed
    /// 1/60 s step, so the assertions are in simulated time and independent of machine frame rate.
    /// </summary>
    public sealed class MovementSolverTests
    {
        private const float StepSeconds = 1f / 60f;
        private const float Tolerance = 1e-4f;

        private static readonly MovementSettings Settings = MovementSettings.Default;

        [Test]
        public void DefaultSettingsMatchSpec()
        {
            Assert.AreEqual(6f, MovementSettings.DefaultMaxSpeed, Tolerance, "max speed defaults to 6 units/s");
            Assert.AreEqual(1800f, MovementSettings.DefaultTurnDegreesPerSecond, Tolerance, "180 degrees per 0.1 s");
            Assert.AreEqual(6f, MovementSettings.Default.MaxSpeed, Tolerance);
            Assert.AreEqual(1800f, MovementSettings.Default.TurnDegreesPerSecond, Tolerance);
        }

        [Test]
        public void MovesAlongCameraForward()
        {
            Vector3 velocity = Step(new MovementSolver(), new Vector2(0f, 1f));

            Assert.AreEqual(6f, velocity.z, Tolerance, "forward input at yaw 0 moves along world +Z");
            Assert.AreEqual(0f, velocity.x, Tolerance);
            Assert.AreEqual(0f, velocity.y, Tolerance, "movement stays on the XZ plane");
        }

        [Test]
        public void Yaw90RotatesMovement()
        {
            Vector3 atZero = Step(new MovementSolver(), new Vector2(0f, 1f), cameraYawDegrees: 0f);
            Vector3 atNinety = Step(new MovementSolver(), new Vector2(0f, 1f), cameraYawDegrees: 90f);

            Assert.AreEqual(6f, atZero.z, Tolerance);
            Assert.AreEqual(6f, atNinety.x, Tolerance, "yaw 90 rotates forward onto world +X");
            Assert.AreEqual(0f, atNinety.z, Tolerance);
        }

        [Test]
        public void StrafeRightMovesAlongCameraRight()
        {
            Vector3 velocity = Step(new MovementSolver(), new Vector2(1f, 0f));

            Assert.AreEqual(6f, velocity.x, Tolerance);
            Assert.AreEqual(0f, velocity.z, Tolerance);
        }

        [Test]
        public void SingleAxisInputReachesMaxSpeed()
        {
            Vector3 velocity = Step(new MovementSolver(), new Vector2(0f, 1f));

            Assert.AreEqual(6f, velocity.magnitude, Tolerance);
        }

        [Test]
        public void DiagonalSpeedIsClamped()
        {
            Vector3 velocity = Step(new MovementSolver(), new Vector2(1f, 1f));

            Assert.AreEqual(6f, velocity.magnitude, 1e-3f, "unclamped diagonal input would give 8.49");
            Assert.AreEqual(6f / Mathf.Sqrt(2f), velocity.x, 1e-3f);
            Assert.AreEqual(6f / Mathf.Sqrt(2f), velocity.z, 1e-3f);
        }

        [Test]
        public void PartialDeflectionScalesSpeed()
        {
            Vector3 velocity = Step(new MovementSolver(), new Vector2(0f, 0.5f));

            Assert.AreEqual(3f, velocity.magnitude, Tolerance);
        }

        [Test]
        public void InputBeyondUnitLengthIsClamped()
        {
            Vector3 velocity = Step(new MovementSolver(), new Vector2(1.5f, 0f));

            Assert.AreEqual(6f, velocity.magnitude, Tolerance);
        }

        [Test]
        public void ZeroInputStopsImmediately()
        {
            var solver = new MovementSolver();
            Vector3 position = Vector3.zero;
            position += Step(solver, new Vector2(0f, 1f)) * StepSeconds;

            Assert.AreEqual(Vector3.zero, Step(solver, Vector2.zero), "velocity is zero on the first zero-input step");

            Vector3 positionAtStop = position;
            for (int i = 0; i < 10; i++)
            {
                position += Step(solver, Vector2.zero) * StepSeconds;
            }

            Assert.AreEqual(positionAtStop, position, "no residual drift after input is released");
        }

        [Test]
        public void OppositeKeysCancel()
        {
            var solver = new MovementSolver();
            Vector2 input = new Vector2(0f, 1f) + new Vector2(0f, -1f);

            Assert.AreEqual(Vector2.zero, input, "forward plus back cancels inside the composite");
            Assert.AreEqual(Vector3.zero, Step(solver, input));

            Vector3 position = Vector3.zero;
            for (int i = 0; i < 10; i++)
            {
                position += Step(solver, input) * StepSeconds;
            }

            Assert.AreEqual(Vector3.zero, position);
        }

        [Test]
        public void KeyboardAndStickAgree()
        {
            // The keyboard composite reports raw (1, 1) on a diagonal; a stick pushed into its
            // corner reports a unit vector. Both must produce the same movement.
            Vector3 keyboardDiagonal = Step(new MovementSolver(), new Vector2(1f, 1f));
            Vector3 stickDiagonal = Step(new MovementSolver(), new Vector2(0.70710678f, 0.70710678f));

            Assert.AreEqual(keyboardDiagonal.x, stickDiagonal.x, 1e-3f);
            Assert.AreEqual(keyboardDiagonal.z, stickDiagonal.z, 1e-3f);
            Assert.AreEqual(keyboardDiagonal.magnitude, stickDiagonal.magnitude, 1e-3f);
        }

        [Test]
        public void ReversalCompletesWithin100ms()
        {
            var solver = new MovementSolver();
            Step(solver, new Vector2(0f, 1f));
            Assert.AreEqual(0f, Mathf.Abs(Mathf.DeltaAngle(solver.YawDegrees, 0f)), Tolerance, "facing starts at +Z");

            for (int i = 0; i < 5; i++)
            {
                Step(solver, new Vector2(0f, -1f));
            }

            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(solver.YawDegrees, 180f)), 1f, "still turning after 5 steps (83 ms)");

            Step(solver, new Vector2(0f, -1f));
            Assert.AreEqual(0f, Mathf.Abs(Mathf.DeltaAngle(solver.YawDegrees, 180f)), 0.5f, "matched after 6 steps (100 ms)");
        }

        [Test]
        public void QuarterTurnWithin50ms()
        {
            var solver = new MovementSolver();
            for (int i = 0; i < 3; i++)
            {
                Step(solver, new Vector2(1f, 0f));
            }

            Assert.AreEqual(0f, Mathf.Abs(Mathf.DeltaAngle(solver.YawDegrees, 90f)), 0.5f, "matched after 3 steps (50 ms)");
        }

        [Test]
        public void FacingHeldWhileIdle()
        {
            var solver = new MovementSolver();
            Step(solver, new Vector2(1f, 0f));
            float facingWhileTurning = solver.YawDegrees;
            Assert.AreEqual(30f, facingWhileTurning, 0.5f, "one 30 degree step toward +X");

            for (int i = 0; i < 5; i++)
            {
                Step(solver, Vector2.zero);
            }

            Assert.AreEqual(facingWhileTurning, solver.YawDegrees, Tolerance, "idle keeps the last facing");
        }

        [Test]
        public void InitialFacingIsNormalized()
        {
            Assert.AreEqual(10f, new MovementSolver(370f).YawDegrees, Tolerance);
        }

        [Test]
        public void SnapFacingSetsCameraRelativeYaw()
        {
            var solver = new MovementSolver();

            solver.SnapFacing(new Vector2(1f, 0f), 0f);
            Assert.AreEqual(90f, solver.YawDegrees, Tolerance, "right input faces +X at camera yaw 0");

            solver.SnapFacing(new Vector2(0f, 1f), 90f);
            Assert.AreEqual(90f, solver.YawDegrees, Tolerance, "forward input follows the camera yaw");

            solver.SnapFacing(new Vector2(0f, -1f), 0f);
            Assert.AreEqual(180f, Mathf.Abs(solver.YawDegrees), Tolerance, "back input faces -Z at once");
        }

        [Test]
        public void SnapFacingWithZeroInputKeepsYaw()
        {
            var solver = new MovementSolver(40f);

            solver.SnapFacing(Vector2.zero, 90f);

            Assert.AreEqual(40f, solver.YawDegrees, Tolerance);
        }

        [Test]
        public void StepAfterSnapTurnsFromSnappedYaw()
        {
            var solver = new MovementSolver();
            solver.SnapFacing(new Vector2(1f, 0f), 0f);

            // Turning back toward +Z moves at most 30 degrees in one 1/60 s step, from 90 not from 0.
            Step(solver, new Vector2(0f, 1f));

            Assert.AreEqual(60f, solver.YawDegrees, 0.5f);
        }

        private static Vector3 Step(MovementSolver solver, Vector2 input, float cameraYawDegrees = 0f)
        {
            return solver.Step(input, cameraYawDegrees, StepSeconds, Settings).Velocity;
        }
    }
}
