using System;
using Game.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Cameras
{
    /// <summary>
    /// EditMode coverage for the follow solver, at the spec's example settings (orthographic size 6.95 at
    /// 16:9, dead zone 0.1, damping 0.25 s, look-ahead 1.5 m / 0.5 s, hard limit 0.35, player speed 6 m/s).
    /// </summary>
    public sealed class CameraFollowSolverTests
    {
        private const float Dt = 1f / 60f;
        private static readonly ScreenPlane Plane = new ScreenPlane(45f, 45f, 6.95f, 16f / 9f);
        private static readonly float DeadX = 0.1f * Plane.Width;

        private static CameraFollowSettings Settings(
            float lookAhead = 1.5f,
            Vector2? deadZone = null,
            Vector2? hardLimit = null,
            Vector2? boundsCenter = null,
            Vector2? boundsSize = null)
        {
            return new CameraFollowSettings(
                deadZone ?? new Vector2(0.1f, 0.1f),
                0.25f,
                lookAhead,
                6f,
                0.5f,
                hardLimit ?? new Vector2(0.35f, 0.35f),
                boundsCenter ?? Vector2.zero,
                boundsSize ?? new Vector2(400f, 400f),
                0.2f);
        }

        private static CameraFollowSolver Solver(CameraFollowSettings settings, Vector3 player)
        {
            var solver = new CameraFollowSolver(settings);
            solver.Snap(player);
            return solver;
        }

        /// <summary>Unit ground direction that points along the given screen direction.</summary>
        private static Vector2 Dir(float screenX, float screenY)
        {
            return Plane.ScreenToGround(new Vector2(screenX, screenY)).normalized;
        }

        private static Vector3 Move(Vector3 position, Vector2 groundDirection, float metres)
        {
            return position + new Vector3(groundDirection.x, 0f, groundDirection.y) * metres;
        }

        /// <summary>Runs the player at constant speed along a direction, stepping the solver each frame.</summary>
        private static Vector3 Run(CameraFollowSolver solver, Vector3 player, Vector2 direction, float speed, float seconds, Action<Vector3> afterStep = null)
        {
            int steps = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                player = Move(player, direction, speed * Dt);
                solver.Step(player, Dt, Plane);
                afterStep?.Invoke(player);
            }

            return player;
        }

        private static Vector3 Hold(CameraFollowSolver solver, Vector3 player, float seconds)
        {
            return Run(solver, player, Vector2.zero, 0f, seconds);
        }

        private static Vector2 PlayerScreenOffset(CameraFollowSolver solver, Vector3 player)
        {
            return Plane.GroundToScreen(new Vector2(player.x, player.z) - solver.ViewCentre);
        }

        // ---- snap ----

        [Test]
        public void SnapCentresOnThePlayer()
        {
            CameraFollowSolver solver = Solver(Settings(), new Vector3(3f, 0f, -2f));

            Assert.AreEqual(new Vector2(3f, -2f), solver.ViewCentre);
        }

        [Test]
        public void SnapIsClampedToTheBounds()
        {
            CameraFollowSolver solver = Solver(Settings(boundsSize: new Vector2(14f, 14f)), new Vector3(50f, 0f, -50f));

            Assert.AreEqual(new Vector2(7f, -7f), solver.ViewCentre);
        }

        // ---- dead zone ----

        [Test]
        public void AttackLungesInsideTheDeadZoneDoNotMoveTheCamera()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);

            // Three lunges of 0.3 m in 0.1 s, each followed by a pause.
            for (int lunge = 0; lunge < 3; lunge++)
            {
                player = Run(solver, player, Dir(1f, 1f), 3f, 0.1f);
                player = Hold(solver, player, 0.3f);
            }

            Assert.AreEqual(Vector2.zero, solver.ViewCentre);
        }

        [Test]
        public void ShortStepInsideTheDeadZoneDoesNotMoveTheCamera()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);

            player = Run(solver, player, Dir(1f, 0f), 6f, 0.2f);
            Hold(solver, player, 3f);

            Assert.AreEqual(Vector2.zero, solver.ViewCentre);
        }

        [Test]
        public void JumpsDoNotMoveTheCamera()
        {
            var player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);

            for (int i = 0; i < 90; i++)
            {
                player.y = 2f * Mathf.Sin(i * Dt * Mathf.PI * 2f);
                solver.Step(player, Dt, Plane);
            }

            Assert.AreEqual(Vector2.zero, solver.ViewCentre);
        }

        [Test]
        public void JumpWhileRunningMovesTheCameraLikeTheSameRunWithoutJump()
        {
            var flat = Vector3.zero;
            var jumping = Vector3.zero;
            CameraFollowSolver flatSolver = Solver(Settings(), flat);
            CameraFollowSolver jumpSolver = Solver(Settings(), jumping);
            Vector2 direction = Dir(1f, 0f);

            for (int i = 0; i < 180; i++)
            {
                flat = Move(flat, direction, 6f * Dt);
                jumping = Move(jumping, direction, 6f * Dt);
                jumping.y = Mathf.Abs(2f * Mathf.Sin(i * Dt * 6f));
                flatSolver.Step(flat, Dt, Plane);
                jumpSolver.Step(jumping, Dt, Plane);
            }

            Assert.AreEqual(flatSolver.ViewCentre.x, jumpSolver.ViewCentre.x, 1e-5f);
            Assert.AreEqual(flatSolver.ViewCentre.y, jumpSolver.ViewCentre.y, 1e-5f);
        }

        [Test]
        public void NoTimeStepHoldsTheCameraStill()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);
            player = Run(solver, player, Dir(1f, 0f), 6f, 1f);
            Vector2 before = solver.ViewCentre;

            for (int i = 0; i < 30; i++)
            {
                player = Move(player, Dir(1f, 0f), 6f * Dt);
                solver.Step(player, 0f, Plane);
            }

            Assert.AreEqual(before, solver.ViewCentre);
        }

        // ---- damped catch-up ----

        [Test]
        public void CameraStartsMovingOnlyOnceThePlayerCrossesTheDeadZoneEdge()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(lookAhead: 0f), player);
            bool moved = false;

            Run(solver, player, Dir(1f, 0f), 6f, 2f, p =>
            {
                float x = PlayerScreenOffset(solver, p).x;
                if (solver.ViewCentre != Vector2.zero)
                {
                    moved = true;
                }

                if (!moved)
                {
                    Assert.LessOrEqual(x, DeadX + 0.2f);
                }
            });

            Assert.IsTrue(moved);
        }

        [Test]
        public void RunningKeepsThePlayerInViewWithoutPassingTheTarget()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(lookAhead: 0f), player);

            Run(solver, player, Dir(1f, 0f), 6f, 4f, p =>
            {
                float x = PlayerScreenOffset(solver, p).x;
                Assert.Less(x, 0.35f * Plane.Width);
            });
        }

        [Test]
        public void DashOutOfTheDeadZoneDoesNotJumpInOneUpdate()
        {
            Vector3 player = Move(Vector3.zero, Dir(1f, 0f), DeadX);
            CameraFollowSolver solver = Solver(Settings(lookAhead: 0f), Vector3.zero);
            solver.Step(player, Dt, Plane);

            player = Move(player, Dir(1f, 0f), 4f);
            solver.Step(player, Dt, Plane);
            float afterFirst = Plane.GroundToScreen(solver.ViewCentre).x;
            Hold(solver, player, 3f);
            float settled = Plane.GroundToScreen(solver.ViewCentre).x;

            Assert.Less(afterFirst, 1f);
            Assert.AreEqual(4f, settled, 0.05f);
        }

        [Test]
        public void CameraSettlesWithThePlayerAtTheDeadZoneEdgeWithoutPassingIt()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(lookAhead: 0f), player);
            player = Run(solver, player, Dir(1f, 0f), 6f, 1.5f);

            float minOffset = float.MaxValue;
            Run(solver, player, Vector2.zero, 0f, 1.5f, p => minOffset = Mathf.Min(minOffset, PlayerScreenOffset(solver, p).x));

            Assert.AreEqual(DeadX, PlayerScreenOffset(solver, player).x, 0.05f);
            Assert.GreaterOrEqual(minOffset, DeadX - 0.05f);
        }

        // ---- look-ahead ----

        [Test]
        public void SteadyRunBuildsALeadTowardTheRunningDirection()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);

            Run(solver, player, Dir(1f, 0f), 6f, 3f);

            Vector2 lead = Plane.GroundToScreen(solver.Lead);
            Assert.AreEqual(1.5f, lead.x, 0.05f);
            Assert.AreEqual(0f, lead.y, 0.05f);
        }

        [Test]
        public void ReversingSwingsTheLeadGradually()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);
            player = Run(solver, player, Dir(1f, 0f), 6f, 3f);
            float before = Plane.GroundToScreen(solver.Lead).x;

            player = Run(solver, player, Dir(-1f, 0f), 6f, Dt);
            float afterOneFrame = Plane.GroundToScreen(solver.Lead).x;
            Run(solver, player, Dir(-1f, 0f), 6f, 3f);
            float afterThreeSeconds = Plane.GroundToScreen(solver.Lead).x;

            Assert.Greater(afterOneFrame, 0f);
            Assert.Less(before - afterOneFrame, 0.1f);
            Assert.AreEqual(-1.5f, afterThreeSeconds, 0.05f);
        }

        [Test]
        public void LeadReturnsToZeroWithinTwoSecondsOfStopping()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);
            player = Run(solver, player, Dir(1f, 0f), 6f, 3f);

            Hold(solver, player, 2f);

            Assert.Less(solver.Lead.magnitude, 0.05f);
        }

        [Test]
        public void DashLeadIsClampedToTheLookAheadDistance()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);

            Run(solver, player, Dir(1f, 0f), 13f, 1f, _ => Assert.LessOrEqual(solver.Lead.magnitude, 1.5f + 1e-3f));
        }

        [Test]
        public void ZeroLookAheadGivesNoLead()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(lookAhead: 0f), player);

            Run(solver, player, Dir(1f, 1f), 6f, 2f);

            Assert.AreEqual(Vector2.zero, solver.Lead);
        }

        [Test]
        public void SteadyRunSitsCloserToTheViewCentreByTheLead()
        {
            Vector3 start = Vector3.zero;
            CameraFollowSolver withLead = Solver(Settings(), start);
            CameraFollowSolver noLead = Solver(Settings(lookAhead: 0f), start);

            Vector3 playerA = Run(withLead, start, Dir(1f, 0f), 6f, 4f);
            Vector3 playerB = Run(noLead, start, Dir(1f, 0f), 6f, 4f);

            Assert.AreEqual(1.5f, Plane.GroundToScreen(withLead.Lead).x, 0.05f);
            float difference = PlayerScreenOffset(noLead, playerB).x - PlayerScreenOffset(withLead, playerA).x;
            Assert.AreEqual(1.5f, difference, 0.1f);
        }

        [Test]
        public void DodgeBackAndForthLeavesThePlayerInsideTheDeadZoneAndTheCameraNearTheFirstDash()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);

            player = Run(solver, player, Dir(-1f, 0f), 4f / 0.3f, 0.3f);
            player = Hold(solver, player, 3f);
            player = Run(solver, player, Dir(1f, 0f), 4f / 0.3f, 0.3f);
            player = Hold(solver, player, 3f);

            Assert.LessOrEqual(Mathf.Abs(PlayerScreenOffset(solver, player).x), DeadX + 0.05f);
            Assert.Less(Plane.GroundToScreen(solver.ViewCentre).x, -0.5f);
        }

        // ---- hard limit ----

        [Test]
        public void DashAwayFromTheCameraStaysInsideTheHardLimit()
        {
            Vector3 player = Move(Vector3.zero, Dir(0f, -1f), 0.1f * Plane.Height);
            CameraFollowSolver solver = Solver(Settings(), Vector3.zero);
            solver.Step(player, Dt, Plane);

            Run(solver, player, Dir(0f, -1f), 4f / 0.3f, 0.3f, p =>
                Assert.LessOrEqual(Mathf.Abs(PlayerScreenOffset(solver, p).y), 0.35f * Plane.Height + 1e-3f));
        }

        [Test]
        public void SingleUpdateDashBeyondTheLimitIsPulledBackToIt()
        {
            Vector3 player = Vector3.zero;
            var tight = Settings(deadZone: new Vector2(0.05f, 0.05f), hardLimit: new Vector2(0.1f, 0.1f));
            CameraFollowSolver solver = Solver(tight, player);

            player = Move(player, Dir(1f, 0f), 10f);
            solver.Step(player, Dt, Plane);

            Assert.AreEqual(0.1f * Plane.Width, PlayerScreenOffset(solver, player).x, 1e-3f);
        }

        [Test]
        public void LongDiagonalRunStaysInsideTheHardLimit()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);
            Vector2 direction = Dir(1f, 1f);

            Run(solver, player, direction, 6f, 5f, p =>
            {
                Vector2 offset = PlayerScreenOffset(solver, p);
                Assert.LessOrEqual(Mathf.Abs(offset.x), 0.35f * Plane.Width + 1e-3f);
                Assert.LessOrEqual(Mathf.Abs(offset.y), 0.35f * Plane.Height + 1e-3f);
            });
        }

        [Test]
        public void SteadyRunHoldsAStablePlayerScreenPosition()
        {
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(Settings(), player);
            player = Run(solver, player, Dir(1f, 0f), 6f, 4f);
            float previous = PlayerScreenOffset(solver, player).x;

            Run(solver, player, Dir(1f, 0f), 6f, 1f, p =>
            {
                float x = PlayerScreenOffset(solver, p).x;
                Assert.Less(Mathf.Abs(x - previous), 0.005f * Plane.Width);
                previous = x;
            });
        }

        // ---- bounds ----

        [Test]
        public void ViewCentreNeverLeavesTheBounds()
        {
            var bounds = Settings(boundsSize: new Vector2(14f, 14f));
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(bounds, player);

            Run(solver, player, Dir(1f, 1f), 6f, 6f, _ =>
            {
                Assert.LessOrEqual(Mathf.Abs(solver.ViewCentre.x), 7f + 1e-4f);
                Assert.LessOrEqual(Mathf.Abs(solver.ViewCentre.y), 7f + 1e-4f);
            });
        }

        [Test]
        public void BoundsWinOverTheHardLimitNearAWall()
        {
            var bounds = Settings(boundsSize: new Vector2(14f, 14f));
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(bounds, player);

            player = Run(solver, player, new Vector2(1f, 0f), 6f, 5f);

            Assert.AreEqual(7f, solver.ViewCentre.x, 1e-4f);
            Assert.Greater(Mathf.Abs(PlayerScreenOffset(solver, player).x), 0.35f * Plane.Width);
        }

        [Test]
        public void LeavingTheWallDoesNotMoveTheCameraUntilTheFollowRulesCallForIt()
        {
            var bounds = Settings(lookAhead: 0f, boundsSize: new Vector2(14f, 14f));
            Vector3 player = Vector3.zero;
            CameraFollowSolver solver = Solver(bounds, player);
            player = Run(solver, player, new Vector2(1f, 0f), 6f, 5f);
            player = Hold(solver, player, 1f);
            Vector2 atWall = solver.ViewCentre;

            // Walk back by less than the distance that would bring the player to the dead zone's edge.
            Run(solver, player, new Vector2(-1f, 0f), 6f, 0.2f);

            Assert.AreEqual(atWall.x, solver.ViewCentre.x, 1e-3f);
            Assert.AreEqual(atWall.y, solver.ViewCentre.y, 1e-3f);
        }
    }
}
