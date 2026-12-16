using Game.Levels;
using NUnit.Framework;

namespace Game.Tests.Levels
{
    public sealed class WallHeightRuleTests
    {
        private static readonly LevelMetrics Metrics = LevelMetrics.Default;

        //   row 4  #####
        //   row 3  #...#
        //   row 2  #.S.#
        //   row 1  #...#
        //   row 0  #####
        private const string GroundRoom =
            "#####\n" +
            "#...#\n" +
            "#.S.#\n" +
            "#...#\n" +
            "#####\n";

        //   row 2  #####
        //   row 1  #:::#
        //   row 0  #####
        private const string RaisedStrip =
            "#####\n" +
            "#:::#\n" +
            "#####\n";

        //   row 2  ######
        //   row 1  #S>>:#   lower stair (2, 1), upper (3, 1)
        //   row 0  ######
        private const string EastStair =
            "######\n" +
            "#S>>:#\n" +
            "######\n";

        [TestCase(2, 0, TestName = "Ground room south side is 3 m")]
        [TestCase(0, 2, TestName = "Ground room west side is 3 m")]
        [TestCase(2, 4, TestName = "Ground room north side is 3 m")]
        [TestCase(4, 2, TestName = "Ground room east side is 3 m")]
        [TestCase(0, 0, TestName = "Ground room south-west corner is 3 m")]
        [TestCase(0, 4, TestName = "Ground room north-west corner is 3 m")]
        [TestCase(4, 0, TestName = "Ground room south-east corner is 3 m")]
        [TestCase(4, 4, TestName = "Ground room north-east corner is 3 m")]
        public void EveryWallOfAGroundRoomIsThreeMetres(int col, int row)
        {
            Assert.That(HeightAt(GroundRoom, col, row), Is.EqualTo(3f).Within(0.001f));
        }

        [TestCase(2, 2, TestName = "North of a raised strip is 6 m")]
        [TestCase(2, 0, TestName = "South of a raised strip is 6 m")]
        [TestCase(0, 1, TestName = "West of a raised strip is 6 m")]
        [TestCase(4, 1, TestName = "East of a raised strip is 6 m")]
        public void EveryWallOfARaisedAreaIsSixMetres(int col, int row)
        {
            Assert.That(HeightAt(RaisedStrip, col, row), Is.EqualTo(6f).Within(0.001f));
        }

        [TestCase(0, 2, 3f, TestName = "Beside the ground floor only")]
        [TestCase(2, 2, 6f, TestName = "Beside a lower stair cell")]
        [TestCase(3, 0, 6f, TestName = "Beside an upper stair cell")]
        [TestCase(5, 1, 6f, TestName = "Beside the raised top")]
        public void NextToStairsTheStairsCountAsRaised(int col, int row, float expected)
        {
            Assert.That(HeightAt(EastStair, col, row), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void AWallWithNoFloorNearItIsThreeMetres()
        {
            Assert.That(HeightAt("#####\n#####\n#.S.#\n#####\n", 2, 3), Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void APillarIsAlwaysThreeMetres()
        {
            Assert.That(HeightAt("#####\n#.P:#\n#S..#\n#####\n", 2, 2), Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void ColliderReachesSixMetresAboveTheHighestFloorNextToIt()
        {
            LevelGrid ground = LevelGrid.Parse(GroundRoom);
            LevelGrid raised = LevelGrid.Parse(RaisedStrip);

            Assert.That(WallHeightRule.ColliderTop(ground, new GridPos(2, 0), Metrics), Is.EqualTo(6f).Within(0.001f));
            Assert.That(WallHeightRule.ColliderTop(raised, new GridPos(2, 0), Metrics), Is.EqualTo(9f).Within(0.001f));
        }

        [TestCase(1.5f, 0, true)]
        [TestCase(3f, 1, false)]
        [TestCase(4.5f, 1, true)]
        [TestCase(6f, 2, false)]
        public void StacksFullBlocksThenAHalfBlock(float height, int full, bool half)
        {
            WallHeightRule.Stack(height, 3f, out int fullBlocks, out bool halfBlock);

            Assert.That(fullBlocks, Is.EqualTo(full));
            Assert.That(halfBlock, Is.EqualTo(half));
        }

        private static float HeightAt(string layout, int col, int row)
        {
            return WallHeightRule.Height(LevelGrid.Parse(layout), new GridPos(col, row), Metrics);
        }
    }
}
