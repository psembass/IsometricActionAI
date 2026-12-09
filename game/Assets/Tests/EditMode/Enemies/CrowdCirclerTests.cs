using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    public sealed class CrowdCirclerTests
    {
        private const float Ring = 2.5f;

        private static CrowdCircler Make(EnemyCrowdSettings s, ScriptedRolls rolls, float signRoll = 0.9f, float legRoll = 0f)
        {
            var c = new CrowdCircler(s, rolls.Source);
            rolls.Push(signRoll, legRoll);
            c.Reset();
            return c;
        }

        [Test]
        public void ResetStartsAStrafeInARandomDirectionForARandomLeg()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSecondsMin\":1,\"strafeSecondsMax\":3}");
            var rolls = new ScriptedRolls();

            CrowdCircler c = Make(s, rolls, signRoll: 0.2f, legRoll: 0.5f);

            Assert.AreEqual(CrowdMode.Strafe, c.Mode);
            Assert.AreEqual(-1, c.StrafeSign);
            Assert.AreEqual(2f, c.ModeSecondsLeft, 1e-5f);
            Assert.AreEqual(1, Make(s, rolls, signRoll: 0.7f).StrafeSign);
        }

        [Test]
        public void StrafeKeepsGoingUntilItsLegEnds()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);
            int callsAfterReset = rolls.Calls;

            c.Tick(0.5f, Ring, Ring, false);

            Assert.AreEqual(CrowdMode.Strafe, c.Mode);
            Assert.AreEqual(callsAfterReset, rolls.Calls, "no decision is rolled mid-leg");
        }

        [Test]
        public void FeintStepsInThenBackOutThenCarriesOn()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1,\"feintChance\":0.5,\"feintInSeconds\":0.2,\"feintOutSeconds\":0.3}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);

            rolls.Push(0.1f);
            c.Tick(1.1f, Ring, Ring, false);
            Assert.AreEqual(CrowdMode.FeintIn, c.Mode);
            Assert.AreEqual(0.2f, c.ModeSecondsLeft, 1e-5f);

            int calls = rolls.Calls;
            c.Tick(0.25f, Ring, Ring, false);
            Assert.AreEqual(CrowdMode.FeintOut, c.Mode);
            Assert.AreEqual(calls, rolls.Calls, "the way back out is not rolled");

            c.Tick(0.35f, Ring, Ring, false);
            Assert.AreEqual(CrowdMode.Strafe, c.Mode, "with every roll failing, the next leg is a strafe");
        }

        [Test]
        public void TauntStartsOnceItsCooldownIsOverAndIsReportedForOneTick()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1,\"feintChance\":0,\"tauntChance\":1,\"tauntCooldown\":0.5,\"tauntSeconds\":2}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);

            c.Tick(1.1f, Ring, Ring, false);

            Assert.AreEqual(CrowdMode.Taunt, c.Mode);
            Assert.IsTrue(c.TauntStarted);
            Assert.AreEqual(2f, c.ModeSecondsLeft, 1e-5f);

            c.Tick(0.1f, Ring, Ring, false);
            Assert.IsFalse(c.TauntStarted);
            Assert.AreEqual(CrowdMode.Taunt, c.Mode);
        }

        [Test]
        public void NoTauntWhileItsCooldownRuns()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1,\"feintChance\":0,\"tauntChance\":1,\"tauntCooldown\":10}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);

            c.Tick(1.1f, Ring, Ring, false);

            Assert.AreNotEqual(CrowdMode.Taunt, c.Mode);
            Assert.IsFalse(c.TauntStarted);
        }

        [Test]
        public void PauseLastsARandomTimeBetweenItsBounds()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1,\"feintChance\":0,\"tauntChance\":0,\"tauntCooldown\":0,\"pauseChance\":0.5,\"pauseSecondsMin\":0.4,\"pauseSecondsMax\":0.8}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);

            // feint roll, taunt roll, pause roll (succeeds), pause length roll.
            rolls.Push(0.9f, 0.9f, 0.1f, 0.5f);
            c.Tick(1.1f, Ring, Ring, false);

            Assert.AreEqual(CrowdMode.Pause, c.Mode);
            Assert.AreEqual(0.6f, c.ModeSecondsLeft, 1e-5f);
        }

        [Test]
        public void NewStrafeLegFlipsDirectionOnASuccessfulRoll()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1,\"feintChance\":0,\"tauntChance\":0,\"tauntCooldown\":0,\"pauseChance\":0,\"flipChance\":0.5}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);
            Assert.AreEqual(1, c.StrafeSign);

            // feint, taunt, pause, flip (succeeds), length.
            rolls.Push(0.9f, 0.9f, 0.9f, 0.1f, 0f);
            c.Tick(1.1f, Ring, Ring, false);

            Assert.AreEqual(CrowdMode.Strafe, c.Mode);
            Assert.AreEqual(-1, c.StrafeSign);
        }

        [Test]
        public void StepsBackWhenThePlayerComesTooCloseAndTheRollSucceeds()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"stepBackInset\":0.5,\"stepBackChance\":0.5,\"stepBackSeconds\":0.4}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);

            rolls.Push(0.1f);
            c.Tick(0.016f, Ring - 0.6f, Ring, false);

            Assert.AreEqual(CrowdMode.StepBack, c.Mode);
            Assert.AreEqual(0.4f, c.ModeSecondsLeft, 1e-5f);
        }

        [Test]
        public void NoStepBackWhileThePlayerStaysOutsideTheInset()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"stepBackInset\":0.5,\"stepBackChance\":1}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);

            c.Tick(0.016f, Ring - 0.4f, Ring, false);

            Assert.AreEqual(CrowdMode.Strafe, c.Mode);
        }

        [Test]
        public void AFailedStepBackRollWaitsForItsCooldownBeforeRollingAgain()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":5,\"strafeSecondsMax\":5,\"stepBackInset\":0.5,\"stepBackChance\":0.5,\"stepBackCooldown\":1}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);
            int calls = rolls.Calls;

            c.Tick(0.1f, 0.5f, Ring, false);
            Assert.AreEqual(calls + 1, rolls.Calls, "one roll for the step back");
            Assert.AreEqual(CrowdMode.Strafe, c.Mode);

            c.Tick(0.5f, 0.5f, Ring, false);
            Assert.AreEqual(calls + 1, rolls.Calls, "no new roll during the cooldown");

            rolls.Push(0f);
            c.Tick(0.6f, 0.5f, Ring, false);
            Assert.AreEqual(CrowdMode.StepBack, c.Mode, "the cooldown is over, so it rolls again");
        }

        [Test]
        public void ABlockedStrafeReversesButNotAgainWithinTheShortestLeg()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSecondsMin\":0.8,\"strafeSecondsMax\":5}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls, legRoll: 1f);
            Assert.AreEqual(1, c.StrafeSign);

            c.Tick(0.1f, Ring, Ring, true);
            Assert.AreEqual(-1, c.StrafeSign);

            c.Tick(0.5f, Ring, Ring, true);
            Assert.AreEqual(-1, c.StrafeSign, "still within the flip cooldown");

            c.Tick(0.4f, Ring, Ring, true);
            Assert.AreEqual(1, c.StrafeSign);
        }

        [Test]
        public void AFeintIsNotInterruptedByAStepBack()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1,\"feintChance\":1,\"feintInSeconds\":0.5,\"stepBackChance\":1}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls);
            c.Tick(1.1f, Ring, Ring, false);
            Assert.AreEqual(CrowdMode.FeintIn, c.Mode);

            c.Tick(0.1f, 0.2f, Ring, false);

            Assert.AreEqual(CrowdMode.FeintIn, c.Mode);
        }
    

        [Test]
        public void APreferredDirectionTurnsAStrafeGoingTheOtherWay()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSecondsMin\":0.8,\"strafeSecondsMax\":5}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls, legRoll: 1f);
            Assert.AreEqual(1, c.StrafeSign);

            c.PreferredSign = -1;
            c.Tick(0.1f, Ring, Ring, false);
            Assert.AreEqual(-1, c.StrafeSign);
        }

        [Test]
        public void ABlockedStrafeStillReversesAgainstThePreferredDirection()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings("{\"strafeSecondsMin\":0.8,\"strafeSecondsMax\":5}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls, legRoll: 1f);
            c.PreferredSign = 1;

            c.Tick(0.1f, Ring, Ring, true);

            Assert.AreEqual(-1, c.StrafeSign, "a neighbour in the way wins over the preference");
        }

        [Test]
        public void NewLegsTakeThePreferredDirectionWithoutAFlipRoll()
        {
            EnemyCrowdSettings s = CrowdTestSupport.Settings(
                "{\"strafeSecondsMin\":1,\"strafeSecondsMax\":1,\"feintChance\":0,\"tauntChance\":0,\"tauntCooldown\":0,\"pauseChance\":0,\"flipChance\":1}");
            var rolls = new ScriptedRolls();
            CrowdCircler c = Make(s, rolls, signRoll: 0.1f);
            Assert.AreEqual(-1, c.StrafeSign);
            c.PreferredSign = -1;

            // feint, taunt, pause, then the length: no flip roll.
            rolls.Push(0.9f, 0.9f, 0.9f, 0f);
            c.Tick(1.1f, Ring, Ring, false);

            Assert.AreEqual(-1, c.StrafeSign);
            Assert.AreEqual(0, rolls.Left, "exactly four rolls were used");
        }
    }
}
