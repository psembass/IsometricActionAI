using System;

namespace Game.Levels
{
    /// <summary>What a layout cell holds. Gate and start cells are floor cells with an extra tag on <see cref="LevelCell"/>.</summary>
    public enum CellKind
    {
        Void,
        Ground,
        Raised,
        Wall,
        Torch,
        Pillar,
        Stair,
    }

    /// <summary>Grid directions. North is +row (+Z in the world), east is +col (+X).</summary>
    public enum GridDirection
    {
        North,
        East,
        South,
        West,
    }

    /// <summary>A cell position: column from the west edge, row from the south edge (both from 0).</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int Col;
        public readonly int Row;

        public GridPos(int col, int row)
        {
            Col = col;
            Row = row;
        }

        public GridPos Step(GridDirection direction, int cells = 1)
        {
            GridDirections.Offset(direction, out int dCol, out int dRow);
            return new GridPos(Col + dCol * cells, Row + dRow * cells);
        }

        public bool Equals(GridPos other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => (Col * 397) ^ Row;
        public override string ToString() => $"({Col}, {Row})";
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
    }

    public static class GridDirections
    {
        public static readonly GridDirection[] All = { GridDirection.North, GridDirection.East, GridDirection.South, GridDirection.West };

        public static void Offset(GridDirection direction, out int dCol, out int dRow)
        {
            switch (direction)
            {
                case GridDirection.North: dCol = 0; dRow = 1; return;
                case GridDirection.East: dCol = 1; dRow = 0; return;
                case GridDirection.South: dCol = 0; dRow = -1; return;
                default: dCol = -1; dRow = 0; return;
            }
        }

        public static GridDirection Opposite(GridDirection direction) => (GridDirection)(((int)direction + 2) % 4);

        /// <summary>True for north and south: the direction runs along the rows' axis (world Z).</summary>
        public static bool IsNorthSouth(GridDirection direction) => direction == GridDirection.North || direction == GridDirection.South;

        /// <summary>Yaw in degrees that turns world +Z to face this direction.</summary>
        public static float Yaw(GridDirection direction) => (int)direction * 90f;
    }

    /// <summary>One parsed layout cell.</summary>
    public readonly struct LevelCell
    {
        public readonly CellKind Kind;
        public readonly char Symbol;

        /// <summary>For <see cref="CellKind.Stair"/>: the direction the stair climbs toward.</summary>
        public readonly GridDirection Climb;

        /// <summary>Gate ID for gate cells, otherwise null.</summary>
        public readonly string GateId;

        public LevelCell(CellKind kind, char symbol, GridDirection climb = GridDirection.North, string gateId = null)
        {
            Kind = kind;
            Symbol = symbol;
            Climb = climb;
            GateId = gateId;
        }

        public bool IsWalkable => Kind == CellKind.Ground || Kind == CellKind.Raised || Kind == CellKind.Stair;

        /// <summary>Wall-like columns: walls, torch walls and pillars.</summary>
        public bool IsSolid => Kind == CellKind.Wall || Kind == CellKind.Torch || Kind == CellKind.Pillar;

        /// <summary>A flat floor cell (ground or raised, gates and start included); stairs are not flat.</summary>
        public bool IsFlatFloor => Kind == CellKind.Ground || Kind == CellKind.Raised;

        public bool IsStart => Symbol == LevelSymbols.Start;
    }

    /// <summary>The layout characters (design.md decision 2).</summary>
    public static class LevelSymbols
    {
        public const char Void = ' ';
        public const char Ground = '.';
        public const char Raised = ':';
        public const char Wall = '#';
        public const char Torch = 't';
        public const char Pillar = 'P';
        public const char Start = 'S';
        public const char GateSouth = 's';
        public const char GateWest = 'w';
        public const char GateEast = 'e';
        public const char GateSanctum = 'n';
        public const char StairNorth = '^';
        public const char StairEast = '>';
        public const char StairSouth = 'v';
        public const char StairWest = '<';

        public const string GateHallSouth = "Hall_South";
        public const string GateHallWest = "Hall_West";
        public const string GateHallEast = "Hall_East";
        public const string GateSanctumId = "Sanctum";

        public static bool TryRead(char symbol, out LevelCell cell)
        {
            switch (symbol)
            {
                case Void: cell = new LevelCell(CellKind.Void, symbol); return true;
                case Ground: cell = new LevelCell(CellKind.Ground, symbol); return true;
                case Start: cell = new LevelCell(CellKind.Ground, symbol); return true;
                case Raised: cell = new LevelCell(CellKind.Raised, symbol); return true;
                case Wall: cell = new LevelCell(CellKind.Wall, symbol); return true;
                case Torch: cell = new LevelCell(CellKind.Torch, symbol); return true;
                case Pillar: cell = new LevelCell(CellKind.Pillar, symbol); return true;
                case GateSouth: cell = new LevelCell(CellKind.Ground, symbol, gateId: GateHallSouth); return true;
                case GateWest: cell = new LevelCell(CellKind.Ground, symbol, gateId: GateHallWest); return true;
                case GateEast: cell = new LevelCell(CellKind.Ground, symbol, gateId: GateHallEast); return true;
                case GateSanctum: cell = new LevelCell(CellKind.Raised, symbol, gateId: GateSanctumId); return true;
                case StairNorth: cell = new LevelCell(CellKind.Stair, symbol, GridDirection.North); return true;
                case StairEast: cell = new LevelCell(CellKind.Stair, symbol, GridDirection.East); return true;
                case StairSouth: cell = new LevelCell(CellKind.Stair, symbol, GridDirection.South); return true;
                case StairWest: cell = new LevelCell(CellKind.Stair, symbol, GridDirection.West); return true;
                default: cell = default; return false;
            }
        }
    }
}
