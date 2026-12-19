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

            bool hasHit = MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindowFrames firstHit);
            if (hasHit && move.activeFrames == 0)
            {
                return $"{name}.activeFrames must be at least 1 when the move has a Hit window (was 0).";
            }

            int windowCount = move.windows?.Count ?? 0;
            for (int i = 0; i < windowCount; i++)
            {
                string error = ValidateWindow(name, move, i);
                if (error != null)
                {
                    return error;
                }
            }

            if (hasHit && firstHit.startFrame != move.ActiveStartFrame)
            {
                return $"{name}.windows (Hit) first Hit window start (frame {firstHit.startFrame}) must be the first active frame ({move.ActiveStartFrame}).";
            }

            return null;
        }

        /// <summary>Returns null when the point's position is a number from 0 to 1, otherwise an error naming <paramref name="field"/>.</summary>
        public static string ValidatePoint(string field, MovePoint point)
        {
            return point.IsValid
                ? null
                : $"{field} position must be a number from 0 to 1 (was {point.at}).";
        }

        private static string ValidateWindow(string name, MoveData move, int index)
        {
            MoveWindow window = move.windows[index];
            string prefix = $"{name}.windows[{index}] ({window.type}) {window.type} window";

            string pointError = ValidatePoint($"{prefix} start", window.start) ?? ValidatePoint($"{prefix} end", window.end);
            if (pointError != null)
            {
                return pointError;
            }

            MoveWindowFrames frames = MoveTimeline.WindowFrames(move, window);
            if (frames.startFrame > frames.endFrame)
            {
                return $"{prefix} start (frame {frames.startFrame}) must not be after its end (frame {frames.endFrame}).";
            }

            if (window.type == MoveWindowType.Hit)
            {
                if (frames.startFrame < move.ActiveStartFrame)
                {
                    return $"{prefix} start (frame {frames.startFrame}) must not be before the active phase start ({move.ActiveStartFrame}).";
                }

                if (frames.endFrame > move.ActiveEndFrame)
                {
                    return $"{prefix} end (frame {frames.endFrame}) must not be after the active phase end ({move.ActiveEndFrame}).";
                }
            }

            return null;
        }
    }
}
