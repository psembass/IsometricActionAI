using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Wall heights from position (design.md decision 3): every wall rises <see cref="LevelMetrics.WallRise"/> above the
    /// highest walkable floor among its 8 neighbours, stairs counting as raised, so wall tops step only where the floor
    /// does. Walls that then hide the player fade around them (decision 15).
    /// </summary>
    public static class WallHeightRule
    {
        /// <summary>
        /// Top of the wall column at <paramref name="pos"/> above the ground floor. Pillars are always
        /// <see cref="LevelMetrics.PillarHeight"/>. A wall with no walkable neighbour gets the ground wall height.
        /// Non-wall cells return 0.
        /// </summary>
        public static float Height(LevelGrid grid, GridPos pos, LevelMetrics metrics)
        {
            CellKind kind = grid[pos].Kind;
            if (kind == CellKind.Pillar)
            {
                return metrics.PillarHeight;
            }

            if (kind != CellKind.Wall && kind != CellKind.Torch)
            {
                return 0f;
            }

            return HighestFloorAround(grid, pos, metrics) + metrics.WallRise;
        }

        /// <summary>
        /// Top of the collider over a wall or pillar column: <see cref="LevelMetrics.ColliderRise"/> above the highest
        /// walkable floor next to it (8 neighbours, stairs as raised), and never below the visual top.
        /// </summary>
        public static float ColliderTop(LevelGrid grid, GridPos pos, LevelMetrics metrics)
        {
            return Mathf.Max(HighestFloorAround(grid, pos, metrics) + metrics.ColliderRise, Height(grid, pos, metrics));
        }

        /// <summary>The highest walkable floor among the 8 neighbours (stairs as raised), or 0 when there is none.</summary>
        private static float HighestFloorAround(LevelGrid grid, GridPos pos, LevelMetrics metrics)
        {
            float highestFloor = 0f;
            for (int dRow = -1; dRow <= 1; dRow++)
            {
                for (int dCol = -1; dCol <= 1; dCol++)
                {
                    var neighbour = new GridPos(pos.Col + dCol, pos.Row + dRow);
                    if ((dCol != 0 || dRow != 0) && grid[neighbour].IsWalkable)
                    {
                        highestFloor = Mathf.Max(highestFloor, grid.LevelHeight(neighbour, metrics));
                    }
                }
            }

            return highestFloor;
        }

        /// <summary>
        /// How a column of the given height is stacked from kit blocks: full blocks of <paramref name="blockHeight"/>,
        /// then one half block if at least half a block is left.
        /// </summary>
        public static void Stack(float height, float blockHeight, out int fullBlocks, out bool halfBlock)
        {
            const float epsilon = 0.001f;
            fullBlocks = Mathf.FloorToInt((height + epsilon) / blockHeight);
            float rest = height - fullBlocks * blockHeight;
            halfBlock = rest + epsilon >= blockHeight * 0.5f;
        }
    }
}
