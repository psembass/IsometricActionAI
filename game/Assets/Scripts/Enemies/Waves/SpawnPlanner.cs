using System;
using System.Collections.Generic;

namespace Game.Enemies.Waves
{
    /// <summary>A spawn point as the planner sees it. <see cref="SourceIndex"/> is its position in the scene's array.</summary>
    public readonly struct SpawnPointInfo
    {
        public SpawnPointInfo(int sourceIndex, string id, float spreadRadius)
        {
            SourceIndex = sourceIndex;
            Id = id;
            SpreadRadius = spreadRadius;
        }

        public int SourceIndex { get; }
        public string Id { get; }
        public float SpreadRadius { get; }
    }

    /// <summary>
    /// The usable spawn points of a scene. A blank ID or a repeated ID is reported and the point is ignored
    /// (the first point with an ID, in order, wins).
    /// </summary>
    public sealed class SpawnPointSet
    {
        private readonly Dictionary<string, SpawnPointInfo> byId = new Dictionary<string, SpawnPointInfo>(StringComparer.Ordinal);
        private readonly List<string> idsByOrdinal = new List<string>();

        public SpawnPointSet(IReadOnlyList<SpawnPointInfo> points, List<string> errors)
        {
            foreach (SpawnPointInfo point in points)
            {
                if (string.IsNullOrWhiteSpace(point.Id))
                {
                    errors.Add($"Spawn point #{point.SourceIndex + 1} has no ID; ignored.");
                }
                else if (byId.ContainsKey(point.Id))
                {
                    errors.Add($"Duplicate spawn point ID '{point.Id}' (spawn point #{point.SourceIndex + 1}); only the first one is used.");
                }
                else
                {
                    byId.Add(point.Id, new SpawnPointInfo(point.SourceIndex, point.Id, Math.Max(0f, point.SpreadRadius)));
                    idsByOrdinal.Add(point.Id);
                }
            }

            idsByOrdinal.Sort(StringComparer.Ordinal);
        }

        public int Count => byId.Count;

        /// <summary>Every usable ID ordered by ordinal comparison.</summary>
        public IReadOnlyList<string> IdsByOrdinal => idsByOrdinal;

        public bool TryGet(string id, out SpawnPointInfo point)
        {
            if (id == null)
            {
                point = default;
                return false;
            }

            return byId.TryGetValue(id, out point);
        }
    }

    /// <summary>One enemy to spawn: which prefab, at which point, and the offset from that point on the ground plane.</summary>
    public readonly struct SpawnSlot
    {
        public SpawnSlot(int prefabKey, string pointId, float offsetX, float offsetZ)
        {
            PrefabKey = prefabKey;
            PointId = pointId;
            OffsetX = offsetX;
            OffsetZ = offsetZ;
        }

        public int PrefabKey { get; }
        public string PointId { get; }
        public float OffsetX { get; }
        public float OffsetZ { get; }
    }

    /// <summary>
    /// Decides where each enemy of a wave appears. Entries use their listed points in turn (an empty list means
    /// every point ordered by ID); enemies sharing a point in the wave are spread evenly on its radius circle.
    /// </summary>
    public static class SpawnPlanner
    {
        public static List<SpawnSlot> PlanWave(
            int waveNumber,
            IReadOnlyList<WaveEntryPlan> entries,
            SpawnPointSet points,
            List<string> errors)
        {
            var assigned = new List<(int prefabKey, string pointId)>();

            foreach (WaveEntryPlan entry in entries)
            {
                IReadOnlyList<string> ids = UsableIds(waveNumber, entry, points, errors);
                if (ids.Count == 0)
                {
                    errors.Add($"Wave {waveNumber}, entry {entry.EntryNumber}: no usable spawn point; entry skipped.");
                    continue;
                }

                for (int i = 0; i < entry.Count; i++)
                {
                    assigned.Add((entry.PrefabKey, ids[i % ids.Count]));
                }
            }

            return Spread(assigned, points);
        }

        private static IReadOnlyList<string> UsableIds(int waveNumber, WaveEntryPlan entry, SpawnPointSet points, List<string> errors)
        {
            if (entry.PointIds.Length == 0)
            {
                return points.IdsByOrdinal;
            }

            var usable = new List<string>(entry.PointIds.Length);
            foreach (string id in entry.PointIds)
            {
                if (points.TryGet(id, out _))
                {
                    usable.Add(id);
                }
                else
                {
                    errors.Add($"Wave {waveNumber}, entry {entry.EntryNumber}: spawn point '{id}' does not exist; ignored.");
                }
            }

            return usable;
        }

        private static List<SpawnSlot> Spread(List<(int prefabKey, string pointId)> assigned, SpawnPointSet points)
        {
            var perPoint = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach ((int _, string pointId) in assigned)
            {
                perPoint[pointId] = perPoint.TryGetValue(pointId, out int n) ? n + 1 : 1;
            }

            var placed = new Dictionary<string, int>(StringComparer.Ordinal);
            var slots = new List<SpawnSlot>(assigned.Count);
            foreach ((int prefabKey, string pointId) in assigned)
            {
                int total = perPoint[pointId];
                int index = placed.TryGetValue(pointId, out int p) ? p : 0;
                placed[pointId] = index + 1;

                points.TryGet(pointId, out SpawnPointInfo point);
                if (total == 1 || point.SpreadRadius <= 0f)
                {
                    slots.Add(new SpawnSlot(prefabKey, pointId, 0f, 0f));
                    continue;
                }

                double angle = 2.0 * Math.PI * index / total;
                slots.Add(new SpawnSlot(
                    prefabKey,
                    pointId,
                    (float)(Math.Cos(angle) * point.SpreadRadius),
                    (float)(Math.Sin(angle) * point.SpreadRadius)));
            }

            return slots;
        }
    }
}
