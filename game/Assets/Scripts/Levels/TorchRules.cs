namespace Game.Levels
{
    /// <summary>Where a torch column hangs its torch (design.md decision 10).</summary>
    public static class TorchRules
    {
        /// <summary>
        /// The face of the torch column that points to its floor: south if the cell south of it is flat floor,
        /// otherwise west if the cell west of it is. False if neither is.
        /// </summary>
        public static bool TryGetFace(LevelGrid grid, GridPos pos, out GridDirection face)
        {
            if (grid[pos.Step(GridDirection.South)].IsFlatFloor)
            {
                face = GridDirection.South;
                return true;
            }

            if (grid[pos.Step(GridDirection.West)].IsFlatFloor)
            {
                face = GridDirection.West;
                return true;
            }

            face = default;
            return false;
        }
    }
}
