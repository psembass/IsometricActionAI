using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>Which box a wall piece is (design.md decision 3a).</summary>
    public enum WallPieceKind
    {
        /// <summary>A thin slab against a floor next to the cell.</summary>
        Slab,

        /// <summary>A thin post in a corner where floor touches the cell only diagonally.</summary>
        Post,
    }

    /// <summary>
    /// One box of a wall cell. A slab stands on <see cref="Side"/>; an east or west slab can be shortened at its south
    /// (<see cref="TrimSouth"/>) or north (<see cref="TrimNorth"/>) end, where the cell also has a slab on that side.
    /// A post stands in the corner toward (<see cref="CornerCol"/>, <see cref="CornerRow"/>), each -1 or 1.
    /// </summary>
    public readonly struct WallPiece
    {
        public readonly WallPieceKind Kind;
        public readonly GridDirection Side;
        public readonly int CornerCol;
        public readonly int CornerRow;
        public readonly bool TrimSouth;
        public readonly bool TrimNorth;

        private WallPiece(WallPieceKind kind, GridDirection side, int cornerCol, int cornerRow, bool trimSouth, bool trimNorth)
        {
            Kind = kind;
            Side = side;
            CornerCol = cornerCol;
            CornerRow = cornerRow;
            TrimSouth = trimSouth;
            TrimNorth = trimNorth;
        }

        public static WallPiece Slab(GridDirection side, bool trimSouth = false, bool trimNorth = false) =>
            new WallPiece(WallPieceKind.Slab, side, 0, 0, trimSouth, trimNorth);

        public static WallPiece Post(int cornerCol, int cornerRow) =>
            new WallPiece(WallPieceKind.Post, GridDirection.North, cornerCol, cornerRow, false, false);

        public override string ToString() =>
            Kind == WallPieceKind.Slab ? $"Slab {Side}{(TrimSouth ? " -S" : "")}{(TrimNorth ? " -N" : "")}" : $"Post ({CornerCol}, {CornerRow})";
    }

    /// <summary>
    /// The thin boxes a wall cell is drawn with (design.md decision 3a), and where in the cell they stand. Looks only at
    /// the grid, so it is the same in tests and in the builder. Colliders are separate and fill the whole cell.
    /// </summary>
    public static class WallPieceRule
    {
        /// <summary>
        /// The pieces of the wall or torch cell at <paramref name="pos"/>:
        /// <list type="bullet">
        /// <item>A slab on every side whose direct neighbour is walkable. East and west slabs are shortened where the
        /// cell also has a south or north slab, so slabs never overlap.</item>
        /// <item>A post in every corner whose diagonal neighbour is walkable while both direct neighbours beside it are
        /// not: a room's outer corner.</item>
        /// </list>
        /// A cell with no walkable neighbour, a pillar or a non-wall cell has no pieces.
        /// </summary>
        public static List<WallPiece> Pieces(LevelGrid grid, GridPos pos)
        {
            var pieces = new List<WallPiece>();
            CellKind kind = grid[pos].Kind;
            if (kind != CellKind.Wall && kind != CellKind.Torch)
            {
                return pieces;
            }

            bool north = grid[pos.Step(GridDirection.North)].IsWalkable;
            bool south = grid[pos.Step(GridDirection.South)].IsWalkable;
            bool east = grid[pos.Step(GridDirection.East)].IsWalkable;
            bool west = grid[pos.Step(GridDirection.West)].IsWalkable;

            if (north)
            {
                pieces.Add(WallPiece.Slab(GridDirection.North));
            }

            if (south)
            {
                pieces.Add(WallPiece.Slab(GridDirection.South));
            }

            if (east)
            {
                pieces.Add(WallPiece.Slab(GridDirection.East, south, north));
            }

            if (west)
            {
                pieces.Add(WallPiece.Slab(GridDirection.West, south, north));
            }

            for (int dRow = -1; dRow <= 1; dRow += 2)
            {
                for (int dCol = -1; dCol <= 1; dCol += 2)
                {
                    bool besideCol = dCol > 0 ? east : west;
                    bool besideRow = dRow > 0 ? north : south;
                    if (!besideCol && !besideRow && grid[new GridPos(pos.Col + dCol, pos.Row + dRow)].IsWalkable)
                    {
                        pieces.Add(WallPiece.Post(dCol, dRow));
                    }
                }
            }

            return pieces;
        }

        /// <summary>
        /// Where the piece stands on the ground plane: <paramref name="offset"/> is its centre relative to the cell
        /// centre (x east, y north), <paramref name="size"/> its extent along x and y. A slab spans its side of the cell,
        /// less the trimmed ends, and is <see cref="LevelMetrics.WallThickness"/> deep; a post is that thick both ways.
        /// </summary>
        public static void Footprint(WallPiece piece, LevelMetrics metrics, out Vector2 offset, out Vector2 size)
        {
            float half = metrics.CellSize * 0.5f;
            float thick = metrics.WallThickness;
            float inset = half - thick * 0.5f;
            if (piece.Kind == WallPieceKind.Post)
            {
                offset = new Vector2(piece.CornerCol, piece.CornerRow) * inset;
                size = new Vector2(thick, thick);
                return;
            }

            GridDirections.Offset(piece.Side, out int dCol, out int dRow);
            if (GridDirections.IsNorthSouth(piece.Side))
            {
                offset = new Vector2(0f, dRow * inset);
                size = new Vector2(metrics.CellSize, thick);
                return;
            }

            float low = -half + (piece.TrimSouth ? thick : 0f);
            float high = half - (piece.TrimNorth ? thick : 0f);
            offset = new Vector2(dCol * inset, (low + high) * 0.5f);
            size = new Vector2(thick, high - low);
        }
    }
}
