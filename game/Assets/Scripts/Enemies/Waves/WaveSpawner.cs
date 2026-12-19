using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Visuals;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// Thin scene adapter over <see cref="WaveSequence"/>, <see cref="SpawnPlanner"/> and <see cref="SummonQueue{T}"/>.
    /// Builds the plan once in Awake, ticks the sequence in Update, and turns planned slots into NavMesh-placed prefab
    /// instances. With a summon configured, a wave start places a <see cref="SummonCircle"/> at each enemy's spot and
    /// the enemies are created when the summon time has passed. All rules live in the plain C# classes.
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

        [Tooltip("Summon circle and timing. Empty = enemies appear at once with no circle (logs an error).")]
        [SerializeField] private SummonConfig summonConfig;

        [SerializeField] private UnityEvent<int, int> onWaveStarted;
        [SerializeField] private UnityEvent<int> onWaveCleared;
        [SerializeField] private UnityEvent onAllWavesCleared;

        private WaveSequence sequence;
        private List<GameObject> prefabs;
        private List<List<SpawnSlot>> slotsByWave;
        private readonly Dictionary<string, SpawnPoint> pointsById = new Dictionary<string, SpawnPoint>(StringComparer.Ordinal);
        private bool stopped;

        private struct PendingSpawn
        {
            public int PrefabKey;
            public Vector3 Position;
            public Quaternion Rotation;
            public SummonCircle Circle;
        }

        private readonly SummonQueue<PendingSpawn> summonQueue = new SummonQueue<PendingSpawn>();
        private readonly List<PendingSpawn> waveSpawns = new List<PendingSpawn>();
        private readonly List<PendingSpawn> releasedSpawns = new List<PendingSpawn>();
        private SummonTimings summon;
        private bool summoning;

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
            if (!sequence.IsDisabled)
            {
                BuildSummon();
            }

            sequence.WaveStarted += HandleWaveStarted;
            sequence.WaveCleared += HandleWaveCleared;
            sequence.AllCleared += HandleAllCleared;
        }

        private void Update()
        {
            // The queue ticks first, so a batch queued by this frame's wave start does not lose this frame's time.
            releasedSpawns.Clear();
            summonQueue.Tick(Time.deltaTime, releasedSpawns);
            foreach (PendingSpawn pending in releasedSpawns)
            {
                Spawn(pending);
            }

            sequence.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            stopped = true;
            releasedSpawns.Clear();
            summonQueue.Clear(releasedSpawns);
            foreach (PendingSpawn pending in releasedSpawns)
            {
                if (pending.Circle != null)
                {
                    Destroy(pending.Circle.gameObject);
                }
            }

            releasedSpawns.Clear();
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

        private void BuildSummon()
        {
            if (summonConfig == null)
            {
                LogError($"has no {nameof(SummonConfig)} assigned; enemies spawn without a summon.");
                return;
            }

            var errors = new List<string>();
            summon = summonConfig.ToTimings().Sanitize(summonConfig.CirclePrefab != null, errors, out summoning);
            Report(errors);
        }

        private int SpawnWave(int waveIndex)
        {
            waveSpawns.Clear();
            foreach (SpawnSlot slot in slotsByWave[waveIndex])
            {
                if (TryPlace(slot, waveIndex + 1, out PendingSpawn pending))
                {
                    waveSpawns.Add(pending);
                }
            }

            if (summoning && summon.SummonTime > 0f)
            {
                summonQueue.Enqueue(waveSpawns, summon.SummonTime);
            }
            else
            {
                foreach (PendingSpawn pending in waveSpawns)
                {
                    Spawn(pending);
                }
            }

            int count = waveSpawns.Count;
            waveSpawns.Clear();
            return count;
        }

        /// <summary>Finds the slot's standing spot and, when summoning, puts its circle down.</summary>
        private bool TryPlace(SpawnSlot slot, int waveNumber, out PendingSpawn pending)
        {
            pending = default;
            SpawnPoint point = pointsById[slot.PointId];
            Vector3 wanted = point.transform.position + new Vector3(slot.OffsetX, 0f, slot.OffsetZ);
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                LogError($"wave {waveNumber}: no NavMesh within {navMeshSampleDistance} m of spawn point '{slot.PointId}'; enemy skipped.");
                return false;
            }

            pending.PrefabKey = slot.PrefabKey;
            pending.Position = hit.position;
            pending.Rotation = point.transform.rotation;
            if (summoning)
            {
                pending.Circle = Instantiate(summonConfig.CirclePrefab, hit.position, Quaternion.identity, enemyParent);
                pending.Circle.Begin(summon.SummonTime, summon.FadeTime, summon.CircleRadius);
            }

            return true;
        }

        private void Spawn(PendingSpawn pending)
        {
            GameObject instance = Instantiate(prefabs[pending.PrefabKey], pending.Position, pending.Rotation, enemyParent);
            var health = instance.GetComponent<HealthComponent>();
            instance.AddComponent<SpawnedEnemyTracker>().Init(health, HandleEnemyGone);
            if (pending.Circle != null)
            {
                pending.Circle.Release();
            }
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
