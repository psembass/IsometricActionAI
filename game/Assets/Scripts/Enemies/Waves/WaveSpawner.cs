using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// Thin scene adapter over <see cref="WaveSequence"/> and <see cref="SpawnPlanner"/>. Builds the plan once in Awake,
    /// ticks the sequence in Update, and turns planned slots into NavMesh-placed prefab instances. All rules live in
    /// the plain C# classes.
    /// </summary>
    public sealed class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private WaveSet waveSet;

        [Tooltip("Spawn points of this scene. Wave entries refer to them by ID.")]
        [SerializeField] private SpawnPoint[] spawnPoints = new SpawnPoint[0];

        [Tooltip("Metres. How far from a planned position the NavMesh is searched for a standing spot.")]
        [SerializeField, Min(0.1f)] private float navMeshSampleDistance = 2f;

        [Tooltip("Optional parent for spawned enemies.")]
        [SerializeField] private Transform enemyParent;

        [SerializeField] private UnityEvent<int, int> onWaveStarted;
        [SerializeField] private UnityEvent<int> onWaveCleared;
        [SerializeField] private UnityEvent onAllWavesCleared;

        private WaveSequence sequence;
        private List<GameObject> prefabs;
        private List<List<SpawnSlot>> slotsByWave;
        private readonly Dictionary<string, SpawnPoint> pointsById = new Dictionary<string, SpawnPoint>(StringComparer.Ordinal);
        private bool stopped;

        public event Action<int, int> WaveStarted;
        public event Action<int> WaveCleared;
        public event Action AllWavesCleared;

        /// <summary>The running or last started wave, from 1; 0 before wave 1 starts.</summary>
        public int CurrentWave => sequence?.CurrentWave ?? 0;

        /// <summary>Number of waves in the wave set (0 when the setup is invalid).</summary>
        public int TotalWaves => sequence?.TotalWaves ?? 0;

        private void Awake()
        {
            sequence = BuildSequence();
            sequence.WaveStarted += HandleWaveStarted;
            sequence.WaveCleared += HandleWaveCleared;
            sequence.AllCleared += HandleAllCleared;
        }

        private void Update()
        {
            sequence.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            stopped = true;
        }

        private void OnApplicationQuit()
        {
            stopped = true;
        }

        private WaveSequence BuildSequence()
        {
            if (waveSet == null)
            {
                LogError($"has no {nameof(WaveSet)} assigned; no waves will spawn.");
                return WaveSequence.CreateDisabled();
            }

            WavePlan raw = waveSet.ToPlan(out prefabs);
            if (raw.Waves.Count == 0)
            {
                LogError($"'{waveSet.name}' has no waves; no waves will spawn.");
                return WaveSequence.CreateDisabled();
            }

            var errors = new List<string>();
            var infos = new List<SpawnPointInfo>(spawnPoints.Length);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] != null)
                {
                    infos.Add(new SpawnPointInfo(i, spawnPoints[i].Id, spawnPoints[i].SpreadRadius));
                }
            }

            var points = new SpawnPointSet(infos, errors);
            if (points.Count == 0)
            {
                Report(errors);
                LogError("has no usable spawn points; no waves will spawn.");
                return WaveSequence.CreateDisabled(raw.Waves.Count);
            }

            foreach (string id in points.IdsByOrdinal)
            {
                points.TryGet(id, out SpawnPointInfo info);
                pointsById.Add(id, spawnPoints[info.SourceIndex]);
            }

            WavePlan plan = raw.Sanitize(errors);
            slotsByWave = new List<List<SpawnSlot>>(plan.Waves.Count);
            for (int w = 0; w < plan.Waves.Count; w++)
            {
                slotsByWave.Add(SpawnPlanner.PlanWave(w + 1, plan.Waves[w], points, errors));
            }

            Report(errors);
            return new WaveSequence(plan.Waves.Count, plan.FirstWaveDelay, plan.BetweenWaveDelay, SpawnWave);
        }

        private int SpawnWave(int waveIndex)
        {
            int spawned = 0;
            foreach (SpawnSlot slot in slotsByWave[waveIndex])
            {
                if (TrySpawn(slot, waveIndex + 1))
                {
                    spawned++;
                }
            }

            return spawned;
        }

        private bool TrySpawn(SpawnSlot slot, int waveNumber)
        {
            SpawnPoint point = pointsById[slot.PointId];
            Vector3 wanted = point.transform.position + new Vector3(slot.OffsetX, 0f, slot.OffsetZ);
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                LogError($"wave {waveNumber}: no NavMesh within {navMeshSampleDistance} m of spawn point '{slot.PointId}'; enemy skipped.");
                return false;
            }

            GameObject instance = Instantiate(prefabs[slot.PrefabKey], hit.position, point.transform.rotation, enemyParent);
            var health = instance.GetComponent<HealthComponent>();
            instance.AddComponent<SpawnedEnemyTracker>().Init(health, HandleEnemyGone);
            return true;
        }

        private void HandleEnemyGone()
        {
            if (!stopped)
            {
                sequence.NotifyEnemyGone();
            }
        }

        private void HandleWaveStarted(int number, int total)
        {
            Debug.Log($"{nameof(WaveSpawner)} '{name}': wave {number} of {total} started.", this);
            WaveStarted?.Invoke(number, total);
            onWaveStarted?.Invoke(number, total);
        }

        private void HandleWaveCleared(int number)
        {
            Debug.Log($"{nameof(WaveSpawner)} '{name}': wave {number} cleared.", this);
            WaveCleared?.Invoke(number);
            onWaveCleared?.Invoke(number);
        }

        private void HandleAllCleared()
        {
            Debug.Log($"{nameof(WaveSpawner)} '{name}': all waves cleared.", this);
            AllWavesCleared?.Invoke();
            onAllWavesCleared?.Invoke();
        }

        private void Report(List<string> errors)
        {
            foreach (string error in errors)
            {
                LogError(error);
            }

            errors.Clear();
        }

        private void LogError(string message) =>
            Debug.LogError($"{nameof(WaveSpawner)} '{name}': {message}", this);
    }
}
