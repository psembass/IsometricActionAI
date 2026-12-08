using Game.Combat.Moves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat.Moves
{
    /// <summary>EditMode coverage of the move-animation scenarios. Clips are described by length and frame rate.</summary>
    public sealed class MoveAnimationMapTests
    {
        private const float Tolerance = 1e-3f;

        private static MoveData Move(int startup, int active, int recovery)
        {
            return new MoveData { startupFrames = startup, activeFrames = active, recoveryFrames = recovery };
        }

        private static MoveAnimationData Markers(MoveMarker active, MoveMarker recovery)
        {
            return new MoveAnimationData { startup = new MoveMarker(0, 0f), active = active, recovery = recovery };
        }

        private static MoveAnimationMap Map(MoveData move, MoveAnimationData data, params MoveClipInfo[] clips)
        {
            return MoveAnimationMap.Create("Attack1", move, data, clips);
        }

        [Test]
        public void ContactFrameLandsOnTheFirstActiveFrame()
        {
            // Active marker at source time 0.2 s (frame 6 of a 30 fps clip), 18-frame startup.
            MoveAnimationMap map = Map(Move(18, 6, 30), Markers(new MoveMarker(0, 6f), new MoveMarker(0, 9f)), new MoveClipInfo(1f, 30f));

            Assert.IsNull(map.Error);
            Assert.AreEqual(0.2f / 0.3f, map.Sample(0.1f).Speed, Tolerance);
            Assert.AreEqual(0.2, map.SourceAt(0.3f), Tolerance);
        }

        [Test]
        public void RetimingTheStartupOnlyChangesTheStartup()
        {
            MoveAnimationData data = Markers(new MoveMarker(0, 6f), new MoveMarker(0, 9f));
            MoveAnimationMap before = Map(Move(18, 6, 30), data, new MoveClipInfo(1f, 30f));
            MoveAnimationMap after = Map(Move(12, 6, 30), data, new MoveClipInfo(1f, 30f));

            Assert.AreEqual(0.2, after.SourceAt(0.2f), Tolerance);
            Assert.AreEqual(before.Sample(0.32f).Speed, after.Sample(0.22f).Speed, Tolerance, "active");
            Assert.AreEqual(before.Sample(0.6f).Speed, after.Sample(0.5f).Speed, Tolerance, "recovery");
        }

        [Test]
        public void SpeedIsOneWhenTheDataMatchesTheClip()
        {
            // 18 + 6 + 36 frames = 1 s, markers at 0.3 s and 0.4 s.
            MoveAnimationMap map = Map(Move(18, 6, 36), Markers(new MoveMarker(0, 9f), new MoveMarker(0, 12f)), new MoveClipInfo(1f, 30f));

            Assert.AreEqual(1f, map.Sample(0.1f).Speed, Tolerance);
            Assert.AreEqual(1f, map.Sample(0.35f).Speed, Tolerance);
            Assert.AreEqual(1f, map.Sample(0.7f).Speed, Tolerance);
        }

        [Test]
        public void TheStateSpeedIsDividedOut()
        {
            MoveAnimationMap map = Map(Move(18, 6, 36), Markers(new MoveMarker(0, 9f), new MoveMarker(0, 12f)), new MoveClipInfo(1f, 30f, 1.25f));

            Assert.AreEqual(0.8f, map.Sample(0.1f).Speed, Tolerance);
        }

        [Test]
        public void RecoveryPlaysTheRestOfTheAttackClipThenTheRecoveryClip()
        {
            // 0.375 s attack clip, 0.917 s recovery clip, active marker inside the attack clip.
            var attack = new MoveClipInfo(0.375f, 24f);
            var recovery = new MoveClipInfo(22f / 24f, 24f);
            MoveAnimationMap map = Map(Move(14, 3, 61), Markers(new MoveMarker(0, 5f), new MoveMarker(0, 7f)), attack, recovery);

            Assert.AreEqual(0, map.Sample(0f).Segment);
            Assert.AreEqual(0, map.Sample(17f / 60f).Segment, "recovery starts in the attack clip");
            Assert.AreEqual(1, map.Sample(40f / 60f).Segment);
            Assert.AreEqual(0.375f + 22f / 24f, map.SourceAt(78f / 60f), Tolerance);
        }

        [Test]
        public void SegmentSwitchesOnTheRecoveryMarkerInTheSecondClip()
        {
            MoveAnimationMap map = Map(
                Move(14, 9, 55), Markers(new MoveMarker(0, 5.6f), new MoveMarker(1, 0f)),
                new MoveClipInfo(0.375f, 24f), new MoveClipInfo(22f / 24f, 24f));

            Assert.AreEqual(0, map.Sample(22f / 60f).Segment);
            Assert.AreEqual(1, map.Sample(23f / 60f).Segment);
            Assert.AreEqual(1f, map.Sample(30f / 60f).Speed, Tolerance);
        }

        [Test]
        public void AFrameAcrossAPhaseBoundaryUsesTheAverageSpeed()
        {
            // Startup: 0.2 s of source in 0.3 s. Active: 0.1 s of source in 0.1 s.
            MoveAnimationMap map = Map(Move(18, 6, 30), Markers(new MoveMarker(0, 6f), new MoveMarker(0, 9f)), new MoveClipInfo(1f, 30f));

            float speed = map.Sample(0.27f, 0.33f).Speed;

            Assert.AreEqual((0.2f * 0.1f + 0.03f) / 0.06f, speed, Tolerance);
        }

        [Test]
        public void MarkersOutOfOrderAreNamedAndPlayAtSpeedOne()
        {
            MoveAnimationMap map = Map(Move(18, 6, 30), Markers(new MoveMarker(0, 10f), new MoveMarker(0, 8f)), new MoveClipInfo(1f, 30f));

            StringAssert.Contains("Attack1", map.Error);
            StringAssert.Contains("recovery marker", map.Error);
            Assert.AreEqual(1f, map.Sample(0.1f).Speed);
            Assert.AreEqual(1f, map.Sample(0.5f, 0.6f).Speed);
        }

        [Test]
        public void AMarkerOutsideItsClipIsNamed()
        {
            MoveAnimationMap map = Map(Move(18, 6, 30), Markers(new MoveMarker(0, 6f), new MoveMarker(0, 31f)), new MoveClipInfo(1f, 30f));

            StringAssert.Contains("recovery marker", map.Error);
        }

        [Test]
        public void AMissingClipIsNamed()
        {
            MoveAnimationMap none = Map(Move(18, 6, 30), new MoveAnimationData());
            MoveAnimationMap empty = Map(Move(18, 6, 30), new MoveAnimationData(), new MoveClipInfo(0f, 0f));

            StringAssert.Contains("Attack1", none.Error);
            StringAssert.Contains("no clip", none.Error);
            StringAssert.Contains("no clip", empty.Error);
            Assert.AreEqual(0, none.Sample(0.5f).Segment);
            Assert.AreEqual(1f, none.Sample(0.5f).Speed);
        }
    }
}
