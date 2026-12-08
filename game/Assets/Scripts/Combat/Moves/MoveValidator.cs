namespace Game.Combat.Moves
{
    /// <summary>
    /// Checks the move-timing "Invalid move data is rejected" requirement. What a rejected move disables
    /// is decided by the capability that owns it (player combo, enemy swing).
    /// </summary>
    public static class MoveValidator
    {
        /// <summary>Returns null when the move is valid, otherwise an error naming the move and the field.</summary>
        public static string Validate(string name, MoveData move)
        {
            if (move == null)
            {
                return $"{name} has no move data.";
            }

            if (move.startupFrames < 0)
            {
                return $"{name}.startupFrames must not be negative (was {move.startupFrames}).";
            }

            if (move.activeFrames < 0)
            {
                return $"{name}.activeFrames must not be negative (was {move.activeFrames}).";
            }

            if (move.recoveryFrames < 0)
            {
                return $"{name}.recoveryFrames must not be negative (was {move.recoveryFrames}).";
            }

            if (move.startupFrames == 0)
            {
                return $"{name}.startupFrames must be at least 1 (was 0).";
            }

            if (move.recoveryFrames == 0)
            {
                return $"{name}.recoveryFrames must be at least 1 (was 0).";
            }

            if (move.hitstopFrames < 0)
            {
                return $"{name}.hitstopFrames must not be negative (was {move.hitstopFrames}).";
            }

            bool hasHit = MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindow firstHit);
            if (hasHit && move.activeFrames == 0)
            {
                return $"{name}.activeFrames must be at least 1 when the move has a Hit window (was 0).";
            }

            int total = move.TotalFrames;
            int windowCount = move.windows?.Count ?? 0;
            for (int i = 0; i < windowCount; i++)
            {
                string error = ValidateWindow(name, move, i, total);
                if (error != null)
                {
                    return error;
                }
            }

            if (hasHit && firstHit.startFrame != move.ActiveStartFrame)
            {
                return $"{name}.windows (Hit) first Hit window startFrame ({firstHit.startFrame}) must be the first active frame ({move.ActiveStartFrame}).";
            }

            return null;
        }

        private static string ValidateWindow(string name, MoveData move, int index, int total)
        {
            MoveWindow window = move.windows[index];
            string prefix = $"{name}.windows[{index}] ({window.type})";

            if (window.startFrame < 0)
            {
                return $"{prefix} {window.type} window startFrame must not be negative (was {window.startFrame}).";
            }

            if (window.startFrame > window.endFrame)
            {
                return $"{prefix} {window.type} window startFrame ({window.startFrame}) must not be after its endFrame ({window.endFrame}).";
            }

            if (window.endFrame > total)
            {
                return $"{prefix} {window.type} window endFrame ({window.endFrame}) must not be after the move's last frame ({total}).";
            }

            if (window.type == MoveWindowType.Hit)
            {
                if (window.startFrame < move.ActiveStartFrame)
                {
                    return $"{prefix} Hit window startFrame ({window.startFrame}) must not be before the active phase start ({move.ActiveStartFrame}).";
                }

                if (window.endFrame > move.ActiveEndFrame)
                {
                    return $"{prefix} Hit window endFrame ({window.endFrame}) must not be after the active phase end ({move.ActiveEndFrame}).";
                }
            }

            return null;
        }
    }
}
