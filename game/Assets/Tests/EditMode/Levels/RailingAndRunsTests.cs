using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Levels
{
    public sealed class RailingAndRunsTests
    {
        private static readonly LevelMetrics Metrics = LevelMetrics.Default;

        [Test]
        public void RailingsOnBothStairSidesAndOnTheRaisedEdgeButNotWhereTheFlightMeetsItsFloors()
        {
            LevelGrid grid = LevelGrid.Parse(LevelGridParseTests.StairRoom);

            List<RailingEdge> edges = RailingRule.Edges(grid, Metrics);

            var expected = new[]
            {
                (new GridPos(2, 2), GridDirection.East), (new GridPos(2, 2), GridDirection.West),
                (new GridPos(2, 3), GridDirection.East), (new GridPos(2, 3), GridDirection.West),
                (new GridPos(1, 4), GridDirection.South), (new GridPos(3, 4), GridDirection.South),
            };
            CollectionAssert.AreEquivalent(expected, edges.Select(e => (e.Cell, e.Side)));
            Assert.That(RailingRule.NeedsRailing(grid, new GridPos(2, 4), GridDirection.South), Is.False, "flight meets its raised floor");
            Assert.That(RailingRule.NeedsRailing(grid, new GridPos(2, 2), GridDirection.South), Is.False, "flight meets its foot");
        }

        [Test]
        public void RailingBaseIsTheLowestFloorOfItsCell()
        {
            LevelGrid grid = LevelGrid.Parse(LevelGridParseTests.StairRoom);

            List<RailingEdge> edges = RailingRule.Edges(grid, Metrics);

            Assert.That(edges.First(e => e.Cell == new GridPos(2, 2)).BaseHeight, Is.EqualTo(0f));
            Assert.That(edges.First(e => e.Cell == new GridPos(2, 3)).BaseHeight, Is.EqualTo(1.5f));
            Assert.That(edges.First(e => e.Cell == new GridPos(1, 4)).BaseHeight, Is.EqualTo(3f));
        }

        [Test]
        public void RailingOnARaisedEdgeOverTheVoid()
        {
            LevelGrid grid = LevelGrid.Parse(
                "######\n" +
                "#S>>: \n" +
                "######\n");

            RailingEdge edge = RailingRule.Edges(grid, Metrics).Single();

            Assert.That(edge.Cell, Is.EqualTo(new GridPos(4, 1)));
            Assert.That(edge.Side, Is.EqualTo(GridDirection.East));
        }

        [Test]
        public void RailingEdgesMergeIntoStraightRuns()
        {
            LevelGrid grid = LevelGrid.Parse(LevelGridParseTests.StairRoom);

            List<RailingRun> runs = RailingRule.Runs(RailingRule.Edges(grid, Metrics));

            Assert.That(runs.Count, Is.EqualTo(4));
            RailingRun west = runs.Single(r => r.Side == GridDirection.West);
            Assert.That(west.First, Is.EqualTo(new GridPos(2, 2)));
            Assert.That(west.Length, Is.EqualTo(2));
            Assert.That(runs.Count(r => r.Side == GridDirection.South && r.Length == 1), Is.EqualTo(2));
        }

        [Test]
        public void BoxCountsPerKind()
        {
            LevelGrid grid = LevelGrid.Parse(LevelGridParseTests.StairRoom);

            List<LevelBox> boxes = LevelColliders.Build(grid, Metrics);

            Assert.That(Count(boxes, LevelBoxKind.GroundFloor), Is.EqualTo(3));
            Assert.That(Count(boxes, LevelBoxKind.RaisedFloor), Is.EqualTo(1));
            Assert.That(Count(boxes, LevelBoxKind.Foundation), Is.EqualTo(1));
            Assert.That(Count(boxes, LevelBoxKind.Wall), Is.EqualTo(6), "walls split where their collider top changes from 6 m to 9 m");
            Assert.That(Count(boxes, LevelBoxKind.Stair), Is.EqualTo(1));
            Assert.That(Count(boxes, LevelBoxKind.Railing), Is.EqualTo(4));
            Assert.That(Count(boxes, LevelBoxKind.Pillar), Is.EqualTo(0));
        }

        [Test]
        public void APillarIsASlimBoxOnAnOrdinaryFloor()
        {
            //   row 3  #####
            //   row 2  #.P.#   pillar (2, 2)
            //   row 1  #.S.#
            //   row 0  #####
            const string pillarRoom =
                "#####\n" +
                "#.P.#\n" +
                "#.S.#\n" +
                "#####\n";

            List<LevelBox> boxes = LevelColliders.Build(LevelGrid.Parse(pillarRoom), Metrics);

            LevelBox floor = boxes.Single(b => b.Kind == LevelBoxKind.GroundFloor);
            Assert.That(floor.Size.x, Is.EqualTo(9f).Within(0.001f), "the floor runs under the pillar cell");
            Assert.That(floor.Size.z, Is.EqualTo(6f).Within(0.001f));
            LevelBox pillar = boxes.Single(b => b.Kind == LevelBoxKind.Pillar);
            Assert.That(pillar.Size.x, Is.EqualTo(Metrics.PillarColliderWidth).Within(0.001f));
            Assert.That(pillar.Size.z, Is.EqualTo(Metrics.PillarColliderWidth).Within(0.001f));
            Assert.That(pillar.Size.y, Is.EqualTo(Metrics.ColliderRise).Within(0.001f));
            Assert.That(pillar.Center.x, Is.EqualTo(6f).Within(0.001f));
            Assert.That(pillar.Center.z, Is.EqualTo(6f).Within(0.001f));
            Assert.That(pillar.Center.y, Is.EqualTo(Metrics.ColliderRise * 0.5f).Within(0.001f));
        }

        [Test]
        public void FloorAndFoundationBoxSizes()
        {
            List<LevelBox> boxes = LevelColliders.Build(LevelGrid.Parse(LevelGridParseTests.StairRoom), Metrics);

            LevelBox raised = boxes.Single(b => b.Kind == LevelBoxKind.RaisedFloor);
            AssertVector(raised.Center, new Vector3(6f, 2.85f, 12f));
            AssertVector(raised.Size, new Vector3(9f, 0.3f, 3f));

            LevelBox foundation = boxes.Single(b => b.Kind == LevelBoxKind.Foundation);
            AssertVector(foundation.Center, new Vector3(6f, 1.35f, 12f));
            AssertVector(foundation.Size, new Vector3(9f, 2.7f, 3f));

            LevelBox groundRow = boxes.Single(b => b.Kind == LevelBoxKind.GroundFloor && b.Size.x > 5f);
            AssertVector(groundRow.Center, new Vector3(6f, -0.15f, 3f));
            AssertVector(groundRow.Size, new Vector3(9f, 0.3f, 3f));
        }

        [Test]
        public void WallBoxesReachSixMetresAboveTheirFloor()
        {
            List<LevelBox> walls = LevelColliders.Build(LevelGrid.Parse(LevelGridParseTests.StairRoom), Metrics)
                .Where(b => b.Kind == LevelBoxKind.Wall).ToList();

            LevelBox south = walls.Single(b => b.Center.z < 0.1f);
            AssertVector(south.Size, new Vector3(15f, 6f, 3f));
            Assert.That(walls.Count(b => Mathf.Approximately(b.Size.y, 9f)), Is.EqualTo(3));
        }

        [Test]
        public void RailingBoxSitsInsideTheEdgeAndIsTallerThanAJump()
        {
            LevelBox railing = LevelColliders.Build(LevelGrid.Parse(LevelGridParseTests.StairRoom), Metrics)
                .Single(b => b.Kind == LevelBoxKind.Railing && b.Size.z > 5f && b.Center.x < 6f);

            AssertVector(railing.Center, new Vector3(4.65f, 4.5f, 7.5f));
            AssertVector(railing.Size, new Vector3(0.3f, 9f, 6f));
        }

        [Test]
        public void StairBoxTopFaceRunsFromTheFootEdgeToTheRaisedFloor()
        {
            LevelGrid grid = LevelGrid.Parse(LevelGridParseTests.StairRoom);

            LevelBox stair = LevelColliders.StairBox(grid.Flights[0], Metrics);

            Vector3 topCenter = stair.Center + stair.Rotation * Vector3.up * (stair.Size.y * 0.5f);
            Vector3 halfRun = stair.Rotation * Vector3.forward * (stair.Size.z * 0.5f);
            AssertVector(topCenter - halfRun, new Vector3(6f, 0f, 4.5f));
            AssertVector(topCenter + halfRun, new Vector3(6f, 3f, 10.5f));
            Assert.That(stair.Size.x, Is.EqualTo(3f).Within(0.001f));
            Assert.That(Vector3.Angle(stair.Rotation * Vector3.forward, Vector3.forward), Is.EqualTo(26.565f).Within(0.01f));
        }

        [Test]
        public void GateSpanAcrossARowIsCentredAtGroundHeight()
        {
            LevelGrid grid = LevelGrid.Parse(
                "#####\n" +
                "#.S.#\n" +
                "#ss##\n" +
                "#..##\n" +
                "#####\n");

            GateSpan gate = grid.Gates.Single();

            Assert.That(gate.Id, Is.EqualTo("Hall_South"));
            Assert.That(gate.WidthCells, Is.EqualTo(2));
            Assert.That(gate.Center.x, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(gate.Center.y, Is.EqualTo(2f).Within(0.001f));
            Assert.That(gate.Facing, Is.EqualTo(GridDirection.North));
            Assert.That(gate.FloorHeight(Metrics), Is.EqualTo(0f));
        }

        [Test]
        public void GateSpanDownAColumnIsCentredAtRaisedHeight()
        {
            LevelGrid grid = LevelGrid.Parse(
                "#####\n" +
                "#:n:#\n" +
                "#:n:#\n" +
                "#####\n");

            GateSpan gate = grid.Gates.Single();

            Assert.That(gate.Id, Is.EqualTo("Sanctum"));
            Assert.That(gate.WidthCells, Is.EqualTo(2));
            Assert.That(gate.Center.x, Is.EqualTo(2f).Within(0.001f));
            Assert.That(gate.Center.y, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(gate.Facing, Is.EqualTo(GridDirection.East));
            Assert.That(gate.FloorHeight(Metrics), Is.EqualTo(3f));
        }

        [Test]
        public void MergeRectsJoinsMatchingCellsIntoRectangles()
        {
            int[,] keys =
            {
                { 0, 0, -1 },
                { 0, 0, 1 },
            };

            List<CellRect> rects = LevelColliders.MergeRects(2, 3, (col, row) => keys[col, row]);

            Assert.That(rects.Count, Is.EqualTo(2));
            Assert.That(rects[0].Cols, Is.EqualTo(2));
            Assert.That(rects[0].Rows, Is.EqualTo(2));
            Assert.That(rects[1].MinRow, Is.EqualTo(2));
        }

        private static int Count(List<LevelBox> boxes, LevelBoxKind kind) => boxes.Count(b => b.Kind == kind);

        private static void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(0.001f), $"expected {expected:F3}, got {actual:F3}");
        }
    }
}
