using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>A layout problem, reported at the text position of the cell (1-based line and column, top line first).</summary>
    public readonly struct LevelGridError
    {
        public readonly int Line;
        public readonly int Column;
        public readonly string Message;

        public LevelGridError(int line, int column, string message)
        {
            Line = line;
            Column = column;
            Message = message;
        }

        public override string ToString() => Line > 0 ? $"line {Line}, column {Column}: {Message}" : Message;
    }

    /// <summary>A staircase: two cells in a line that climb from a ground foot cell to a raised top cell.</summary>
    public readonly struct StairFlight
    {
        public readonly GridDirection Climb;

        /// <summary>The stair cell next to the foot (rises from the ground to half the raised height).</summary>
        public readonly GridPos Lower;

        /// <summary>The stair cell next to the top (rises from half the raised height to the raised floor).</summary>
        public readonly GridPos Upper;

        public StairFlight(GridDirection climb, GridPos lower, GridPos upper)
        {
            Climb = climb;
            Lower = lower;
            Upper = upper;
        }

        /// <summary>The ground cell the flight starts from.</summary>
        public GridPos Foot => Lower.Step(GridDirections.Opposite(Climb));

        /// <summary>The raised cell the flight arrives at.</summary>
        public GridPos Top => Upper.Step(Climb);

        public bool Contains(GridPos pos) => pos == Lower || pos == Upper;
    }

    /// <summary>
    /// The cells of one gate letter, which form one straight run across a passage.
    /// <see cref="Center"/> is in cell units (col, row); multiply by the cell size for world X and Z.
    /// </summary>
    public readonly struct GateSpan
    {
        public readonly string Id;
        public readonly Vector2 Center;
        public readonly int WidthCells;

        /// <summary>Direction along the passage (north or east); the gate line runs across it.</summary>
        public readonly GridDirection Facing;

        public readonly bool Raised;

        public GateSpan(string id, Vector2 center, int widthCells, GridDirection facing, bool raised)
        {
            Id = id;
            Center = center;
            WidthCells = widthCells;
            Facing = facing;
            Raised = raised;
        }

        public float FloorHeight(LevelMetrics metrics) => Raised ? metrics.RaisedHeight : 0f;
    }

    /// <summary>
    /// The parsed dungeon layout (design.md decision 2): one character per cell, top text line north, left column west.
    /// Parsing never throws; problems are collected in <see cref="Errors"/>.
    /// </summary>
    public sealed class LevelGrid
    {
        private readonly LevelCell[,] _cells;
        private readonly List<LevelGridError> _errors = new List<LevelGridError>();
        private readonly List<StairFlight> _flights = new List<StairFlight>();
        private readonly List<GateSpan> _gates = new List<GateSpan>();
        private readonly Dictionary<GridPos, int> _flightByCell = new Dictionary<GridPos, int>();

        public int Width { get; }
        public int Height { get; }
        public bool HasStart { get; private set; }
        public GridPos Start { get; private set; }
        public IReadOnlyList<LevelGridError> Errors => _errors;
        public IReadOnlyList<StairFlight> Flights => _flights;
        public IReadOnlyList<GateSpan> Gates => _gates;
        public bool IsValid => _errors.Count == 0;

        private LevelGrid(int width, int height)
        {
            Width = width;
            Height = height;
            _cells = new LevelCell[width, height];
        }

        public static LevelGrid Parse(string text)
        {
            List<string> lines = SplitLines(text ?? string.Empty);
            int width = 0;
            foreach (string line in lines)
            {
                width = Mathf.Max(width, line.Length);
            }

            var grid = new LevelGrid(width, lines.Count);
            if (lines.Count == 0)
            {
                grid._errors.Add(new LevelGridError(0, 0, "The layout is empty."));
                return grid;
            }

            grid.ReadCells(lines);
            grid.FindStart();
            grid.FindFlights();
            grid.FindGates();
            grid.CheckTorches();
            return grid;
        }

        public LevelCell this[GridPos pos] => this[pos.Col, pos.Row];

        public LevelCell this[int col, int row] =>
            col >= 0 && row >= 0 && col < Width && row < Height ? _cells[col, row] : new LevelCell(CellKind.Void, LevelSymbols.Void);

        public bool Contains(GridPos pos) => pos.Col >= 0 && pos.Row >= 0 && pos.Col < Width && pos.Row < Height;

        /// <summary>1-based text line of a grid row (the top line is the northmost row).</summary>
        public int TextLine(int row) => Height - row;

        public bool TryGetFlight(GridPos pos, out StairFlight flight)
        {
            if (_flightByCell.TryGetValue(pos, out int index))
            {
                flight = _flights[index];
                return true;
            }

            flight = default;
            return false;
        }

        /// <summary>
        /// The height a cell counts as for walls and railings: ground 0, raised and stairs the raised height
        /// (design.md decision 3). Non-walkable cells return 0.
        /// </summary>
        public float LevelHeight(GridPos pos, LevelMetrics metrics)
        {
            CellKind kind = this[pos].Kind;
            return kind == CellKind.Raised || kind == CellKind.Stair ? metrics.RaisedHeight : 0f;
        }

        /// <summary>
        /// The lowest walkable height in a cell: ground 0, raised the raised height, a flight's lower cell 0 and its
        /// upper cell half the raised height.
        /// </summary>
        public float LowFloorHeight(GridPos pos, LevelMetrics metrics)
        {
            LevelCell cell = this[pos];
            if (cell.Kind == CellKind.Raised)
            {
                return metrics.RaisedHeight;
            }

            if (cell.Kind == CellKind.Stair && TryGetFlight(pos, out StairFlight flight) && flight.Upper == pos)
            {
                return metrics.RaisedHeight * 0.5f;
            }

            return 0f;
        }

        private static List<string> SplitLines(string text)
        {
            var lines = new List<string>(text.Replace("\r", string.Empty).Split('\n'));
            while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            while (lines.Count > 0 && lines[0].Trim().Length == 0)
            {
                lines.RemoveAt(0);
            }

            return lines;
        }

        private void AddError(GridPos pos, string message)
        {
            _errors.Add(new LevelGridError(TextLine(pos.Row), pos.Col + 1, message));
        }

        private void ReadCells(List<string> lines)
        {
            for (int lineIndex = 0; lineIndex < lines.Count; lineIndex++)
            {
                string line = lines[lineIndex];
                int row = Height - 1 - lineIndex;
                for (int col = 0; col < Width; col++)
                {
                    char symbol = col < line.Length ? line[col] : LevelSymbols.Void;
                    if (LevelSymbols.TryRead(symbol, out LevelCell cell))
                    {
                        _cells[col, row] = cell;
                    }
                    else
                    {
                        _cells[col, row] = new LevelCell(CellKind.Void, LevelSymbols.Void);
                        AddError(new GridPos(col, row), $"unknown character '{symbol}'.");
                    }
                }
            }
        }

        private void FindStart()
        {
            for (int row = Height - 1; row >= 0; row--)
            {
                for (int col = 0; col < Width; col++)
                {
                    if (!_cells[col, row].IsStart)
                    {
                        continue;
                    }

                    var pos = new GridPos(col, row);
                    if (HasStart)
                    {
                        AddError(pos, $"duplicate player start '{LevelSymbols.Start}' (the first is at line {TextLine(Start.Row)}, column {Start.Col + 1}).");
                        continue;
                    }

                    HasStart = true;
                    Start = pos;
                }
            }

            if (!HasStart)
            {
                _errors.Add(new LevelGridError(0, 0, $"The layout has no player start '{LevelSymbols.Start}'."));
            }
        }

        private void FindFlights()
        {
            var seen = new HashSet<GridPos>();
            for (int row = Height - 1; row >= 0; row--)
            {
                for (int col = 0; col < Width; col++)
                {
                    var pos = new GridPos(col, row);
                    LevelCell cell = _cells[col, row];
                    if (cell.Kind != CellKind.Stair || seen.Contains(pos))
                    {
                        continue;
                    }

                    // Walk back to the first cell of this run along the climb direction, then collect the run.
                    GridDirection back = GridDirections.Opposite(cell.Climb);
                    GridPos first = pos;
                    while (this[first.Step(back)].Symbol == cell.Symbol)
                    {
                        first = first.Step(back);
                    }

                    var run = new List<GridPos>();
                    for (GridPos p = first; this[p].Symbol == cell.Symbol; p = p.Step(cell.Climb))
                    {
                        run.Add(p);
                        seen.Add(p);
                    }

                    if (run.Count != 2)
                    {
                        AddError(first, $"stair flight is {run.Count} cell(s) long in its climb direction; it must be 2.");
                        continue;
                    }

                    var flight = new StairFlight(cell.Climb, run[0], run[1]);
                    bool ok = true;
                    if (this[flight.Foot].Kind != CellKind.Ground)
                    {
                        AddError(first, "stair flight does not start from a ground floor cell.");
                        ok = false;
                    }

                    if (this[flight.Top].Kind != CellKind.Raised)
                    {
                        AddError(first, "stair flight does not end at a raised floor cell.");
                        ok = false;
                    }

                    if (!ok)
                    {
                        continue;
                    }

                    _flightByCell[flight.Lower] = _flights.Count;
                    _flightByCell[flight.Upper] = _flights.Count;
                    _flights.Add(flight);
                }
            }
        }

        private void FindGates()
        {
            var cellsById = new Dictionary<string, List<GridPos>>();
            var order = new List<string>();
            for (int row = Height - 1; row >= 0; row--)
            {
                for (int col = 0; col < Width; col++)
                {
                    string id = _cells[col, row].GateId;
                    if (id == null)
                    {
                        continue;
                    }

                    if (!cellsById.TryGetValue(id, out List<GridPos> list))
                    {
                        list = new List<GridPos>();
                        cellsById[id] = list;
                        order.Add(id);
                    }

                    list.Add(new GridPos(col, row));
                }
            }

            foreach (string id in order)
            {
                List<GridPos> cells = cellsById[id];
                if (!TryMakeSpan(id, cells, out GateSpan span))
                {
                    AddError(cells[0], $"the cells of gate '{id}' are not in one straight unbroken run.");
                    continue;
                }

                _gates.Add(span);
            }
        }

        private bool TryMakeSpan(string id, List<GridPos> cells, out GateSpan span)
        {
            span = default;
            bool sameCol = true;
            bool sameRow = true;
            int minCol = int.MaxValue, maxCol = int.MinValue, minRow = int.MaxValue, maxRow = int.MinValue;
            foreach (GridPos p in cells)
            {
                sameCol &= p.Col == cells[0].Col;
                sameRow &= p.Row == cells[0].Row;
                minCol = Mathf.Min(minCol, p.Col);
                maxCol = Mathf.Max(maxCol, p.Col);
                minRow = Mathf.Min(minRow, p.Row);
                maxRow = Mathf.Max(maxRow, p.Row);
            }

            int length = sameRow ? maxCol - minCol + 1 : maxRow - minRow + 1;
            if (!(sameCol || sameRow) || length != cells.Count)
            {
                return false;
            }

            GridDirection facing;
            if (cells.Count > 1)
            {
                // A run along a row spans the passage east-west, so the passage runs north.
                facing = sameRow ? GridDirection.North : GridDirection.East;
            }
            else
            {
                GridPos p = cells[0];
                bool wallsEastWest = this[p.Step(GridDirection.East)].IsSolid && this[p.Step(GridDirection.West)].IsSolid;
                bool wallsNorthSouth = this[p.Step(GridDirection.North)].IsSolid && this[p.Step(GridDirection.South)].IsSolid;
                facing = wallsNorthSouth && !wallsEastWest ? GridDirection.East : GridDirection.North;
            }

            var center = new Vector2((minCol + maxCol) * 0.5f, (minRow + maxRow) * 0.5f);
            span = new GateSpan(id, center, cells.Count, facing, this[cells[0]].Kind == CellKind.Raised);
            return true;
        }

        private void CheckTorches()
        {
            for (int row = 0; row < Height; row++)
            {
                for (int col = 0; col < Width; col++)
                {
                    var pos = new GridPos(col, row);
                    if (_cells[col, row].Kind == CellKind.Torch && !TorchRules.TryGetFace(this, pos, out _))
                    {
                        AddError(pos, $"torch '{LevelSymbols.Torch}' has no flat floor to its south or west.");
                    }
                }
            }
        }
    }
}
