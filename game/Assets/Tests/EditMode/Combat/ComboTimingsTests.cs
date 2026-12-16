using System.Collections.Generic;
using Game.Combat;
using Game.Combat.Moves;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the "Invalid configuration is rejected" requirement. Attacks are authored in
    /// 60 fps frames; each rejection names the attack and the field.
    /// </summary>
    public sealed class ComboTimingsTests
    {
        [Test]
        public void DefaultTimingsAreValid()
        {
            Assert.IsNull(TestTimings.Default().Validate());
        }

        [Test]
        public void ChainWindowEndingAfterTheMoveIsRejected()
        {
            // Attack2 lasts 90 frames; the window ends at 91.
            var attack2 = TestTimings.Attack2.WithChain(15, 91);

            string error = TestTimings.With(attack2: attack2).Validate();

            StringAssert.Contains("Attack2", error);
            StringAssert.Contains("Chain window end position", error);
        }

        [Test]
        public void ChainWindowReachingIntoRecoveryIsValid()
        {
            var attack2 = TestTimings.Attack2.WithChain(15, 72);

            Assert.IsNull(TestTimings.With(attack2: attack2).Validate());
        }

        [Test]
        public void ChainWindowEndingExactlyAtTheMoveEndIsValid()
        {
            var attack2 = TestTimings.Attack2;
            attack2 = attack2.WithChain(15, attack2.move.TotalFrames);

            Assert.IsNull(TestTimings.With(attack2: attack2).Validate());
        }

        [Test]
        public void ChainStartAfterEndIsRejected()
        {
            string error = TestTimings.With(attack1: TestTimings.Attack1.WithChain(18, 12)).Validate();

            StringAssert.Contains("Attack1", error);
            StringAssert.Contains("Chain window start", error);
        }

        [Test]
        public void NegativeChainStartIsRejected()
        {
            StringAssert.Contains("Chain window start", TestTimings.With(attack1: TestTimings.Attack1.WithChain(-6, 12)).Validate());
        }

        [Test]
        public void AttackWithoutAChainWindowIsRejected()
        {
            string error = TestTimings.With(attack2: TestTimings.Attack2.WithChain(-1, -1)).Validate();

            StringAssert.Contains("Attack2", error);
            StringAssert.Contains("Chain window", error);
        }

        [Test]
        public void AttackWithTwoChainWindowsIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.move.windows.Add(MoveWindow.FromFrames(attack1.move, MoveWindowType.Chain, 40, 50));

            string error = TestTimings.With(attack1: attack1).Validate();

            StringAssert.Contains("Attack1", error);
            StringAssert.Contains("Chain window", error);
        }

        [Test]
        public void ZeroStartupIsRejected()
        {
            var attack3 = TestTimings.Attack3;
            attack3.move.startupFrames = 0;
            attack3.move.activeFrames = 45;

            StringAssert.Contains("Attack3.startupFrames", TestTimings.With(attack3: attack3).Validate());
        }

        [Test]
        public void ZeroRecoveryIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1.move.recoveryFrames = 0;

            StringAssert.Contains("Attack1.recoveryFrames", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void NegativeBufferIsRejected()
        {
            StringAssert.Contains("Input buffer", TestTimings.With(buffer: -1).Validate());
        }

        [Test]
        public void NegativeCrossfadeIsRejected()
        {
            var timings = new ComboTimings(TestTimings.Attack1, TestTimings.Attack2, TestTimings.Attack3, 15, -1, 6, 9);

            StringAssert.Contains("crossfade", timings.Validate());
        }

        [Test]
        public void NegativeHitstopIsRejected()
        {
            var attack2 = TestTimings.Attack2;
            attack2.move.hitstopFrames = -3;

            string error = TestTimings.With(attack2: attack2).Validate();

            StringAssert.Contains("Attack2.hitstopFrames", error);
        }

        [Test]
        public void NegativeLungeDistanceIsRejected()
        {
            StringAssert.Contains("Attack2 lunge distance", TestTimings.With(attack2: TestTimings.Attack2.WithLunge(-0.1f, 6)).Validate());
        }

        [Test]
        public void LungeLongerThanStartupPlusActiveIsRejected()
        {
            var attack1 = TestTimings.Attack1;
            attack1 = attack1.WithLunge(0.3f, attack1.move.ActiveEndFrame + 1);

            StringAssert.Contains("Attack1 lunge end", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void LungeDistanceWithoutFramesIsRejected()
        {
            StringAssert.Contains("Attack1 lunge end", TestTimings.With(attack1: TestTimings.Attack1.WithLunge(0.3f, 0)).Validate());
        }

        [Test]
        public void NegativeLungeFramesIsRejected()
        {
            StringAssert.Contains("Attack1 lunge end", TestTimings.With(attack1: TestTimings.Attack1.WithLunge(0f, -1)).Validate());
        }

        [Test]
        public void ZeroLungeIsValid()
        {
            Assert.IsNull(TestTimings.With(attack1: TestTimings.Attack1.WithLunge(0f, 0)).Validate());
        }

        [Test]
        public void Attack3ChainWindowIsNotChecked()
        {
            var attack3 = TestTimings.Attack3;
            attack3.move.windows.Add(MoveWindow.FromFrames(attack3.move, MoveWindowType.Chain, 30, 500));

            Assert.IsNull(TestTimings.With(attack3: attack3).Validate());
        }

        // ---- hit values ----

        [Test]
        public void ValidHitIsAccepted()
        {
            Assert.IsNull(TestTimings.With(attack1: TestTimings.Attack1.WithHit(6, 12)).Validate());
        }

        [Test]
        public void HitWindowStartingBeforeActiveIsRejected()
        {
            // Attack1's active phase is frames 14-25; the window runs 12-17.
            var attack1 = TestTimings.Attack1.WithHit(14, 17);
            attack1.move.windows.RemoveAll(w => w.type == MoveWindowType.Hit);
            attack1.move.windows.Add(MoveWindow.FromFrames(attack1.move, MoveWindowType.Hit, 12, 17));

            string error = TestTimings.With(attack1: attack1).Validate();

            StringAssert.Contains("Attack1", error);
            StringAssert.Contains("Hit window start", error);
        }

        [Test]
        public void HitWindowPastTheActivePhaseIsRejected()
        {
            // Attack1's active phase is frames 14-25; the Hit window is configured to end at 27.
            var attack1 = TestTimings.Attack1.WithHit(14, 27);

            string error = TestTimings.With(attack1: attack1).Validate();

            StringAssert.Contains("Attack1", error);
            StringAssert.Contains("Hit window end", error);
        }

        [Test]
        public void HitWindowEndingExactlyAtTheActiveEndIsValid()
        {
            var attack1 = TestTimings.Attack1.WithHit(14, 25); // active 14-25

            Assert.IsNull(TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void ActiveHitWithZeroDamageIsRejected()
        {
            var attack2 = TestTimings.Attack2.WithHit(7, 15, 0);

            StringAssert.Contains("attack2.hit.damage", TestTimings.With(attack2: attack2).Validate());
        }

        [Test]
        public void ActiveHitWithFlatHitboxIsRejected()
        {
            var attack3 = TestTimings.Attack3.WithHit(30, 40);
            attack3.hit.hitboxSize = new Vector3(1f, 0f, 1f);

            StringAssert.Contains("attack3.hit.hitboxSize", TestTimings.With(attack3: attack3).Validate());
        }

        [Test]
        public void NegativeDamageIsRejectedEvenWithoutAHitWindow()
        {
            var attack1 = TestTimings.Attack1;
            attack1.hit = new AttackHitConfig(-5, Vector3.zero, Vector3.zero);

            StringAssert.Contains("attack1.hit.damage", TestTimings.With(attack1: attack1).Validate());
        }

        [Test]
        public void NoHitWindowWithZeroDamageIsValid()
        {
            var attack1 = TestTimings.Attack1;
            attack1.hit = new AttackHitConfig(0, Vector3.zero, Vector3.zero);

            Assert.IsFalse(attack1.HasHitWindow);
            Assert.IsNull(TestTimings.With(attack1: attack1).Validate());
        }

        // ---- stun ----

        [Test]
        public void NegativeStunIsRejectedByName()
        {
            StringAssert.Contains("Attack3 stun frames", TestTimings.With(attack3: TestTimings.Attack3.WithStun(-12)).Validate());
            StringAssert.Contains("DashAttack stun frames", TestTimings.With(dashAttack: TestTimings.DashAttack.WithStun(-12)).Validate());
        }

        [Test]
        public void ZeroAndPositiveStunAreAccepted()
        {
            Assert.IsNull(TestTimings.With(attack1: TestTimings.Attack1.WithStun(0)).Validate());
            Assert.IsNull(TestTimings.With(attack1: TestTimings.Attack1.WithStun(18)).Validate());
        }

        [Test]
        public void StunFramesConvertToSeconds()
        {
            Assert.AreEqual(0.7f, TestTimings.Attack1.WithStun(42).StunSeconds, 1e-6f);
        }

        // ---- dash attack ----

        [Test]
        public void DashAttackHitWindowEndingPastItsActivePhaseIsRejectedByName()
        {
            var dash = TestTimings.DashAttack;
            dash.move.windows.RemoveAll(w => w.type == MoveWindowType.Hit);
            dash.move.windows.Add(MoveWindow.FromFrames(dash.move, MoveWindowType.Hit, 9, 24)); // active phase is 9-18

            string error = TestTimings.With(dashAttack: dash).Validate();

            StringAssert.Contains("DashAttack", error);
            StringAssert.Contains("Hit window end", error);
        }

        [Test]
        public void DashAttackWithoutAChainWindowIsAccepted()
        {
            Assert.IsFalse(TestTimings.DashAttack.HasChainWindow);
            Assert.IsNull(TestTimings.With(dashAttack: TestTimings.DashAttack).Validate());
        }

        [Test]
        public void DashAttackChainWindowIsNotChecked()
        {
            var dash = TestTimings.DashAttack;
            dash.move.windows.Add(MoveWindow.FromFrames(dash.move, MoveWindowType.Chain, 40, 900));

            Assert.IsNull(TestTimings.With(dashAttack: dash).Validate());
        }

        [Test]
        public void DashAttackIsCheckedByTheOtherRules()
        {
            var dash = TestTimings.DashAttack;
            dash.move.startupFrames = 0;
            StringAssert.Contains("DashAttack.startupFrames", TestTimings.With(dashAttack: dash).Validate());

            dash = TestTimings.DashAttack;
            dash.move.recoveryFrames = 0;
            StringAssert.Contains("DashAttack.recoveryFrames", TestTimings.With(dashAttack: dash).Validate());

            dash = TestTimings.DashAttack.WithLunge(1.5f, 19); // startup plus active is 18
            StringAssert.Contains("DashAttack lunge end", TestTimings.With(dashAttack: dash).Validate());
        }

        [Test]
        public void StepFourIsTheDashAttackStepFiveThePlungeAndTreeStepsAreAbsent()
        {
            ComboTimings timings = TestTimings.Default();

            Assert.AreEqual(ComboTimings.DashAttackStep, 4);
            Assert.AreEqual(ComboTimings.PlungeStep, 5);
            Assert.AreEqual(timings.DashAttack.move.TotalFrames, timings.GetStep(4).move.TotalFrames);
            Assert.AreEqual(timings.Plunge.move.TotalFrames, timings.GetStep(5).move.TotalFrames);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => timings.GetStep(6));
            Assert.IsFalse(timings.HasStep(ComboTimings.N4Step), "the linear combo has no tree moves");
        }

        [Test]
        public void DefaultDashAttackMatchesTheDesign()
        {
            AttackStepConfig dash = ComboTimings.DefaultDashAttack;

            Assert.AreEqual(9, dash.move.startupFrames);
            Assert.AreEqual(9, dash.move.activeFrames);
            Assert.AreEqual(48, dash.move.recoveryFrames);
            Assert.AreEqual(0.3f, dash.AttackSeconds, 1e-6f);
            Assert.AreEqual(0.8f, dash.RecoverySeconds, 1e-6f);
            Assert.AreEqual(1.5f, dash.lungeDistance);
            Assert.AreEqual(12, dash.LungeFrames);
            Assert.AreEqual(0.15f, dash.HitStartSeconds, 1e-6f);
            Assert.AreEqual(0.30f, dash.HitEndSeconds, 1e-6f);
            Assert.AreEqual(20, dash.hit.damage);
            Assert.IsNull(TestTimings.With(dashAttack: dash).Validate());
        }

        // ---- snapshot ----

        [Test]
        public void TimingsAreASnapshotOfTheSourceMoves()
        {
            var attack1 = TestTimings.Attack1;
            ComboTimings timings = TestTimings.With(attack1: attack1);

            attack1.move.recoveryFrames = 1; // an Inspector edit after the snapshot

            Assert.AreEqual(55, timings.GetStep(1).move.recoveryFrames);
        }

        [Test]
        public void SecondsAreFramesAtSixtyFps()
        {
            ComboTimings timings = TestTimings.With(buffer: 15);

            Assert.AreEqual(0.25f, timings.InputBufferSeconds, 1e-6f);
            Assert.AreEqual(0.05f, timings.AttackCrossfadeSeconds, 1e-6f);
            Assert.AreEqual(0.1f, timings.RecoveryCrossfadeSeconds, 1e-6f);
            Assert.AreEqual(0.15f, timings.ExitCrossfadeSeconds, 1e-6f);
        }
    }

    /// <summary>The spec's example configuration, shared by the combo tests. All times are 60 fps frames.</summary>
    internal static class TestTimings
    {
        // Seconds noted for reference. Each attack has a Cancel window over its whole move and no Hit window.
        public static AttackStepConfig Attack1 => Step(25, 0, 55, 12, 48, 0.3f, 6);   // 0.417 s + 0.917 s, chain 0.20-0.80 s
        public static AttackStepConfig Attack2 => Step(33, 0, 57, 15, 54, 0.3f, 6);   // 0.55 s + 0.95 s, chain 0.25-0.90 s
        public static AttackStepConfig Attack3 => Step(45, 0, 55, -1, -1, 0.5f, 9);   // 0.75 s + 0.917 s, no chain

        public static AttackStepConfig DashAttack => ComboTimings.DefaultDashAttack;

        public static AttackStepConfig Step(
            int startup, int active, int recovery, int chainStart, int chainEnd, float lungeDistance, int lungeFrames)
        {
            var move = new MoveData
            {
                startupFrames = startup,
                activeFrames = active,
                recoveryFrames = recovery,
            };
            move.windows.Add(MoveWindow.WholeMove(MoveWindowType.Cancel));
            if (chainStart >= 0)
            {
                move.windows.Add(MoveWindow.FromFrames(move, MoveWindowType.Chain, chainStart, chainEnd));
            }

            return new AttackStepConfig(move, lungeDistance, lungeFrames, new AttackHitConfig(0, Vector3.zero, Vector3.zero));
        }

        public static ComboTimings Default()
        {
            return With();
        }

        public static ComboTimings With(
            AttackStepConfig? attack1 = null,
            AttackStepConfig? attack2 = null,
            AttackStepConfig? attack3 = null,
            int buffer = 15,
            AttackStepConfig? dashAttack = null)
        {
            return new ComboTimings(
                attack1 ?? Attack1,
                attack2 ?? Attack2,
                attack3 ?? Attack3,
                buffer,
                3,
                6,
                9,
                dashAttack);
        }
    }

    /// <summary>Copy-and-modify helpers for <see cref="AttackStepConfig"/> in tests. Each returns a copy with its own move data.</summary>
    internal static class AttackStepTestExtensions
    {
        /// <summary>Replaces the Chain window. A start below 0 removes it.</summary>
        public static AttackStepConfig WithChain(this AttackStepConfig step, int start, int end)
        {
            step = step.Clone();
            step.move.windows.RemoveAll(w => w.type == MoveWindowType.Chain);
            if (start >= 0 || end >= 0)
            {
                step.move.windows.Add(MoveWindow.FromFrames(step.move, MoveWindowType.Chain, start, end));
            }

            return step;
        }

        /// <summary>Sets the lunge and returns the copy.</summary>
        public static AttackStepConfig WithLunge(this AttackStepConfig step, float distance, int frames)
        {
            step = step.Clone();
            step.lungeDistance = distance;
            step.lungeEnd = MovePoint.AtFrame(step.move, frames, true);
            return step;
        }

        public static AttackStepConfig WithStun(this AttackStepConfig step, int frames)
        {
            step.stunFrames = frames;
            return step.Clone();
        }

        /// <summary>
        /// Gives the attack a Hit window over [start, end). The active phase starts at the window, keeping the
        /// attack state's length, so the move stays valid. A start of 0 means no startup, which only the
        /// state machine accepts. Damage and hitbox are set to usable values.
        /// </summary>
        public static AttackStepConfig WithHit(this AttackStepConfig step, int start, int end, int damage = 10)
        {
            int attackFrames = step.move.ActiveEndFrame;
            step = step.Refit(m =>
            {
                m.startupFrames = start;
                m.activeFrames = attackFrames - start;
            });
            step.move.windows.RemoveAll(w => w.type == MoveWindowType.Hit);
            step.move.windows.Add(MoveWindow.FromFrames(step.move, MoveWindowType.Hit, start, end));
            step.hit = new AttackHitConfig(damage, new Vector3(0f, 1f, 1f), Vector3.one);
            return step;
        }

        /// <summary>Removes the Hit window and the damage.</summary>
        public static AttackStepConfig WithNoHit(this AttackStepConfig step)
        {
            step = step.Clone();
            step.move.windows.RemoveAll(w => w.type == MoveWindowType.Hit);
            step.hit = new AttackHitConfig(0, Vector3.zero, Vector3.zero);
            return step;
        }

        /// <summary>Replaces the Cancel windows. Pass no windows to remove them.</summary>
        public static AttackStepConfig WithCancel(this AttackStepConfig step, params (int start, int end)[] windows)
        {
            step = step.Clone();
            step.move.windows.RemoveAll(w => w.type == MoveWindowType.Cancel);
            foreach (var (start, end) in windows)
            {
                step.move.windows.Add(MoveWindow.FromFrames(step.move, MoveWindowType.Cancel, start, end));
            }

            return step;
        }

        /// <summary>Sets the recovery length and keeps a whole-move Cancel window covering the move.</summary>
        public static AttackStepConfig WithRecovery(this AttackStepConfig step, int frames)
        {
            return step.Refit(m => m.recoveryFrames = frames);
        }

        /// <summary>Sets the length of the attack state (startup plus active) by changing the startup.</summary>
        public static AttackStepConfig WithAttackFrames(this AttackStepConfig step, int frames)
        {
            return step.Refit(m => m.startupFrames = frames - m.activeFrames);
        }

        // Changes the phase lengths but keeps every window and the lunge on the frames they had, as these tests
        // were written against absolute frames. A Cancel window that ended with the move still ends with it.
        private static AttackStepConfig Refit(this AttackStepConfig step, System.Action<MoveData> change)
        {
            step = step.Clone();
            int oldTotal = step.move.TotalFrames;
            var frames = new System.Collections.Generic.List<MoveWindowFrames>();
            foreach (MoveWindow window in step.move.windows)
            {
                frames.Add(MoveTimeline.WindowFrames(step.move, window));
            }

            int lungeFrames = step.LungeFrames;
            int turnFrame = step.EndTurnFromFrame;
            change(step.move);
            for (int i = 0; i < frames.Count; i++)
            {
                MoveWindowFrames f = frames[i];
                int end = f.type == MoveWindowType.Cancel && f.endFrame == oldTotal ? step.move.TotalFrames : f.endFrame;
                step.move.windows[i] = MoveWindow.FromFrames(step.move, f.type, f.startFrame, end);
            }

            step.lungeEnd = MovePoint.AtFrame(step.move, lungeFrames, true);
            step.endTurnFrom = MovePoint.AtFrame(step.move, turnFrame, false);
            return step;
        }
    }
}
