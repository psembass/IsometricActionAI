using System.Collections.Generic;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// One entry of a wave with no engine types: a prefab key, a count and the spawn point IDs it may use.
    /// <see cref="EntryNumber"/> is the entry's 1-based position in the authored wave, kept so error messages
    /// still name the right entry after invalid entries are dropped.
    /// </summary>
    public readonly struct WaveEntryPlan
    {
        public const int NoPrefab = -1;

        public WaveEntryPlan(int entryNumber, int prefabKey, string prefabProblem, int count, string[] pointIds)
        {
            EntryNumber = entryNumber;
            PrefabKey = prefabKey;
            PrefabProblem = prefabProblem;
            Count = count;
            PointIds = pointIds ?? new string[0];
        }

        public int EntryNumber { get; }

        /// <summary>Index into the adapter's prefab table, or <see cref="NoPrefab"/>.</summary>
        public int PrefabKey { get; }

        /// <summary>Why the prefab is unusable (missing, no health), or null when it is fine.</summary>
        public string PrefabProblem { get; }

        public int Count { get; }

        /// <summary>Spawn point IDs in use order. Empty means every spawn point.</summary>
        public string[] PointIds { get; }
    }

    /// <summary>
    /// Immutable snapshot of a wave set: two delays and the entries of each wave.
    /// <see cref="Sanitize"/> reports invalid data and returns a plan with only valid entries.
    /// </summary>
    public sealed class WavePlan
    {
        public WavePlan(float firstWaveDelay, float betweenWaveDelay, IReadOnlyList<IReadOnlyList<WaveEntryPlan>> waves)
        {
            FirstWaveDelay = firstWaveDelay;
            BetweenWaveDelay = betweenWaveDelay;
            Waves = waves ?? new List<IReadOnlyList<WaveEntryPlan>>();
        }

        public float FirstWaveDelay { get; }
        public float BetweenWaveDelay { get; }
        public IReadOnlyList<IReadOnlyList<WaveEntryPlan>> Waves { get; }

        /// <summary>
        /// Clamps negative delays to 0 and drops entries with a bad prefab or a count below 1.
        /// Every problem is added to <paramref name="errors"/>, naming the wave, the entry and the field.
        /// Waves are never dropped (a wave left empty clears as soon as it starts).
        /// </summary>
        public WavePlan Sanitize(List<string> errors)
        {
            float first = FirstWaveDelay;
            if (first < 0f)
            {
                errors.Add($"firstWaveDelay is negative ({first}); using 0.");
                first = 0f;
            }

            float between = BetweenWaveDelay;
            if (between < 0f)
            {
                errors.Add($"betweenWaveDelay is negative ({between}); using 0.");
                between = 0f;
            }

            var waves = new List<IReadOnlyList<WaveEntryPlan>>(Waves.Count);
            for (int w = 0; w < Waves.Count; w++)
            {
                var kept = new List<WaveEntryPlan>();
                foreach (WaveEntryPlan entry in Waves[w])
                {
                    bool valid = true;
                    if (entry.PrefabProblem != null)
                    {
                        errors.Add($"Wave {w + 1}, entry {entry.EntryNumber}: prefab {entry.PrefabProblem}; entry skipped.");
                        valid = false;
                    }

                    if (entry.Count < 1)
                    {
                        errors.Add($"Wave {w + 1}, entry {entry.EntryNumber}: count is {entry.Count}, must be at least 1; entry skipped.");
                        valid = false;
                    }

                    if (valid)
                    {
                        kept.Add(entry);
                    }
                }

                waves.Add(kept);
            }

            return new WavePlan(first, between, waves);
        }
    }
}
