using Game.Combat;
using Game.Combat.Moves;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode coverage for the guard and parry rules: block arc, parry window, mash lockout, chip damage,
    /// counter window and counter damage, and the Health interceptor hook the guard plugs into.
    /// </summary>
    public sealed class GuardStateMachineTests
    {
        private const float Frame = 1f / FrameTime.Fps;

        // Parry 9 frames, mash lockout 30, counter 45, arc 150, chip 0.2, counter x1.5.
        // Grace 30 frames, hold-off 60 frames within 8 m.
        private static GuardSettings Settings(float chip = 0.2f, float arc = 150f) => new GuardSettings(
            9 * Frame, 30 * Frame, 45 * Frame, arc, chip, 1.5f, 1.2f, 10 * Frame, 4 * Frame, 4 * Frame,
            30 * Frame, 60 * Frame, 8f);

        private GuardStateMachine _guard;

        [SetUp]
        public void SetUp()
        {
            _guard = new GuardStateMachine(Settings());
        }

        private void Tick(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _guard.Tick(Frame);
            }
        }

        [Test]
        public void NotGuardingLetsEveryHitThrough()
        {
            _guard.Press();
            Assert.AreEqual(GuardOutcome.Unguarded, _guard.Resolve(0f));
        }

        [Test]
        public void PressThenHitWithinParryWindowParries()
        {
            _guard.Press();
            _guard.Start();
            Tick(8);
            Assert.IsTrue(_guard.IsParryWindowOpen);
            Assert.AreEqual(GuardOutcome.Parried, _guard.Resolve(0f));
        }

        [Test]
        public void HitAfterParryWindowIsBlocked()
        {
            _guard.Press();
            _guard.Start();
            Tick(10);
            Assert.IsFalse(_guard.IsParryWindowOpen);
            Assert.AreEqual(GuardOutcome.Blocked, _guard.Resolve(0f));
        }

        [Test]
        public void HitFromOutsideTheArcLandsEvenInTheParryWindow()
        {
            _guard.Press();
            _guard.Start();
            Assert.AreEqual(GuardOutcome.Unguarded, _guard.Resolve(76f));
            Assert.AreEqual(GuardOutcome.Unguarded, _guard.Resolve(180f));
            Assert.AreEqual(GuardOutcome.Parried, _guard.Resolve(-74f));
        }

        [Test]
        public void ArcEdgeIsGuarded()
        {
            _guard.Press();
            _guard.Start();
            Tick(20);
            Assert.AreEqual(GuardOutcome.Blocked, _guard.Resolve(75f));
        }

        [Test]
        public void PressWithinMashLockoutDoesNotArmTheParry()
        {
            _guard.Press();
            _guard.Start();
            Tick(20);
            _guard.Press();
            Assert.IsFalse(_guard.IsParryWindowOpen);
            Assert.AreEqual(GuardOutcome.Blocked, _guard.Resolve(0f));
        }

        [Test]
        public void MashingKeepsTheParryLockedOut()
        {
            _guard.Press();
            _guard.Start();
            for (int i = 0; i < 5; i++)
            {
                Tick(20);
                _guard.Press();
            }

            Assert.IsFalse(_guard.IsParryWindowOpen);
        }

        [Test]
        public void PressAfterMashLockoutArmsTheParryAgain()
        {
            _guard.Press();
            _guard.Start();
            Tick(31);
            _guard.Press();
            Assert.IsTrue(_guard.IsParryWindowOpen);
        }

        [Test]
        public void GuardRaisedLateStillParriesWithinWindowOfThePress()
        {
            _guard.Press();
            Tick(5);
            _guard.Start();
            Assert.AreEqual(GuardOutcome.Parried, _guard.Resolve(0f));
        }

        [Test]
        public void GuardRaisedAfterTheWindowOnlyBlocks()
        {
            _guard.Press();
            Tick(12);
            _guard.Start();
            Assert.AreEqual(GuardOutcome.Blocked, _guard.Resolve(0f));
        }

        [Test]
        public void ParryWindowStaysOpenForASecondHit()
        {
            _guard.Press();
            _guard.Start();
            Assert.AreEqual(GuardOutcome.Parried, _guard.Resolve(0f));
            Tick(2);
            Assert.AreEqual(GuardOutcome.Parried, _guard.Resolve(10f));
        }

        [Test]
        public void StartAndEndReportChanges()
        {
            Assert.IsTrue(_guard.Start());
            Assert.IsFalse(_guard.Start());
            Assert.IsTrue(_guard.End());
            Assert.IsFalse(_guard.End());
        }

        [Test]
        public void StopRefusesLaterStartsAndPresses()
        {
            _guard.Press();
            _guard.Start();
            _guard.Resolve(0f);
            _guard.Stop();
            Assert.IsFalse(_guard.IsGuarding);
            Assert.IsFalse(_guard.IsCounterWindowOpen);
            Assert.IsFalse(_guard.Start());
            _guard.Press();
            Assert.AreEqual(GuardOutcome.Unguarded, _guard.Resolve(0f));
        }

        [Test]
        public void NonPositiveDeltaPausesTheWindows()
        {
            _guard.Press();
            _guard.Start();
            Tick(8);
            _guard.Tick(0f);
            _guard.Tick(-1f);
            _guard.Tick(float.NaN);
            Assert.IsTrue(_guard.IsParryWindowOpen);
        }

        [Test]
        public void BlockKeepsChipDamageWithoutStunOrHitstop()
        {
            var info = new DamageInfo(20, null, Team.Enemy, 0.5f, 6);
            DamageInfo blocked = _guard.GuardedDamage(info, GuardOutcome.Blocked);
            Assert.AreEqual(4, blocked.Amount);
            Assert.AreEqual(0f, blocked.StunSeconds);
            Assert.AreEqual(0, blocked.HitstopFrames);
            Assert.IsTrue(blocked.Guarded);
            Assert.AreEqual(Team.Enemy, blocked.SourceTeam);
        }

        [Test]
        public void ParryLeavesNoDamage()
        {
            var info = new DamageInfo(20, null, Team.Enemy, 0.5f, 6);
            Assert.AreEqual(0, _guard.GuardedDamage(info, GuardOutcome.Parried).Amount);
        }

        [Test]
        public void UnguardedHitIsUnchanged()
        {
            var info = new DamageInfo(20, null, Team.Enemy, 0.5f, 6);
            DamageInfo result = _guard.GuardedDamage(info, GuardOutcome.Unguarded);
            Assert.AreEqual(20, result.Amount);
            Assert.AreEqual(0.5f, result.StunSeconds);
            Assert.AreEqual(6, result.HitstopFrames);
            Assert.IsFalse(result.Guarded);
        }

        [TestCase(20, 4)]
        [TestCase(7, 1)]
        [TestCase(1, 1)]
        [TestCase(0, 0)]
        public void ChipDamageRoundsDownButKeepsAtLeastOne(int amount, int expected)
        {
            Assert.AreEqual(expected, _guard.ChipDamage(amount));
        }

        [Test]
        public void ZeroChipFractionBlocksEverything()
        {
            var guard = new GuardStateMachine(Settings(chip: 0f));
            Assert.AreEqual(0, guard.ChipDamage(50));
        }

        [Test]
        public void FullChipFractionLetsEverythingThrough()
        {
            var guard = new GuardStateMachine(Settings(chip: 1f));
            Assert.AreEqual(50, guard.ChipDamage(50));
        }

        [Test]
        public void ParryOpensCounterWindowAndBlockDoesNot()
        {
            _guard.Press();
            _guard.Start();
            Tick(20);
            _guard.Resolve(0f);
            Assert.IsFalse(_guard.IsCounterWindowOpen);

            Tick(20);
            _guard.Press();
            _guard.Resolve(0f);
            Assert.IsTrue(_guard.IsCounterWindowOpen);
        }

        [Test]
        public void CounterWindowRunsOut()
        {
            _guard.Press();
            _guard.Start();
            _guard.Resolve(0f);
            Tick(44);
            Assert.IsTrue(_guard.IsCounterWindowOpen);
            Tick(2);
            Assert.IsFalse(_guard.IsCounterWindowOpen);
        }

        [Test]
        public void CounterWindowSurvivesLoweringTheGuard()
        {
            _guard.Press();
            _guard.Start();
            _guard.Resolve(0f);
            _guard.End();
            Assert.IsTrue(_guard.IsCounterWindowOpen);
        }

        [Test]
        public void AttackInCounterWindowIsCounterAndDealsMore()
        {
            _guard.Press();
            _guard.Start();
            _guard.Resolve(0f);
            _guard.NotifyAttackStarted(7);
            Assert.IsFalse(_guard.IsCounterWindowOpen);
            Assert.IsTrue(_guard.IsCounterSwing(7));
            Assert.AreEqual(15, _guard.DamageFor(7, 10));
            Assert.AreEqual(38, _guard.DamageFor(7, 25), "37.5 rounds away from zero");
        }

        [Test]
        public void OnlyTheFirstAttackIsTheCounter()
        {
            _guard.Press();
            _guard.Start();
            _guard.Resolve(0f);
            _guard.NotifyAttackStarted(7);
            _guard.NotifyAttackStarted(8);
            Assert.AreEqual(10, _guard.DamageFor(8, 10));
            Assert.AreEqual(15, _guard.DamageFor(7, 10));
        }

        [Test]
        public void AttackAfterCounterWindowDealsNormalDamage()
        {
            _guard.Press();
            _guard.Start();
            _guard.Resolve(0f);
            Tick(46);
            _guard.NotifyAttackStarted(3);
            Assert.IsFalse(_guard.IsCounterSwing(3));
            Assert.AreEqual(10, _guard.DamageFor(3, 10));
        }

        [Test]
        public void NewParryClearsTheOldCounterSwing()
        {
            _guard.Press();
            _guard.Start();
            _guard.Resolve(0f);
            _guard.NotifyAttackStarted(1);
            _guard.Resolve(0f);
            Assert.IsFalse(_guard.IsCounterSwing(1));
        }

        [Test]
        public void AngleOffFacingIgnoresHeightAndSide()
        {
            Assert.AreEqual(0f, GuardStateMachine.AngleOffFacing(Vector3.forward, new Vector3(0f, 5f, 2f)), 1e-3f);
            Assert.AreEqual(90f, GuardStateMachine.AngleOffFacing(Vector3.forward, Vector3.left), 1e-3f);
            Assert.AreEqual(90f, GuardStateMachine.AngleOffFacing(Vector3.forward, Vector3.right), 1e-3f);
            Assert.AreEqual(180f, GuardStateMachine.AngleOffFacing(Vector3.forward, Vector3.back), 1e-3f);
            Assert.AreEqual(45f, GuardStateMachine.AngleOffFacing(Vector3.forward, new Vector3(1f, 0f, 1f)), 1e-3f);
        }

        [Test]
        public void AttackerOnTopCountsAsFront()
        {
            Assert.AreEqual(0f, GuardStateMachine.AngleOffFacing(Vector3.forward, Vector3.up));
        }

        [Test]
        public void SanitizeFixesBadValues()
        {
            var bad = new GuardSettings(-1f, float.NaN, 0.5f, 400f, 2f, 1.5f, 1f, 0.1f, 0.1f, 0.1f);
            GuardSettings fixedSettings = bad.Sanitize(out string error);
            Assert.IsNotNull(error);
            Assert.AreEqual(0f, fixedSettings.ParryWindowSeconds);
            Assert.AreEqual(0f, fixedSettings.MashLockoutSeconds);
            Assert.AreEqual(360f, fixedSettings.BlockArcDegrees);
            Assert.AreEqual(1f, fixedSettings.ChipDamageFraction);
            Assert.AreEqual(0.5f, fixedSettings.CounterWindowSeconds);
        }

        [Test]
        public void SanitizeKeepsValidSettings()
        {
            GuardSettings settings = Settings();
            Assert.AreSame(settings, settings.Sanitize(out string error));
            Assert.IsNull(error);
        }

        [Test]
        public void ZeroParryWindowOnlyParriesOnThePressFrame()
        {
            var guard = new GuardStateMachine(new GuardSettings(0f, 0f, 0f, 150f, 0f, 1f, 0f, 0f, 0f, 0f));
            guard.Press();
            guard.Start();
            Assert.AreEqual(GuardOutcome.Parried, guard.Resolve(0f));
            guard.Tick(Frame);
            Assert.AreEqual(GuardOutcome.Blocked, guard.Resolve(0f));
        }

        private void Parry()
        {
            _guard.Press();
            _guard.Start();
            Assert.AreEqual(GuardOutcome.Parried, _guard.Resolve(0f));
        }

        [Test]
        public void ParryOpensGraceAndBlockDoesNot()
        {
            _guard.Press();
            _guard.Start();
            Tick(20);
            _guard.Resolve(0f);
            Assert.IsFalse(_guard.IsGraceOpen);
            Tick(20);
            Parry();
            Assert.IsTrue(_guard.IsGraceOpen);
        }

        [Test]
        public void HitFromBehindDuringGraceIsDeflected()
        {
            Parry();
            Tick(12);
            Assert.AreEqual(GuardOutcome.Deflected, _guard.Resolve(180f));
        }

        [Test]
        public void HitDuringGraceWithGuardDownIsDeflected()
        {
            Parry();
            _guard.End();
            Tick(5);
            Assert.AreEqual(GuardOutcome.Deflected, _guard.Resolve(0f));
        }

        [Test]
        public void FrontHitDuringGraceAfterParryWindowIsDeflectedNotChipped()
        {
            Parry();
            Tick(15);
            Assert.AreEqual(GuardOutcome.Deflected, _guard.Resolve(0f));
            var info = new DamageInfo(20, null, Team.Enemy, 0.5f, 6);
            DamageInfo result = _guard.GuardedDamage(info, GuardOutcome.Deflected);
            Assert.AreEqual(0, result.Amount);
            Assert.AreEqual(0f, result.StunSeconds);
            Assert.IsTrue(result.Guarded);
        }

        [Test]
        public void HitInParryWindowDuringGraceIsStillParried()
        {
            Parry();
            Tick(3);
            Assert.AreEqual(GuardOutcome.Parried, _guard.Resolve(0f));
        }

        [Test]
        public void GraceRunsOut()
        {
            Parry();
            Tick(29);
            Assert.AreEqual(GuardOutcome.Deflected, _guard.Resolve(180f));
            Tick(2);
            Assert.IsFalse(_guard.IsGraceOpen);
            Assert.AreEqual(GuardOutcome.Unguarded, _guard.Resolve(180f));
        }

        [Test]
        public void DeflectionDoesNotExtendTheGrace()
        {
            Parry();
            Tick(25);
            _guard.Resolve(180f);
            Tick(6);
            Assert.IsFalse(_guard.IsGraceOpen);
        }

        [Test]
        public void DeflectionOpensNoCounterWindow()
        {
            Parry();
            _guard.NotifyAttackStarted(1);
            _guard.Resolve(180f);
            Assert.IsFalse(_guard.IsCounterWindowOpen);
        }

        [Test]
        public void GraceIsPausedByNonPositiveDelta()
        {
            Parry();
            _guard.Tick(0f);
            _guard.Tick(-1f);
            Tick(29);
            Assert.IsTrue(_guard.IsGraceOpen);
        }

        [Test]
        public void StopClosesTheGrace()
        {
            Parry();
            _guard.Stop();
            Assert.IsFalse(_guard.IsGraceOpen);
            Assert.AreEqual(GuardOutcome.Unguarded, _guard.Resolve(0f));
        }

        [Test]
        public void ZeroGraceDeflectsNothing()
        {
            var guard = new GuardStateMachine(new GuardSettings(9 * Frame, 0f, 0f, 150f, 0.2f, 1f, 0f, 0f, 0f, 0f));
            guard.Press();
            guard.Start();
            guard.Resolve(0f);
            Assert.AreEqual(GuardOutcome.Unguarded, guard.Resolve(180f));
        }

        [Test]
        public void SanitizeFixesNegativeCrowdValues()
        {
            var bad = new GuardSettings(0.1f, 0.1f, 0.1f, 150f, 0.2f, 1f, 1f, 0.1f, 0.1f, 0.1f, -1f, float.NaN, -2f);
            GuardSettings fixedSettings = bad.Sanitize(out string error);
            Assert.IsNotNull(error);
            Assert.AreEqual(0f, fixedSettings.ParryGraceSeconds);
            Assert.AreEqual(0f, fixedSettings.HoldOffSeconds);
            Assert.AreEqual(0f, fixedSettings.HoldOffRadius);
        }

        private sealed class HalveInterceptor : IDamageInterceptor
        {
            public int Calls;

            public DamageInfo Intercept(in DamageInfo info)
            {
                Calls++;
                return new DamageInfo(info.Amount / 2, info.Source, info.SourceTeam, info.StunSeconds, info.HitstopFrames, true);
            }
        }

        [Test]
        public void HealthAppliesTheInterceptedDamage()
        {
            var health = new Health(100);
            var interceptor = new HalveInterceptor();
            health.Interceptor = interceptor;
            DamageResult? seen = null;
            health.Damaged += r => seen = r;

            health.TakeDamage(new DamageInfo(30));

            Assert.AreEqual(85, health.CurrentHp);
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual(15, seen.Value.Info.Amount);
            Assert.IsTrue(seen.Value.Info.Guarded);
        }

        [Test]
        public void HealthIgnoresHitInterceptedToZero()
        {
            var health = new Health(100);
            health.Interceptor = new HalveInterceptor();
            int damaged = 0;
            health.Damaged += _ => damaged++;

            health.TakeDamage(new DamageInfo(1));

            Assert.AreEqual(100, health.CurrentHp);
            Assert.AreEqual(0, damaged);
        }

        [Test]
        public void InvulnerableOrDeadHealthNeverAsksTheInterceptor()
        {
            var health = new Health(10);
            var interceptor = new HalveInterceptor();
            health.Interceptor = interceptor;
            health.IsInvulnerable = true;
            health.TakeDamage(new DamageInfo(4));
            health.IsInvulnerable = false;
            health.Interceptor = null;
            health.TakeDamage(new DamageInfo(10));
            health.Interceptor = interceptor;
            health.TakeDamage(new DamageInfo(4));
            Assert.AreEqual(0, interceptor.Calls);
        }
    }
}
