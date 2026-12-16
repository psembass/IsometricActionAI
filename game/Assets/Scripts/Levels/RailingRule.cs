using System.Collections.Generic;

namespace Game.Levels
{
    /// <summary>One railing piece: on the <see cref="Side"/> edge of a raised or stair <see cref="Cell"/>.</summary>
    public readonly struct RailingEdge
    {
        public readonly GridPos Cell;
        public readonly GridDirection Side;

        /// <summary>Lowest walkable height in the cell; the railing piece stands on it.</summary>
        public readonly float BaseHeight;

        public RailingEdge(GridPos cell, GridDirection side, float baseHeight)
        {
            Cell = cell;
            Side = side;
            BaseHeight = baseHeight;
        }
    }

    /// <summary>A straight run of railing edges on the same side of neighbouring cells, for one collider.</summary>
    public readonly struct RailingRun
    {
        public readonly GridDirection Side;

        /// <summary>The first cell of the run (westmost or southmost).</summary>
        public readonly GridPos First;

        public readonly int Length;

        public RailingRun(GridDirection side, GridPos first, int length)
        {
            Side = side;
            First = first;
            Length = length;
        }
    }

    /// <summary>
    /// Railings (design.md decision 6): on every edge where a raised or stair cell meets a lower walkable cell or void,
    /// except where a flight meets its foot or its raised floor. A stair side that meets raised floor gets the railing
    /// on the stair cell.
    /// </summary>
    public static class RailingRule
    {
        public static List<RailingEdge> Edges(LevelGrid grid, LevelMetrics metrics)
        {
            var edges = new List<RailingEdge>();
            for (int row = 0; row < grid.Height; row++)
            {
                for (int col = 0; col < grid.Width; col++)
                {
                    var pos = new GridPos(col, row);
                    CellKind kind = grid[pos].Kind;
                    if (kind != CellKind.Raised && kind != CellKind.Stair)
                    {
                        continue;
                    }

                    foreach (GridDirection side in GridDirections.All)
                    {
                        if (NeedsRailing(grid, pos, side))
                        {
                            edges.Add(new RailingEdge(pos, side, grid.LowFloorHeight(pos, metrics)));
                        }
                    }
                }
            }

            return edges;
        }

        public static bool NeedsRailing(LevelGrid grid, GridPos pos, GridDirection side)
        {
            LevelCell cell = grid[pos];
            GridPos next = pos.Step(side);
            LevelCell other = grid[next];
            if (other.IsSolid)
            {
                return false;
            }

            if (other.Kind == CellKind.Void)
            {
                return true;
            }

            if (cell.Kind == CellKind.Stair)
            {
                if (grid.TryGetFlight(pos, out StairFlight flight) && (next == flight.Foot || next == flight.Top || flight.Contains(next)))
                {
                    return false;
                }

                return other.Kind == CellKind.Ground || other.Kind == CellKind.Raised;
            }

            if (cell.Kind == CellKind.Raised)
            {
                // A stair beside raised floor carries that railing itself; where the flight arrives there is none.
                return other.Kind == CellKind.Ground;
            }

            return false;
        }

        /// <summary>Merges edges into straight runs: same side, same line, neighbouring cells.</summary>
        public static List<RailingRun> Runs(IReadOnlyList<RailingEdge> edges)
        {
            var bySideAndLine = new SortedDictionary<long, List<int>>();
            foreach (RailingEdge edge in edges)
            {
                bool northSouth = GridDirections.IsNorthSouth(edge.Side);
                int line = northSouth ? edge.Cell.Row : edge.Cell.Col;
                int along = northSouth ? edge.Cell.Col : edge.Cell.Row;
                long key = ((long)edge.Side << 40) | ((long)(line + 100000) << 20);
                if (!bySideAndLine.TryGetValue(key, out List<int> list))
                {
                    list = new List<int>();
                    bySideAndLine[key] = list;
                }

                list.Add(along);
            }

            var runs = new List<RailingRun>();
            foreach (KeyValuePair<long, List<int>> pair in bySideAndLine)
            {
                var side = (GridDirection)(pair.Key >> 40);
                int line = (int)((pair.Key >> 20) & 0xFFFFF) - 100000;
                bool northSouth = GridDirections.IsNorthSouth(side);
                List<int> along = pair.Value;
                along.Sort();
                int start = 0;
                for (int i = 1; i <= along.Count; i++)
                {
                    if (i < along.Count && along[i] == along[i - 1] + 1)
                    {
                        continue;
                    }

                    int first = along[start];
                    var firstCell = northSouth ? new GridPos(first, line) : new GridPos(line, first);
                    runs.Add(new RailingRun(side, firstCell, i - start));
                    start = i;
                }
            }

            return runs;
        }
    }
}
