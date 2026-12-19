using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>Wind-up progress that drives the attack telegraph (Assassin example: wind-up 0.35 s).</summary>
    public sealed class EnemyAttackTimelineWindUpProgressTests
    {
        private const float WindUp = 0.35f;
        private const float Tolerance = 1e-3f;

        private EnemyAttackTimeline _timeline;

        [SetUp]
        public void SetUp() => _timeline = new EnemyAttackTimeline(TestSwings.AssassinExample());

        [Test]
        public void IsZeroBeforeASwing()
        {
            Assert.AreEqual(0f, _timeline.WindUpProgress);
        }

        [Test]
        public void RisesLinearlyThroughTheWindUp()
        {
            _timeline.TryBegin();
            _timeline.Tick(WindUp * 0.5f);
            Assert.AreEqual(EnemyAttackPhase.WindUp, _timeline.Phase);
            Assert.AreEqual(0.5f, _timeline.WindUpProgress, Tolerance);
        }

        [Test]
        public void IsOneDuringActiveAndRecovery()
        {
            _timeline.TryBegin();
            _timeline.Tick(WindUp + 0.01f);
            Assert.AreEqual(EnemyAttackPhase.Active, _timeline.Phase);
            Assert.AreEqual(1f, _timeline.WindUpProgress);

            for (int i = 0; i < 100 && _timeline.Phase != EnemyAttackPhase.Recovery; i++)
            {
                _timeline.Tick(0.01f);
            }

            Assert.AreEqual(1f, _timeline.WindUpProgress);
        }

        [Test]
        public void IsZeroAgainAfterACancel()
        {
            _timeline.TryBegin();
            _timeline.Tick(WindUp * 0.5f);
            _timeline.Cancel();
            Assert.AreEqual(0f, _timeline.WindUpProgress);
        }
    }
}
