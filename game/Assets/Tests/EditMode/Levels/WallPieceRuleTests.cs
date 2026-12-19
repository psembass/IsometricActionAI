using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Levels
{
    public sealed class WallPieceRuleTests
    {
        //   row 4  ##t##
        //   row 3  #...#
        //   row 2  #.S.#
        //   row 1  #...#
        //   row 0  #####
        private const string GroundRoom =
            "##t##\n" +
            "#...#\n" +
            "#.S.#\n" +
            "#...#\n" +
            "#####\n";

        //   row 4  ########
        //   row 3  #..##..#
        //   row 2  #.S##..#   (3, 2) and (4, 2): walls backed by a wall
        //   row 1  #..##..#
        //   row 0  ########
        private const string RoomsSideBySide =
            "########\n" +
            "#..##..#\n" +
            "#.S##..#\n" +
            "#..##..#\n" +
            "########\n";

        //   row 3  #######
        //   row 2  #..#..#   (3, 2): floor to its west, east and south
        //   row 1  #.S...#
        //   row 0  #######
        private const string Divider =
            "#######\n" +
            "#..#..#\n" +
            "#.S...#\n" +
            "#######\n";

        //   row 3  #####
        //   row 2  #####   (2, 3): no floor anywhere near it
        //   row 1  #.S.#
        //   row 0  #####
        private const string ThickNorthWall =
            "#####\n" +
            "#####\n" +
            "#.S.#\n" +
            "#####\n";

        private static List<WallPiece> PiecesAt(string layout, int col, int row) =>
            WallPieceRule.Pieces(LevelGrid.Parse(layout), new GridPos(col, row));

        [TestCase(2, 0, GridDirection.North, TestName = "South wall is a slab against the room")]
        [TestCase(0, 2, GridDirection.East, TestName = "West wall is a slab against the room")]
        [TestCase(4, 2, GridDirection.West, TestName = "East wall is a slab against the room")]
        [TestCase(2, 4, GridDirection.South, TestName = "A torch wall is a slab against the room")]
        public void AStraightWallIsOneSlabFacingItsRoom(int col, int row, GridDirection side)
        {
            List<WallPiece> pieces = PiecesAt(GroundRoom, col, row);

            Assert.That(pieces.Count, Is.EqualTo(1));
            Assert.That(pieces[0].Kind, Is.EqualTo(WallPieceKind.Slab));
            Assert.That(pieces[0].Side, Is.EqualTo(side));
        }

        [TestCase(0, 4, 1, -1, TestName = "North-west corner post faces the floor to its south-east")]
        [TestCase(4, 4, -1, -1, TestName = "North-east corner post faces the floor to its south-west")]
        [TestCase(4, 0, -1, 1, TestName = "South-east corner post faces the floor to its north-west")]
        [TestCase(0, 0, 1, 1, TestName = "South-west corner post faces the floor to its north-east")]
        public void ARoomCornerIsOnePostInTheCornerNextToTheFloor(int col, int row, int cornerCol, int cornerRow)
        {
            List<WallPiece> pieces = PiecesAt(GroundRoom, col, row);

            Assert.That(pieces.Count, Is.EqualTo(1));
            Assert.That(pieces[0].Kind, Is.EqualTo(WallPieceKind.Post));
            Assert.That(pieces[0].CornerCol, Is.EqualTo(cornerCol));
            Assert.That(pieces[0].CornerRow, Is.EqualTo(cornerRow));
        }

        [TestCase(3, 2, GridDirection.West, TestName = "West room's east wall is a slab, though a wall is behind it")]
        [TestCase(4, 2, GridDirection.East, TestName = "East room's west wall is a slab, though a wall is behind it")]
        public void AWallBackedByAWallIsStillASlab(int col, int row, GridDirection side)
        {
            List<WallPiece> pieces = PiecesAt(RoomsSideBySide, col, row);

            Assert.That(pieces.Count, Is.EqualTo(1));
            Assert.That(pieces[0].Side, Is.EqualTo(side), "against its own room");
        }

        [Test]
        public void AWallWithFloorOnThreeSidesHasThreeSlabsThatDoNotOverlap()
        {
            List<WallPiece> pieces = PiecesAt(Divider, 3, 2);

            Assert.That(pieces.All(p => p.Kind == WallPieceKind.Slab), Is.True);
            Assert.That(pieces.Select(p => p.Side), Is.EquivalentTo(new[] { GridDirection.West, GridDirection.East, GridDirection.South }));
            Assert.That(pieces.Where(p => !GridDirections.IsNorthSouth(p.Side)).All(p => p.TrimSouth && !p.TrimNorth), Is.True,
                "east and west slabs stop short of the south slab");

            Rect[] rects = pieces.Select(p => Rect(p, Vector2.zero)).ToArray();
            for (int i = 0; i < rects.Length; i++)
            {
                for (int j = i + 1; j < rects.Length; j++)
                {
                    Assert.That(Overlap(rects[i], rects[j]), Is.LessThan(0.0001f), $"{pieces[i]} overlaps {pieces[j]}");
                }
            }
        }

        [Test]
        public void AWallWithNoFloorNearItHasNoPieces()
        {
            Assert.That(PiecesAt(ThickNorthWall, 2, 3), Is.Empty);
            Assert.That(PiecesAt(ThickNorthWall, 2, 2).Single().Side, Is.EqualTo(GridDirection.South), "the wall row in front of it is a slab");
        }

        [Test]
        public void PillarsAndFloorsGetNoWallPieces()
        {
            const string pillarRoom =
                "#####\n" +
                "#.P.#\n" +
                "#.S.#\n" +
                "#####\n";

            Assert.That(PiecesAt(pillarRoom, 2, 2), Is.Empty);
            Assert.That(PiecesAt(pillarRoom, 1, 1), Is.Empty);
        }

        [TestCase(GridDirection.North, 0f, 1.25f, 3f, 0.5f)]
        [TestCase(GridDirection.South, 0f, -1.25f, 3f, 0.5f)]
        [TestCase(GridDirection.East, 1.25f, 0f, 0.5f, 3f)]
        [TestCase(GridDirection.West, -1.25f, 0f, 0.5f, 3f)]
        public void ASlabSpansItsSideOfTheCellAgainstTheFloor(GridDirection side, float x, float y, float width, float depth)
        {
            WallPieceRule.Footprint(WallPiece.Slab(side), LevelMetrics.Default, out Vector2 offset, out Vector2 size);

            AssertVector(offset, new Vector2(x, y));
            AssertVector(size, new Vector2(width, depth));
        }

        [Test]
        public void ATrimmedSideSlabStopsAtTheThicknessFromEachTrimmedEnd()
        {
            WallPieceRule.Footprint(WallPiece.Slab(GridDirection.East, trimSouth: true, trimNorth: true), LevelMetrics.Default,
                out Vector2 offset, out Vector2 size);

            AssertVector(offset, new Vector2(1.25f, 0f));
            AssertVector(size, new Vector2(0.5f, 2f));

            WallPieceRule.Footprint(WallPiece.Slab(GridDirection.West, trimSouth: true), LevelMetrics.Default, out offset, out size);

            AssertVector(offset, new Vector2(-1.25f, 0.25f));
            AssertVector(size, new Vector2(0.5f, 2.5f));
        }

        [Test]
        public void APostFillsTheCornerNextToTheFloor()
        {
            WallPieceRule.Footprint(WallPiece.Post(1, -1), LevelMetrics.Default, out Vector2 offset, out Vector2 size);

            AssertVector(offset, new Vector2(1.25f, -1.25f));
            AssertVector(size, new Vector2(0.5f, 0.5f));
        }

        [Test]
        public void SlabsAndPostsOfARoomMeetWithoutAGap()
        {
            // South-west corner (0, 0): its post must touch the south wall's slab at (1, 0) and the west wall's at (0, 1).
            LevelGrid grid = LevelGrid.Parse(GroundRoom);
            Rect post = CellRect(grid, 0, 0);
            Rect south = CellRect(grid, 1, 0);
            Rect west = CellRect(grid, 0, 1);

            Assert.That(post.xMax, Is.EqualTo(south.xMin).Within(0.001f), "post meets the south slab");
            Assert.That(post.yMin, Is.EqualTo(south.yMin).Within(0.001f));
            Assert.That(post.yMax, Is.EqualTo(west.yMin).Within(0.001f), "post meets the west slab");
            Assert.That(post.xMin, Is.EqualTo(west.xMin).Within(0.001f));
        }

        private static Rect CellRect(LevelGrid grid, int col, int row)
        {
            WallPiece piece = WallPieceRule.Pieces(grid, new GridPos(col, row)).Single();
            return Rect(piece, new Vector2(col, row) * LevelMetrics.Default.CellSize);
        }

        private static Rect Rect(WallPiece piece, Vector2 cellCenter)
        {
            WallPieceRule.Footprint(piece, LevelMetrics.Default, out Vector2 offset, out Vector2 size);
            return new Rect(cellCenter + offset - size * 0.5f, size);
        }

        private static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        private static void AssertVector(Vector2 actual, Vector2 expected)
        {
            Assert.That(Vector2.Distance(actual, expected), Is.LessThan(0.001f), $"expected {expected}, got {actual}");
        }
    }
}
