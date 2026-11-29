using System.Collections.Generic;
using Game.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Movement
{
    /// <summary>
    /// EditMode coverage for the player-dash and player-jump requirements. The machine is driven with
    /// explicit delta times, using the specs' example settings (4 m in 0.3 s, 0.15 s recovery,
    /// invulnerable 0 to 0.25 s, 0.4 s cooldown, 1.2 m jump, 0.1 s landing).
    /// </summary>
    public sealed class MobilityStateMachineTests
    {
        private static readonly Vector2 NoInput = Vector2.zero;
        private static readonly Vector2 Right = new Vector2(1f, 0f);
        private static readonly Vector2 Up = new Vector2(0f, 1f);

        private static MobilityStateMachine Create(MobilityTimings timings = null)
        {
            return new MobilityStateMachine(timings ?? new MobilityTimings());
        }

        /// <summary>Ticks the machine in uneven steps that sum to <paramref name="seconds"/>, and returns the dash displacement.</summary>
        private static Vector3 Run(MobilityStateMachine machine, float seconds, bool grounded = true, float verticalVelocity = 0f)
        {
            float[] steps = { 0.013f, 0.021f, 0.007f, 0.016f, 0.005f };
            Vector3 total = Vector3.zero;
            float left = seconds;
            for (int i = 0; left > 1e-7f; i++)
            {
                float dt = Mathf.Min(steps[i % steps.Length], left);
                machine.Tick(dt, grounded, verticalVelocity);
                total += machine.DashDisplacementThisTick;
                left -= dt;
            }

            return total;
        }

        private static void Takeoff(MobilityStateMachine machine)
        {
            Assert.IsTrue(machine.TryJump(grounded: true));
            machine.Tick(0.016f, grounded: true, verticalVelocity: 5f);
        }

        // ---- dash start ----

        [Test]
        public void DashStartsFromIdleInTheSameUpdate()
        {
            var machine = Create();

            Assert.IsTrue(machine.TryDash(NoInput, 0f, 0f));
            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);
        }

        [Test]
        public void PressesDuringADashAreRefused()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);

            Assert.IsFalse(machine.TryDash(Right, 0f, 0f), "holding must not start a second dash");
            Run(machine, 0.1f);
            Assert.IsFalse(machine.TryDash(Right, 0f, 0f));
        }

        [Test]
        public void DashWithoutInputGoesBackwards()
        {
            var machine = Create();
            machine.TryDash(NoInput, 0f, 0f);

            Vector3 moved = Run(machine, 0.3f);

            Assert.AreEqual(DashKind.Back, machine.DashKind);
            Assert.AreEqual(-4f, moved.z, 1e-3f);
            Assert.AreEqual(0f, moved.x, 1e-3f);
        }

        [Test]
        public void DashKindFollowsTheInputRelativeToFacing()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Assert.AreEqual(DashKind.Right, machine.DashKind);

            machine = Create();
            machine.TryDash(Up, 0f, 0f);
            Assert.AreEqual(DashKind.Forward, machine.DashKind);
        }

        // ---- distance ----

        [Test]
        public void DashCoversItsDistanceExactlyOverUnevenTicks()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);

            Vector3 half = Run(machine, 0.15f);
            Vector3 rest = Run(machine, 0.15f);

            Assert.AreEqual(2f, half.x, 1e-3f);
            Assert.AreEqual(4f, (half + rest).x, 1e-3f);
            Assert.AreEqual(0f, (half + rest).z, 1e-3f);
        }

        [Test]
        public void DashDistanceIsExactAtAnyFrameRate()
        {
            foreach (float dt in new[] { 1f / 30f, 1f / 60f, 1f / 144f })
            {
                var machine = Create();
                machine.TryDash(Right, 0f, 0f);
                Vector3 total = Vector3.zero;
                for (int i = 0; i < 100; i++)
                {
                    machine.Tick(dt, true, 0f);
                    total += machine.DashDisplacementThisTick;
                }

                Assert.AreEqual(4f, total.x, 1e-3f, $"dt {dt}");
            }
        }

        [Test]
        public void DashDirectionIsFixedForTheWholeDash()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);

            Vector3 first = machine.DashDirectionVector;
            Vector3 moved = Run(machine, 0.3f);

            Assert.AreEqual(first, machine.DashDirectionVector);
            Assert.AreEqual(0f, moved.z, 1e-4f);
        }

        [Test]
        public void ConfiguredDistanceIsUsed()
        {
            var machine = Create(new MobilityTimings(dashDistance: 6f));
            machine.TryDash(Right, 0f, 0f);

            Assert.AreEqual(6f, Run(machine, 0.3f).x, 1e-3f);
        }

        [Test]
        public void OneLongTickCrossesDashRecoveryAndCooldown()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);

            machine.Tick(1f, true, 0f);

            Assert.AreEqual(4f, machine.DashDisplacementThisTick.x, 1e-4f);
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
            Assert.AreEqual(0f, machine.CooldownRemaining, 1e-5f, "0.7 s after the dash ended outlasts the 0.4 s cooldown");
        }

        // ---- recovery ----

        [Test]
        public void RecoveryStandsStillFromDashEndToRecoveryEnd()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);

            Run(machine, 0.3f);
            Assert.AreEqual(MobilityPhase.DashRecovery, machine.Phase);

            Vector3 during = Run(machine, 0.14f);
            Assert.AreEqual(MobilityPhase.DashRecovery, machine.Phase);
            Assert.AreEqual(Vector3.zero, during);

            Run(machine, 0.02f);
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void ZeroRecoveryGoesStraightToNone()
        {
            var machine = Create(new MobilityTimings(dashRecovery: 0f));
            machine.TryDash(Right, 0f, 0f);

            Run(machine, 0.3f);

            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void EndForActionCutsARecovery()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.35f);

            machine.EndForAction();

            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void EndForActionDoesNotCutADashOrAJumpInTheAir()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            machine.EndForAction();
            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);

            machine = Create();
            Takeoff(machine);
            machine.EndForAction();
            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);
        }

        // ---- invulnerability ----

        [Test]
        public void InvulnerabilityOpensAtTheDashStartAndClosesAtItsEnd()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Assert.IsTrue(machine.IsInvulnerable, "the window starts at 0 s");

            Run(machine, 0.1f);
            Assert.IsTrue(machine.IsInvulnerable);

            Run(machine, 0.14f); // 0.24
            Assert.IsTrue(machine.IsInvulnerable);

            Run(machine, 0.01f); // 0.25
            Assert.IsFalse(machine.IsInvulnerable);

            Run(machine, 0.05f); // 0.30
            Assert.IsFalse(machine.IsInvulnerable);
        }

        [Test]
        public void InvulnerabilityCanStartLater()
        {
            var machine = Create(new MobilityTimings(invulnerabilityStart: 0.1f, invulnerabilityEnd: 0.2f));
            machine.TryDash(Right, 0f, 0f);
            Assert.IsFalse(machine.IsInvulnerable);

            Run(machine, 0.15f);
            Assert.IsTrue(machine.IsInvulnerable);
        }

        [Test]
        public void InvulnerabilityIsNotActiveInRecoveryOrIdle()
        {
            var machine = Create();
            Assert.IsFalse(machine.IsInvulnerable);

            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.35f);

            Assert.IsFalse(machine.IsInvulnerable);
        }

        [Test]
        public void EndForDashAttackClosesTheWindowAtOnce()
        {
            var machine = Create();
            machine.TryDash(Up, 0f, 0f);
            Run(machine, 0.1f);
            Assert.IsTrue(machine.IsInvulnerable);

            Assert.IsTrue(machine.EndForDashAttack());

            Assert.IsFalse(machine.IsInvulnerable);
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void EndForDashAttackReportsTheRemainingDistanceAndTime()
        {
            var machine = Create();
            machine.TryDash(Up, 0f, 0f);
            Run(machine, 0.1f);

            machine.EndForDashAttack();

            Assert.AreEqual(0.2f, machine.DashRemainingSeconds, 1e-3f);
            Assert.AreEqual(4f * 2f / 3f, machine.DashRemainingDistance, 1e-3f);
        }

        [Test]
        public void DashAttackAtTheStartOwesTheWholeDash()
        {
            var machine = Create();
            machine.TryDash(Up, 0f, 0f);

            machine.EndForDashAttack();

            Assert.AreEqual(0.3f, machine.DashRemainingSeconds, 1e-5f);
            Assert.AreEqual(4f, machine.DashRemainingDistance, 1e-5f);
        }

        [Test]
        public void DistanceBeforeAndCarriedAfterAddUpToTheDashDistance()
        {
            var machine = Create();
            machine.TryDash(Up, 0f, 0f);
            Vector3 before = Run(machine, 0.13f);

            machine.EndForDashAttack();

            Assert.AreEqual(4f, before.magnitude + machine.DashRemainingDistance, 1e-3f);
        }

        [Test]
        public void EndForDashAttackOnlyAppliesToAForwardDash()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);

            Assert.IsFalse(machine.EndForDashAttack());
            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);

            Assert.IsFalse(Create().EndForDashAttack(), "idle machine");
        }

        [Test]
        public void StopClosesTheWindowAtOnce()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.1f);

            machine.Stop();

            Assert.IsFalse(machine.IsInvulnerable);
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        // ---- cooldown ----

        [Test]
        public void PressAtPointTwoSecondsAfterTheDashEndedIsRefused()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.3f);
            Run(machine, 0.2f);

            Assert.IsFalse(machine.TryDash(Right, 0f, 0f));
            Run(machine, 0.1f);
            Assert.IsFalse(machine.TryDash(Right, 0f, 0f), "a refused press is not remembered");
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void PressAtPointFiveSecondsAfterTheDashEndedIsAccepted()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.3f);
            Run(machine, 0.5f);

            Assert.IsTrue(machine.TryDash(Right, 0f, 0f));
        }

        [Test]
        public void CooldownDoesNotRunDuringTheDash()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.2f);

            Assert.AreEqual(0f, machine.CooldownRemaining);
        }

        [Test]
        public void CooldownStartsWhenAForwardDashIsTurnedIntoAnAttack()
        {
            var machine = Create();
            machine.TryDash(Up, 0f, 0f);
            Run(machine, 0.1f);
            machine.EndForDashAttack();

            Assert.AreEqual(0.4f, machine.CooldownRemaining, 1e-5f);
            Assert.IsFalse(machine.TryDash(Up, 0f, 0f));
        }

        [Test]
        public void ADashCanFollowADashRecoveryWhenTheCooldownIsShorterThanIt()
        {
            var machine = Create(new MobilityTimings(dashCooldown: 0.05f));
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.3f + 0.06f);
            Assert.AreEqual(MobilityPhase.DashRecovery, machine.Phase);

            Assert.IsTrue(machine.TryDash(Right, 0f, 0f));
            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);
        }

        // ---- dash versus jump ----

        [Test]
        public void DashIsRefusedWhileAirborne()
        {
            var machine = Create();
            Takeoff(machine);

            Assert.IsFalse(machine.TryDash(Right, 0f, 0f));

            machine.Tick(0.016f, true, -1f); // Falling
            Assert.IsFalse(machine.TryDash(Right, 0f, 0f));
        }

        [Test]
        public void JumpIsRefusedDuringADash()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.1f);

            Assert.IsFalse(machine.TryJump(grounded: true));
            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);
        }

        [Test]
        public void JumpCutsADashRecovery()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.35f);

            Assert.IsTrue(machine.TryJump(grounded: true));
            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);
        }

        [Test]
        public void DashCutsALanding()
        {
            var machine = Create();
            Takeoff(machine);
            machine.Tick(0.016f, true, -1f); // Falling
            machine.Tick(0.016f, true, -1f); // Landing
            Assert.AreEqual(MobilityPhase.Landing, machine.Phase);

            Assert.IsTrue(machine.TryDash(Right, 0f, 0f));
            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);
        }

        // ---- jump ----

        [Test]
        public void JumpIsRefusedWhenNotGrounded()
        {
            var machine = Create();

            Assert.IsFalse(machine.TryJump(grounded: false));
            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void JumpIsRefusedWhileAirborne()
        {
            var machine = Create();
            Takeoff(machine);

            Assert.IsFalse(machine.TryJump(grounded: true), "holding Space must not bounce");
        }

        [Test]
        public void LaunchSpeedMatchesTheHeightAndOnlyLastsTheTakeoffTick()
        {
            var machine = Create(new MobilityTimings(jumpHeight: 1.2f, gravity: -25f));

            Assert.IsTrue(machine.TryJump(grounded: true));
            float expected = Mathf.Sqrt(2f * 25f * 1.2f);
            Assert.AreEqual(expected, machine.LaunchSpeedThisTick, 1e-4f);

            machine.Tick(0.016f, true, expected);
            Assert.AreEqual(0f, machine.LaunchSpeedThisTick);
        }

        [Test]
        public void JumpPassesRisingFallingLandingThenNone()
        {
            var machine = Create();
            var phases = new List<MobilityPhase>();
            machine.PhaseChanged += (from, to) => phases.Add(to);

            machine.TryJump(grounded: true);
            machine.Tick(0.016f, true, 7f); // the stale grounded reading at takeoff must not matter
            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);

            machine.Tick(0.016f, false, 3f);
            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);

            machine.Tick(0.016f, false, 0f);
            Assert.AreEqual(MobilityPhase.Falling, machine.Phase);

            machine.Tick(0.016f, false, -4f);
            Assert.AreEqual(MobilityPhase.Falling, machine.Phase);

            machine.Tick(0.016f, true, -8f);
            Assert.AreEqual(MobilityPhase.Landing, machine.Phase);

            // The touchdown tick (0.016 s) already counts toward the 0.1 s landing.
            Run(machine, 0.07f);
            Assert.AreEqual(MobilityPhase.Landing, machine.Phase);
            Run(machine, 0.02f);
            Assert.AreEqual(MobilityPhase.None, machine.Phase);

            CollectionAssert.AreEqual(
                new[] { MobilityPhase.Rising, MobilityPhase.Falling, MobilityPhase.Landing, MobilityPhase.None },
                phases);
        }

        [Test]
        public void RisingIgnoresGroundedUntilTheVelocityTurns()
        {
            var machine = Create();
            machine.TryJump(grounded: true);

            machine.Tick(0.016f, true, 5f);
            machine.Tick(0.016f, true, 4f);

            Assert.AreEqual(MobilityPhase.Rising, machine.Phase);
        }

        [Test]
        public void ZeroLandingDurationEndsTheJumpOnTouchdown()
        {
            var machine = Create(new MobilityTimings(landingDuration: 0f));
            Takeoff(machine);
            machine.Tick(0.016f, false, 0f);

            machine.Tick(0.016f, true, -8f);

            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void EndForActionCutsALanding()
        {
            var machine = Create();
            Takeoff(machine);
            machine.Tick(0.016f, false, 0f);
            machine.Tick(0.016f, true, -8f);
            Assert.AreEqual(MobilityPhase.Landing, machine.Phase);

            machine.EndForAction();

            Assert.AreEqual(MobilityPhase.None, machine.Phase);
        }

        [Test]
        public void AJumpDoesNotTouchTheDashCooldownOrInvulnerability()
        {
            var machine = Create();
            Takeoff(machine);

            Assert.IsFalse(machine.IsInvulnerable);
            Assert.AreEqual(0f, machine.CooldownRemaining);
        }

        // ---- pause and stop ----

        [Test]
        public void ZeroDeltaTimeChangesNothing()
        {
            var machine = Create();
            machine.TryDash(Right, 0f, 0f);
            Run(machine, 0.1f);
            float elapsed = machine.Elapsed;

            for (int i = 0; i < 100; i++)
            {
                machine.Tick(0f, true, 0f);
            }

            Assert.AreEqual(MobilityPhase.Dash, machine.Phase);
            Assert.AreEqual(elapsed, machine.Elapsed);
            Assert.AreEqual(Vector3.zero, machine.DashDisplacementThisTick);
            Assert.IsTrue(machine.IsInvulnerable);

            Run(machine, 0.2f);
            Assert.AreEqual(MobilityPhase.DashRecovery, machine.Phase);
        }

        [Test]
        public void ZeroDeltaTimeAtTheApexHoldsTheJump()
        {
            var machine = Create();
            Takeoff(machine);
            machine.Tick(0.016f, false, 0f);

            machine.Tick(0f, true, -9f);

            Assert.AreEqual(MobilityPhase.Falling, machine.Phase, "a frozen tick must not read the ground");
        }

        [Test]
        public void StopEndsAJumpAndIgnoresLaterPresses()
        {
            var machine = Create();
            Takeoff(machine);

            machine.Stop();

            Assert.AreEqual(MobilityPhase.None, machine.Phase);
            Assert.IsFalse(machine.TryDash(Right, 0f, 0f));
            Assert.IsFalse(machine.TryJump(grounded: true));
        }

        [Test]
        public void ConstructorRejectsNullTimings()
        {
            Assert.Throws<System.ArgumentNullException>(() => new MobilityStateMachine(null));
        }
    }
}
