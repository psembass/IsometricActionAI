using System.Collections.Generic;
using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>
    /// EditMode coverage for "An enemy in Attack swings in four timed phases", the cancel rules and the swing ids,
    /// using the Orc Assassin example values (wind-up 21 frames = 0.35 s, active 6 = 0.10 s, recovery 24 = 0.40 s,
    /// cooldown 36 = 0.60 s).
    /// </summary>
    public sealed class EnemyAttackTimelineTests
    {
        private const float WindUp = 0.35f;
        private const float Active = 0.10f;
        private const float Recovery = 0.40f;
        private const float Cooldown = 0.60f;
        private const float Tolerance = 1e-4f;

        // 21 + 6 + 24 frames and a 36-frame cooldown are the 0.35, 0.10, 0.40 and 0.60 s above.
        private static EnemyAttackSettings Settings() => TestSwings.AssassinExample();

        private EnemyAttackTimeline _timeline;
        private List<string> _events;

        [SetUp]
        public void SetUp()
        {
            _timeline = new EnemyAttackTimeline(Settings());
            _events = new List<string>();
            _timeline.SwingStarted += () => _events.Add("Started");
            _timeline.HitWindowOpened += () => _events.Add("Opened");
            _timeline.HitWindowClosed += () => _events.Add("Closed");
            _timeline.SwingEnded += () => _events.Add("Ended");
            _timeline.SwingCancelled += () => _events.Add("Cancelled");
        }

        private void TickTo(EnemyAttackPhase phase, float step = 0.01f)
        {
            for (int i = 0; i < 1000 && _timeline.Phase != phase; i++)
            {
                _timeline.Tick(step);
            }

            Assert.AreEqual(phase, _timeline.Phase);
        }

        [TestCase(29, 5, 17, 36)]
        [TestCase(48, 11, 84, 72)]
        public void PhaseLengthsFollowTheSwingFrames(int windUp, int active, int recovery, int cooldown)
        {
            var settings = new EnemyAttackSettings(
                8, TestSwings.Swing(windUp, active, recovery), cooldown, TestSwings.Center, TestSwings.Size, 20f);
            var timeline = new EnemyAttackTimeline(settings);
            timeline.TryBegin();

            AssertPhaseAfterFrames(timeline, windUp - 1, EnemyAttackPhase.WindUp);
            AssertPhaseAfterFrames(timeline, 1, EnemyAttackPhase.Active);
            AssertPhaseAfterFrames(timeline, active - 1, EnemyAttackPhase.Active);
            AssertPhaseAfterFrames(timeline, 1, EnemyAttackPhase.Recovery);
            AssertPhaseAfterFrames(timeline, recovery - 1, EnemyAttackPhase.Recovery);
            AssertPhaseAfterFrames(timeline, 1, EnemyAttackPhase.Cooldown);
            AssertPhaseAfterFrames(timeline, cooldown - 1, EnemyAttackPhase.Cooldown);
            AssertPhaseAfterFrames(timeline, 1, EnemyAttackPhase.Ready);
        }

        private static void AssertPhaseAfterFrames(EnemyAttackTimeline timeline, int frames, EnemyAttackPhase expected)
        {
            for (int i = 0; i < frames; i++)
            {
                timeline.Tick(1f / 60f);
            }

            Assert.AreEqual(expected, timeline.Phase);
        }

        [Test]
        public void StartsReadyAndNotSwinging()
        {
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
            Assert.IsFalse(_timeline.IsSwinging);
            Assert.AreEqual(0, _timeline.SwingId);
        }

        [Test]
        public void TryBeginEntersWindUpAtOnce()
        {
            Assert.IsTrue(_timeline.TryBegin());

            Assert.AreEqual(EnemyAttackPhase.WindUp, _timeline.Phase);
            Assert.IsTrue(_timeline.IsSwinging);
            Assert.IsFalse(_timeline.HitOpenThisTick);
            CollectionAssert.AreEqual(new[] { "Started" }, _events);
        }

        [Test]
        public void PhasesRunInOrder()
        {
            _timeline.TryBegin();
            TickTo(EnemyAttackPhase.Ready);

            CollectionAssert.AreEqual(new[] { "Started", "Opened", "Closed", "Ended" }, _events);
        }

        private struct Boundary
        {
            public string Event;
            public float Time;
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void PhaseDurationsAreExactAtFrameRate(int fps)
        {
            float dt = 1f / fps;
            var expected = new[]
            {
                new Boundary { Event = "Opened", Time = WindUp },
                new Boundary { Event = "Closed", Time = WindUp + Active },
                new Boundary { Event = "Ended", Time = WindUp + Active + Recovery },
                new Boundary { Event = "Ready", Time = WindUp + Active + Recovery + Cooldown },
            };

            var seen = new Dictionary<string, float>();
            float now = 0f;
            _timeline.TryBegin();
            for (int frame = 0; frame < fps * 5 && _timeline.Phase != EnemyAttackPhase.Ready; frame++)
            {
                int before = _events.Count;
                _timeline.Tick(dt);
                now += dt;
                for (int i = before; i < _events.Count; i++)
                {
                    seen[_events[i]] = now;
                }

                if (_timeline.Phase == EnemyAttackPhase.Ready)
                {
                    seen["Ready"] = now;
                }
            }

            foreach (Boundary b in expected)
            {
                Assert.IsTrue(seen.ContainsKey(b.Event), $"{b.Event} at {fps} fps");
                // The event fires in the first tick whose end reaches the boundary.
                Assert.GreaterOrEqual(seen[b.Event], b.Time - Tolerance, $"{b.Event} too early at {fps} fps");
                Assert.Less(seen[b.Event] - dt, b.Time + Tolerance, $"{b.Event} too late at {fps} fps");
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void LeftoverTimeCarriesIntoNextPhase(int fps)
        {
            float dt = 1f / fps;
            float now = 0f;
            _timeline.TryBegin();
            while (_timeline.Phase == EnemyAttackPhase.WindUp)
            {
                _timeline.Tick(dt);
                now += dt;
            }

            Assert.AreEqual(EnemyAttackPhase.Active, _timeline.Phase);
            Assert.AreEqual(now - WindUp, _timeline.ElapsedInPhase, Tolerance);
        }

        [Test]
        public void HitOpenOnlyDuringWindow()
        {
            _timeline.TryBegin();
            _timeline.Tick(0.30f);
            Assert.IsFalse(_timeline.HitOpenThisTick, "wind-up");

            _timeline.Tick(0.10f); // 0.40: inside the window
            Assert.IsTrue(_timeline.HitOpenThisTick, "window");

            _timeline.Tick(0.10f); // 0.50: window closed at 0.45, so it was open during part of this tick
            Assert.IsTrue(_timeline.HitOpenThisTick, "tick that closes the window");
            Assert.AreEqual(EnemyAttackPhase.Recovery, _timeline.Phase);

            _timeline.Tick(0.10f);
            Assert.IsFalse(_timeline.HitOpenThisTick, "recovery");
        }

        [Test]
        public void OneLongFrameAcrossWholeWindowStillOpensItOnce()
        {
            _timeline.TryBegin();
            _timeline.Tick(0.30f);

            _timeline.Tick(0.30f); // 0.30 → 0.60 spans 0.35 → 0.45

            Assert.IsTrue(_timeline.HitOpenThisTick);
            Assert.AreEqual(EnemyAttackPhase.Recovery, _timeline.Phase);
            CollectionAssert.AreEqual(new[] { "Started", "Opened", "Closed" }, _events);
        }

        [Test]
        public void OneFrameLongerThanTheWholeSwingStillOpensWindow()
        {
            _timeline.TryBegin();

            _timeline.Tick(5f);

            Assert.IsTrue(_timeline.HitOpenThisTick);
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
            CollectionAssert.AreEqual(new[] { "Started", "Opened", "Closed", "Ended" }, _events);
        }

        [Test]
        public void CooldownStartsWhenRecoveryEndsAndLastsItsLength()
        {
            _timeline.TryBegin();
            _timeline.Tick(WindUp + Active + Recovery);
            Assert.AreEqual(EnemyAttackPhase.Cooldown, _timeline.Phase);
            Assert.IsFalse(_timeline.IsSwinging);

            _timeline.Tick(Cooldown - 0.01f);
            Assert.AreEqual(EnemyAttackPhase.Cooldown, _timeline.Phase);
            Assert.IsFalse(_timeline.TryBegin());

            _timeline.Tick(0.01f);
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
            Assert.IsTrue(_timeline.TryBegin());
        }

        [TestCase(EnemyAttackPhase.WindUp)]
        [TestCase(EnemyAttackPhase.Active)]
        [TestCase(EnemyAttackPhase.Recovery)]
        [TestCase(EnemyAttackPhase.Cooldown)]
        public void TryBeginRefusedOutsideReady(EnemyAttackPhase phase)
        {
            _timeline.TryBegin();
            TickTo(phase);
            int id = _timeline.SwingId;

            Assert.IsFalse(_timeline.TryBegin());
            Assert.AreEqual(phase, _timeline.Phase);
            Assert.AreEqual(id, _timeline.SwingId);
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        public void NonPositiveDeltaPauses(float dt)
        {
            _timeline.TryBegin();
            _timeline.Tick(0.2f);

            for (int i = 0; i < 100; i++)
            {
                _timeline.Tick(dt);
            }

            Assert.AreEqual(EnemyAttackPhase.WindUp, _timeline.Phase);
            Assert.AreEqual(0.2f, _timeline.ElapsedInPhase, Tolerance);
            Assert.IsFalse(_timeline.HitOpenThisTick);
        }

        [Test]
        public void PausedTickClearsHitFlag()
        {
            _timeline.TryBegin();
            _timeline.Tick(0.40f);
            Assert.IsTrue(_timeline.HitOpenThisTick);

            _timeline.Tick(0f);

            Assert.IsFalse(_timeline.HitOpenThisTick);
            Assert.AreEqual(EnemyAttackPhase.Active, _timeline.Phase);
        }

        [TestCase(EnemyAttackPhase.WindUp)]
        [TestCase(EnemyAttackPhase.Active)]
        [TestCase(EnemyAttackPhase.Recovery)]
        public void CancelFromSwingPhaseGoesReadyWithNoCooldown(EnemyAttackPhase phase)
        {
            _timeline.TryBegin();
            TickTo(phase);

            _timeline.Cancel();

            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);
            Assert.IsFalse(_timeline.IsSwinging);
            Assert.IsFalse(_timeline.HitOpenThisTick);
            Assert.Contains("Cancelled", _events);
            Assert.IsFalse(_events.Contains("Ended"));
            Assert.IsTrue(_timeline.TryBegin(), "no cooldown after a cancel");
        }

        [Test]
        public void CancelWhileWindowOpenRaisesClosedOnce()
        {
            _timeline.TryBegin();
            _timeline.Tick(0.40f);
            Assert.IsTrue(_timeline.IsHitWindowOpen);

            _timeline.Cancel();
            _timeline.Cancel();

            Assert.AreEqual(1, _events.FindAll(e => e == "Closed").Count);
            Assert.AreEqual(1, _events.FindAll(e => e == "Cancelled").Count);
            Assert.IsFalse(_timeline.IsHitWindowOpen);
        }

        [Test]
        public void CancelInSameTickWindowOpenedClearsHitFlag()
        {
            _timeline.TryBegin();
            _timeline.Tick(0.36f);
            Assert.IsTrue(_timeline.HitOpenThisTick);

            _timeline.Cancel();

            Assert.IsFalse(_timeline.HitOpenThisTick);
        }

        [Test]
        public void CancelAfterWindowClosedInSameTickDoesNotRaiseClosedAgain()
        {
            _timeline.TryBegin();
            _timeline.Tick(0.60f);
            Assert.IsTrue(_timeline.HitOpenThisTick);
            Assert.AreEqual(EnemyAttackPhase.Recovery, _timeline.Phase);

            _timeline.Cancel();

            Assert.IsFalse(_timeline.HitOpenThisTick);
            Assert.AreEqual(1, _events.FindAll(e => e == "Closed").Count);
        }

        [Test]
        public void CancelInReadyOrCooldownDoesNothing()
        {
            _timeline.Cancel();
            Assert.AreEqual(EnemyAttackPhase.Ready, _timeline.Phase);

            _timeline.TryBegin();
            TickTo(EnemyAttackPhase.Cooldown);
            _timeline.Cancel();

            Assert.AreEqual(EnemyAttackPhase.Cooldown, _timeline.Phase);
            Assert.IsFalse(_events.Contains("Cancelled"));
        }

        [Test]
        public void CancelFromWindUpNeverOpensWindow()
        {
            _timeline.TryBegin();
            _timeline.Tick(0.2f);

            _timeline.Cancel();
            _timeline.Tick(1f);

            Assert.IsFalse(_events.Contains("Opened"));
            Assert.IsFalse(_timeline.HitOpenThisTick);
        }

        [Test]
        public void EachSwingGetsNewSwingId()
        {
            _timeline.TryBegin();
            int first = _timeline.SwingId;
            TickTo(EnemyAttackPhase.Ready);

            _timeline.TryBegin();
            int second = _timeline.SwingId;
            _timeline.Cancel();
            _timeline.TryBegin();
            int third = _timeline.SwingId;

            Assert.AreEqual(1, first);
            Assert.AreEqual(2, second);
            Assert.AreEqual(3, third);
        }
    }
}
