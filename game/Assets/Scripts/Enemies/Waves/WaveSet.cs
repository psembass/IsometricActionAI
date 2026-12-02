using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies.Waves
{
    /// <summary>One enemy type in a wave: the prefab, how many, and which spawn points it may use.</summary>
    [Serializable]
    public sealed class WaveEntry
    {
        [Tooltip("Enemy prefab. Needs a HealthComponent.")]
        public GameObject prefab;

        [Tooltip("How many of this enemy appear. Must be at least 1.")]
        public int count = 1;

        [Tooltip("IDs of the spawn points to use, in turn. Empty means every spawn point in the scene, ordered by ID.")]
        public string[] spawnPointIds = new string[0];

        public WaveEntry() { }

        public WaveEntry(GameObject prefab, int count, params string[] spawnPointIds)
        {
            this.prefab = prefab;
            this.count = count;
            this.spawnPointIds = spawnPointIds ?? new string[0];
        }
    }

    /// <summary>A group of entries that appear together.</summary>
    [Serializable]
    public sealed class Wave
    {
        public List<WaveEntry> entries = new List<WaveEntry>();

        public Wave() { }

        public Wave(params WaveEntry[] entries)
        {
            this.entries = new List<WaveEntry>(entries);
        }
    }

    /// <summary>
    /// Designer-editable list of waves plus the two delays (Assets/Data/Waves). Converts to an engine-free
    /// <see cref="WavePlan"/>; all rules live in the plain C# classes.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Wave Set", fileName = "WaveSet")]
    public sealed class WaveSet : ScriptableObject
    {
        [Tooltip("Seconds between the start of Play mode and wave 1.")]
        [SerializeField, Min(0f)] private float firstWaveDelay = 2f;

        [Tooltip("Seconds between a wave being cleared and the next wave starting.")]
        [SerializeField, Min(0f)] private float betweenWaveDelay = 3f;

        [SerializeField] private List<Wave> waves = new List<Wave>();

        public int WaveCount => waves.Count;

        /// <summary>Replaces the contents. For tests and tools; designers edit the asset in the Inspector.</summary>
        public void Configure(float firstDelay, float betweenDelay, IEnumerable<Wave> newWaves)
        {
            firstWaveDelay = firstDelay;
            betweenWaveDelay = betweenDelay;
            waves = new List<Wave>(newWaves);
        }

        /// <summary>
        /// Builds the plan. Distinct prefabs get integer keys, listed in <paramref name="prefabs"/> by key.
        /// A missing prefab or one without a <see cref="HealthComponent"/> gets no key and a problem text.
        /// Call at setup time only (uses GetComponent).
        /// </summary>
        public WavePlan ToPlan(out List<GameObject> prefabs)
        {
            prefabs = new List<GameObject>();
            var keys = new Dictionary<GameObject, int>();
            var planWaves = new List<IReadOnlyList<WaveEntryPlan>>(waves.Count);

            foreach (Wave wave in waves)
            {
                var entries = new List<WaveEntryPlan>();
                List<WaveEntry> source = wave?.entries ?? new List<WaveEntry>();
                for (int e = 0; e < source.Count; e++)
                {
                    WaveEntry entry = source[e];
                    if (entry == null)
                    {
                        entries.Add(new WaveEntryPlan(e + 1, WaveEntryPlan.NoPrefab, "is missing", 0, null));
                        continue;
                    }

                    int key = WaveEntryPlan.NoPrefab;
                    string problem = null;
                    if (entry.prefab == null)
                    {
                        problem = "is missing";
                    }
                    else if (entry.prefab.GetComponent<HealthComponent>() == null)
                    {
                        problem = $"'{entry.prefab.name}' has no {nameof(HealthComponent)}";
                    }
                    else if (!keys.TryGetValue(entry.prefab, out key))
                    {
                        key = prefabs.Count;
                        prefabs.Add(entry.prefab);
                        keys.Add(entry.prefab, key);
                    }

                    entries.Add(new WaveEntryPlan(e + 1, key, problem, entry.count, entry.spawnPointIds));
                }

                planWaves.Add(entries);
            }

            return new WavePlan(firstWaveDelay, betweenWaveDelay, planWaves);
        }
    }
}
