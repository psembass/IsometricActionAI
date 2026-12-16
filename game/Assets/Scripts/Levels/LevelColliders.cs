using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>What a collider box is for; the builder names and groups the boxes by it.</summary>
    public enum LevelBoxKind
    {
        GroundFloor,
        RaisedFloor,
        Foundation,
        Wall,
        Pillar,
        Stair,
        Railing,
    }

    /// <summary>One collider box in world space (metres). Cell (col, row) has its centre at (col, row) × cell size.</summary>
    public readonly struct LevelBox
    {
        public readonly LevelBoxKind Kind;
        public readonly Vector3 Center;
        public readonly Vector3 Size;
        public readonly Quaternion Rotation;

        public LevelBox(LevelBoxKind kind, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Kind = kind;
            Center = center;
            Size = size;
            Rotation = rotation;
        }
    }

    /// <summary>A rectangle of cells, both ends included.</summary>
    public readonly struct CellRect
    {
        public readonly int MinCol;
        public readonly int MinRow;
        public readonly int MaxCol;
        public readonly int MaxRow;

        public CellRect(int minCol, int minRow, int maxCol, int maxRow)
        {
            MinCol = minCol;
            MinRow = minRow;
            MaxCol = maxCol;
            MaxRow = maxRow;
        }

        public int Cols => MaxCol - MinCol + 1;
        public int Rows => MaxRow - MinRow + 1;
    }

    /// <summary>
    /// Colliders from the grid, separate from the visuals (design.md decisions 5–7): merged floor runs per height,
    /// foundations under raised floor, wall runs reaching <see cref="LevelMetrics.ColliderRise"/> above the highest
    /// floor next to them, one slim box per pillar (its cell is ground floor around it), one sloped box per stair flight, and one thin box per straight railing run.
    /// </summary>
    public static class LevelColliders
    {
        public static List<LevelBox> Build(LevelGrid grid, LevelMetrics metrics)
        {
            var boxes = new List<LevelBox>();
            float cell = metrics.CellSize;
            float t = metrics.FloorColliderThickness;
            float raised = metrics.RaisedHeight;

            // A pillar stands in the middle of a ground cell, so the floor runs under it.
            foreach (CellRect r in MergeRects(grid.Width, grid.Height, (c, w) => grid[c, w].Kind == CellKind.Ground || grid[c, w].Kind == CellKind.Pillar ? 0 : -1))
            {
                boxes.Add(RectBox(LevelBoxKind.GroundFloor, r, -t, 0f, cell));
            }

            foreach (CellRect r in MergeRects(grid.Width, grid.Height, (c, w) => grid[c, w].Kind == CellKind.Raised ? 0 : -1))
            {
                boxes.Add(RectBox(LevelBoxKind.RaisedFloor, r, raised - t, raised, cell));
                boxes.Add(RectBox(LevelBoxKind.Foundation, r, 0f, raised - t, cell));
            }

            AddPillars(grid, metrics, boxes);
            AddWalls(grid, metrics, boxes);

            foreach (StairFlight flight in grid.Flights)
            {
                boxes.Add(StairBox(flight, metrics));
            }

            foreach (RailingRun run in RailingRule.Runs(RailingRule.Edges(grid, metrics)))
            {
                boxes.Add(RailingBox(run, metrics));
            }

            return boxes;
        }

        /// <summary>
        /// Greedy rectangle merge: each cell with a key of 0 or more joins the widest, then tallest rectangle of cells
        /// with the same key, scanning from the south-west corner. Cells with a negative key are skipped.
        /// </summary>
        public static List<CellRect> MergeRects(int width, int height, Func<int, int, int> key)
        {
            var used = new bool[width, height];
            var rects = new List<CellRect>();
            for (int row = 0; row < height; row++)
            {
                for (int col = 0; col < width; col++)
                {
                    int k = key(col, row);
                    if (k < 0 || used[col, row])
                    {
                        continue;
                    }

                    int maxCol = col;
                    while (maxCol + 1 < width && !used[maxCol + 1, row] && key(maxCol + 1, row) == k)
                    {
                        maxCol++;
                    }

                    int maxRow = row;
                    while (maxRow + 1 < height && RowMatches(maxRow + 1))
                    {
                        maxRow++;
                    }

                    for (int r = row; r <= maxRow; r++)
                    {
                        for (int c = col; c <= maxCol; c++)
                        {
                            used[c, r] = true;
                        }
                    }

                    rects.Add(new CellRect(col, row, maxCol, maxRow));

                    bool RowMatches(int r)
                    {
                        for (int c = col; c <= maxCol; c++)
                        {
                            if (used[c, r] || key(c, r) != k)
                            {
                                return false;
                            }
                        }

                        return true;
                    }
                }
            }

            return rects;
        }

        private static void AddWalls(LevelGrid grid, LevelMetrics metrics, List<LevelBox> boxes)
        {
            // Key each column by its collider top in centimetres so that only columns of the same top merge.
            int Key(int c, int r)
            {
                CellKind k = grid[c, r].Kind;
                bool match = k == CellKind.Wall || k == CellKind.Torch;
                return match ? Mathf.RoundToInt(WallHeightRule.ColliderTop(grid, new GridPos(c, r), metrics) * 100f) : -1;
            }

            foreach (CellRect r in MergeRects(grid.Width, grid.Height, Key))
            {
                float top = Key(r.MinCol, r.MinRow) / 100f;
                boxes.Add(RectBox(LevelBoxKind.Wall, r, 0f, top, metrics.CellSize));
            }
        }

        /// <summary>One square box per pillar, <see cref="LevelMetrics.PillarColliderWidth"/> wide, centred in its cell.</summary>
        private static void AddPillars(LevelGrid grid, LevelMetrics metrics, List<LevelBox> boxes)
        {
            for (int row = 0; row < grid.Height; row++)
            {
                for (int col = 0; col < grid.Width; col++)
                {
                    var pos = new GridPos(col, row);
                    if (grid[pos].Kind != CellKind.Pillar)
                    {
                        continue;
                    }

                    float top = WallHeightRule.ColliderTop(grid, pos, metrics);
                    float width = metrics.PillarColliderWidth;
                    Vector3 center = CellCenter(pos, metrics.CellSize) + Vector3.up * (top * 0.5f);
                    boxes.Add(new LevelBox(LevelBoxKind.Pillar, center, new Vector3(width, top, width), Quaternion.identity));
                }
            }
        }

        private static LevelBox RectBox(LevelBoxKind kind, CellRect r, float bottom, float top, float cell)
        {
            var center = new Vector3((r.MinCol + r.MaxCol) * 0.5f * cell, (bottom + top) * 0.5f, (r.MinRow + r.MaxRow) * 0.5f * cell);
            var size = new Vector3(r.Cols * cell, top - bottom, r.Rows * cell);
            return new LevelBox(kind, center, size, Quaternion.identity);
        }

        /// <summary>
        /// One sloped box from the foot edge (ground height) to the top edge (raised height), its top face on the slope.
        /// </summary>
        public static LevelBox StairBox(StairFlight flight, LevelMetrics metrics)
        {
            float cell = metrics.CellSize;
            Vector3 climb = Direction(flight.Climb);
            Vector3 footEdge = CellCenter(flight.Lower, cell) - climb * (cell * 0.5f);
            Vector3 topEdge = CellCenter(flight.Upper, cell) + climb * (cell * 0.5f) + Vector3.up * metrics.RaisedHeight;
            Vector3 slope = topEdge - footEdge;
            Quaternion rotation = Quaternion.LookRotation(slope.normalized, Vector3.Cross(slope, Vector3.Cross(Vector3.up, slope)).normalized);
            Vector3 normal = rotation * Vector3.up;
            Vector3 center = (footEdge + topEdge) * 0.5f - normal * (metrics.FloorColliderThickness * 0.5f);
            var size = new Vector3(cell, metrics.FloorColliderThickness, slope.magnitude);
            return new LevelBox(LevelBoxKind.Stair, center, size, rotation);
        }

        /// <summary>
        /// A thin box just inside the railing edge, from the ground up to <see cref="LevelMetrics.ColliderRise"/> above
        /// the raised floor, so that it also closes the side of a stair.
        /// </summary>
        public static LevelBox RailingBox(RailingRun run, LevelMetrics metrics)
        {
            float cell = metrics.CellSize;
            float thickness = metrics.RailingColliderThickness;
            float top = metrics.RaisedHeight + metrics.ColliderRise;
            bool northSouth = GridDirections.IsNorthSouth(run.Side);
            GridPos last = northSouth ? new GridPos(run.First.Col + run.Length - 1, run.First.Row) : new GridPos(run.First.Col, run.First.Row + run.Length - 1);
            Vector3 mid = (CellCenter(run.First, cell) + CellCenter(last, cell)) * 0.5f;
            Vector3 outward = Direction(run.Side);
            Vector3 center = mid + outward * (cell * 0.5f - thickness * 0.5f) + Vector3.up * (top * 0.5f);
            Vector3 size = northSouth ? new Vector3(run.Length * cell, top, thickness) : new Vector3(thickness, top, run.Length * cell);
            return new LevelBox(LevelBoxKind.Railing, center, size, Quaternion.identity);
        }

        public static Vector3 CellCenter(GridPos pos, float cell) => new Vector3(pos.Col * cell, 0f, pos.Row * cell);

        public static Vector3 Direction(GridDirection direction)
        {
            GridDirections.Offset(direction, out int dCol, out int dRow);
            return new Vector3(dCol, 0f, dRow);
        }
    }
}
