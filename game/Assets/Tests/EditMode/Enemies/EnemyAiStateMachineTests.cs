using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the enemy-ai transition requirements, using the Orc Assassin example values.</summary>
    public sealed class EnemyAiStateMachineTests
    {
        private EnemyAiStateMachine _machine;

        [SetUp]
        public void SetUp()
        {
            _machine = new EnemyAiStateMachine(new EnemyAiSettings(4.5f, 40f, 540f, 8f, 12f, 1.6f, 0.3f));
        }

        private void GoTo(EnemyAiState state)
        {
            switch (state)
            {
                case EnemyAiState.Chase:
                    _machine.Evaluate(true, 7f);
                    break;
                case EnemyAiState.Attack:
                    _machine.Evaluate(true, 1f);
                    break;
                case EnemyAiState.Dead:
                    _machine.Kill();
                    break;
            }

            Assert.AreEqual(state, _machine.State);
        }

        [Test]
        public void StartsIdle() => Assert.AreEqual(EnemyAiState.Idle, _machine.State);

        // ---- Stunned ----

        [TestCase(EnemyAiState.Idle)]
        [TestCase(EnemyAiState.Chase)]
        [TestCase(EnemyAiState.Attack)]
        public void StunWorksFromEveryLiveState(EnemyAiState from)
        {
            GoTo(from);

            _machine.Stun();

            Assert.AreEqual(EnemyAiState.Stunned, _machine.State);
        }

        [Test]
        public void StunRaisesOneChangeAndASecondStunNone()
        {
            GoTo(EnemyAiState.Chase);
            var changes = new System.Collections.Generic.List<(EnemyAiState, EnemyAiState)>();
            _machine.StateChanged += (o, n) => changes.Add((o, n));

            _machine.Stun();
            _machine.Stun();

            CollectionAssert.AreEqual(new[] { (EnemyAiState.Chase, EnemyAiState.Stunned) }, changes);
        }

        [Test]
        public void EvaluateHoldsWhileStunnedWhateverTheDistance()
        {
            GoTo(EnemyAiState.Attack);
            _machine.Stun();

            Assert.AreEqual(EnemyAiState.Stunned, _machine.Evaluate(true, 3f));
            Assert.AreEqual(EnemyAiState.Stunned, _machine.Evaluate(true, 1f, true));
            Assert.AreEqual(EnemyAiState.Stunned, _machine.Evaluate(false, 0f));
        }

        [TestCase(1.0f, EnemyAiState.Attack)]
        [TestCase(1.6f, EnemyAiState.Attack)]
        [TestCase(5.0f, EnemyAiState.Chase)]
        [TestCase(12.0f, EnemyAiState.Chase)]
        [TestCase(12.1f, EnemyAiState.Idle)]
        public void EndStunAppliesTheRulesFromTheCurrentDistance(float distance, EnemyAiState expected)
        {
            GoTo(EnemyAiState.Attack);
            _machine.Stun();

            _machine.EndStun(true, distance);

            Assert.AreEqual(expected, _machine.State);
        }

        [Test]
        public void EndStunWithALostTargetGoesIdle()
        {
            GoTo(EnemyAiState.Attack);
            _machine.Stun();

            _machine.EndStun(false, 1f);

            Assert.AreEqual(EnemyAiState.Idle, _machine.State);
        }

        [Test]
        public void EndStunDoesNothingWhenNotStunned()
        {
            GoTo(EnemyAiState.Chase);

            _machine.EndStun(true, 1f);

            Assert.AreEqual(EnemyAiState.Chase, _machine.State);
        }

        [Test]
        public void KillFromStunnedEntersDeadAndStunCannotLeaveDead()
        {
            GoTo(EnemyAiState.Attack);
            _machine.Stun();

            _machine.Kill();
            Assert.AreEqual(EnemyAiState.Dead, _machine.State);

            _machine.Stun();
            _machine.EndStun(true, 1f);
            Assert.AreEqual(EnemyAiState.Dead, _machine.State);
        }

        [Test]
        public void IdleStaysIdleJustOutsideAggroRadius()
        {
            Assert.AreEqual(EnemyAiState.Idle, _machine.Evaluate(true, 8.1f));
        }

        [Test]
        public void IdleSwitchesToChaseAtExactlyAggroRadius()
        {
            Assert.AreEqual(EnemyAiState.Chase, _machine.Evaluate(true, 8.0f));
        }

        [Test]
        public void IdleGoesStraightToAttackInsideAttackRange()
        {
            var changes = new System.Collections.Generic.List<EnemyAiState>();
            _machine.StateChanged += (_, n) => changes.Add(n);

            Assert.AreEqual(EnemyAiState.Attack, _machine.Evaluate(true, 1.0f));
            CollectionAssert.AreEqual(new[] { EnemyAiState.Attack }, changes);
        }

        [Test]
        public void IdleWithoutTargetStaysIdle()
        {
            Assert.AreEqual(EnemyAiState.Idle, _machine.Evaluate(false, 1f));
        }

        [Test]
        public void ChaseSwitchesToAttackAtAttackRange()
        {
            GoTo(EnemyAiState.Chase);
            Assert.AreEqual(EnemyAiState.Chase, _machine.Evaluate(true, 1.7f));
            Assert.AreEqual(EnemyAiState.Attack, _machine.Evaluate(true, 1.6f));
        }

        [Test]
        public void AttackStaysInsideExitMarginAndReturnsToChaseBeyondIt()
        {
            GoTo(EnemyAiState.Attack);
            Assert.AreEqual(EnemyAiState.Attack, _machine.Evaluate(true, 1.8f));
            Assert.AreEqual(EnemyAiState.Chase, _machine.Evaluate(true, 2.0f));
        }

        [TestCase(EnemyAiState.Chase)]
        [TestCase(EnemyAiState.Attack)]
        public void LosesInterestBeyondLoseRadiusButNotBetweenRadii(EnemyAiState from)
        {
            GoTo(from);
            // Between the radii: Chase keeps chasing; Attack (far beyond its exit margin) resumes the chase.
            Assert.AreEqual(EnemyAiState.Chase, _machine.Evaluate(true, 10f));
            Assert.AreEqual(EnemyAiState.Idle, _machine.Evaluate(true, 12.1f));
        }

        [TestCase(EnemyAiState.Chase)]
        [TestCase(EnemyAiState.Attack)]
        public void LosingTheTargetSwitchesToIdle(EnemyAiState from)
        {
            GoTo(from);
            Assert.AreEqual(EnemyAiState.Idle, _machine.Evaluate(false, 0f));
        }

        [TestCase(EnemyAiState.Idle)]
        [TestCase(EnemyAiState.Chase)]
        [TestCase(EnemyAiState.Attack)]
        public void KillGivesDeadFromEveryState(EnemyAiState from)
        {
            if (from != EnemyAiState.Idle)
            {
                GoTo(from);
            }

            _machine.Kill();

            Assert.AreEqual(EnemyAiState.Dead, _machine.State);
        }

        [Test]
        public void DeadIgnoresEveryLaterEvaluate()
        {
            _machine.Kill();

            Assert.AreEqual(EnemyAiState.Dead, _machine.Evaluate(true, 1f));
            Assert.AreEqual(EnemyAiState.Dead, _machine.Evaluate(true, 7f));
            Assert.AreEqual(EnemyAiState.Dead, _machine.Evaluate(false, 50f));
        }

        [Test]
        public void StateChangedIsRaisedOncePerRealChange()
        {
            int count = 0;
            EnemyAiState oldState = default;
            EnemyAiState newState = default;
            _machine.StateChanged += (o, n) =>
            {
                count++;
                oldState = o;
                newState = n;
            };

            _machine.Evaluate(true, 7f);
            _machine.Evaluate(true, 6f);
            _machine.Evaluate(true, 5f);

            Assert.AreEqual(1, count);
            Assert.AreEqual(EnemyAiState.Idle, oldState);
            Assert.AreEqual(EnemyAiState.Chase, newState);

            _machine.Kill();
            _machine.Kill();

            Assert.AreEqual(2, count);
        }

        // --- enemy-attack: a running swing is committed ---

        [Test]
        public void SwingBlocksAttackToChase()
        {
            GoTo(EnemyAiState.Attack);

            Assert.AreEqual(EnemyAiState.Attack, _machine.Evaluate(true, 2.0f, swinging: true));
        }

        [Test]
        public void SwingBlocksAttackToIdleByDistance()
        {
            GoTo(EnemyAiState.Attack);

            Assert.AreEqual(EnemyAiState.Attack, _machine.Evaluate(true, 13f, swinging: true));
        }

        [Test]
        public void SwingDoesNotBlockIdleWithNoTarget()
        {
            GoTo(EnemyAiState.Attack);

            Assert.AreEqual(EnemyAiState.Idle, _machine.Evaluate(false, 0f, swinging: true));
        }

        [Test]
        public void ChaseResumesInFirstEvaluateAfterSwingEnds()
        {
            GoTo(EnemyAiState.Attack);
            _machine.Evaluate(true, 2.0f, swinging: true);

            Assert.AreEqual(EnemyAiState.Chase, _machine.Evaluate(true, 2.0f, swinging: false));
        }

        [Test]
        public void SwingFlagDoesNotChangeOtherStates()
        {
            Assert.AreEqual(EnemyAiState.Chase, _machine.Evaluate(true, 7f, swinging: true));
            Assert.AreEqual(EnemyAiState.Idle, _machine.Evaluate(true, 13f, swinging: true));
        }

        [Test]
        public void TwoArgumentEvaluateMatchesNotSwinging()
        {
            var other = new EnemyAiStateMachine(new EnemyAiSettings(4.5f, 40f, 540f, 8f, 12f, 1.6f, 0.3f));
            float[] distances = { 9f, 7f, 1f, 1.8f, 2.0f, 1f, 13f, 0.5f };
            foreach (float d in distances)
            {
                Assert.AreEqual(other.Evaluate(true, d, false), _machine.Evaluate(true, d), $"distance {d}");
            }
        }
    }
}
