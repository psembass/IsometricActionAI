using System.Collections.Generic;
using UnityEngine;

namespace Game.Movement
{
    /// <summary>Immutable snapshot of one magnet's tuning (the dash's or the dash attack's), built from <see cref="MobilityConfig"/>.</summary>
    public sealed class DashMagnetSettings
    {
        public DashMagnetSettings(float coneHalfAngleDegrees, float range, float stopDistance, float extraReach = 0f)
        {
            ConeHalfAngleDegrees = coneHalfAngleDegrees;
            Range = range;
            StopDistance = stopDistance;
            ExtraReach = extraReach;
        }

        /// <summary>Degrees either side of the aim in which an enemy pulls. 0 turns the magnet off.</summary>
        public float ConeHalfAngleDegrees { get; }

        /// <summary>Meters from the player (centre to centre, on the ground plane) in which an enemy pulls. 0 turns the magnet off.</summary>
        public float Range { get; }

        /// <summary>Meters from the enemy's centre at which the movement stops: the player's attack range.</summary>
        public float StopDistance { get; }

        /// <summary>Meters the movement may run past what it had left, to reach the enemy. Used by the dash attack.</summary>
        public float ExtraReach { get; }

        /// <summary>True when the magnet can pull at all.</summary>
        public bool IsEnabled => ConeHalfAngleDegrees > 0f && Range > 0f;

        /// <summary>Returns null when valid, otherwise an error that names the offending field.</summary>
        public string Validate(string name)
        {
            if (!(ConeHalfAngleDegrees >= 0f) || ConeHalfAngleDegrees > 180f)
            {
                return $"{name} cone half angle must be between 0 and 180 degrees (was {ConeHalfAngleDegrees}).";
            }

            if (!(Range >= 0f))
            {
                return $"{name} range must not be negative (was {Range}).";
            }

            if (!(StopDistance >= 0f))
            {
                return $"{name} stop distance must not be negative (was {StopDistance}).";
            }

            if (!(ExtraReach >= 0f))
            {
                return $"{name} extra reach must not be negative (was {ExtraReach}).";
            }

            return null;
        }
    }

    /// <summary>Where a magnetised movement goes: a unit direction on the ground plane and the meters to cover along it.</summary>
    public readonly struct DashMagnetPlan
    {
        public readonly Vector3 Direction;
        public readonly float Distance;

        public DashMagnetPlan(Vector3 direction, float distance)
        {
            Direction = direction;
            Distance = distance;
        }
    }

    /// <summary>
    /// Plain C# rules of the dash magnet: which enemy a dash (or dash attack) pulls toward, and where the
    /// movement then goes and stops. All positions are compared on the ground plane. No Unity object is
    /// touched, so EditMode tests drive it directly.
    /// </summary>
    public static class DashMagnet
    {
        private const float Epsilon = 1e-4f;

        /// <summary>
        /// Picks the enemy the movement pulls toward: within <see cref="DashMagnetSettings.Range"/> of
        /// <paramref name="origin"/> and within the cone around <paramref name="aim"/>, the one closest to the aim
        /// line (nearest first on a tie). Returns -1 when none qualifies, the magnet is off or the aim is zero, so a
        /// dash away from every enemy, or with no input, stays a plain dodge.
        /// </summary>
        public static int SelectTarget(Vector3 origin, Vector3 aim, IReadOnlyList<Vector3> candidates, int count, DashMagnetSettings settings)
        {
            aim.y = 0f;
            if (settings == null || !settings.IsEnabled || candidates == null || aim.sqrMagnitude < Epsilon * Epsilon)
            {
                return -1;
            }

            aim.Normalize();
            float cosLimit = Mathf.Cos(settings.ConeHalfAngleDegrees * Mathf.Deg2Rad);
            int best = -1;
            float bestOffset = float.MaxValue;
            float bestDistance = float.MaxValue;
            int n = Mathf.Min(count, candidates.Count);
            for (int i = 0; i < n; i++)
            {
                Vector3 to = candidates[i] - origin;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > settings.Range)
                {
                    continue;
                }

                // An enemy right on top of the player is straight ahead whatever the aim.
                float along = distance > Epsilon ? Vector3.Dot(to, aim) / distance : 1f;
                if (along < cosLimit - Epsilon)
                {
                    continue;
                }

                // Distance from the aim line: |to| * sin(angle).
                float offset = distance * Mathf.Sqrt(Mathf.Max(0f, 1f - along * along));
                if (offset < bestOffset - Epsilon || (Mathf.Abs(offset - bestOffset) <= Epsilon && distance < bestDistance))
                {
                    best = i;
                    bestOffset = offset;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>
        /// Straight at <paramref name="target"/>, stopping <see cref="DashMagnetSettings.StopDistance"/> short of it:
        /// never more than <paramref name="maxDistance"/> plus the extra reach, never backwards. When the target
        /// overlaps the origin the direction is <paramref name="fallbackDirection"/> and the distance 0.
        /// </summary>
        public static DashMagnetPlan Plan(Vector3 origin, Vector3 target, float maxDistance, Vector3 fallbackDirection, DashMagnetSettings settings)
        {
            Vector3 to = target - origin;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance < Epsilon)
            {
                fallbackDirection.y = 0f;
                return new DashMagnetPlan(fallbackDirection.sqrMagnitude > Epsilon * Epsilon ? fallbackDirection.normalized : Vector3.forward, 0f);
            }

            float reach = Mathf.Max(0f, maxDistance) + (settings != null ? Mathf.Max(0f, settings.ExtraReach) : 0f);
            float stop = settings != null ? Mathf.Max(0f, settings.StopDistance) : 0f;
            float travel = Mathf.Clamp(distance - stop, 0f, reach);
            return new DashMagnetPlan(to / distance, travel);
        }
    }
}
