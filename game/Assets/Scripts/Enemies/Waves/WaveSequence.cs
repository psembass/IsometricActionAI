using System;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// Wave timing and clearing with no engine types. The adapter calls <see cref="Tick"/> every frame with the
    /// unpaused delta time and <see cref="NotifyEnemyGone"/> once per enemy that died or vanished.
    /// </summary>
    public sealed class WaveSequence
    {
        private enum State { WaitingForFirst, Running, Intermission, Finished, Disabled }

        private readonly int totalWaves;
        private readonly float firstWaveDelay;
        private readonly float betweenWaveDelay;
        private readonly Func<int, int> spawnWave;

        private State state;
        private float timer;
        private int alive;

        /// <param name="spawnWave">Spawns the wave with the given 0-based index and returns how many enemies it spawned.</param>
        public WaveSequence(int totalWaves, float firstWaveDelay, float betweenWaveDelay, Func<int, int> spawnWave)
        {
            this.totalWaves = totalWaves;
            this.firstWaveDelay = Math.Max(0f, firstWaveDelay);
            this.betweenWaveDelay = Math.Max(0f, betweenWaveDelay);
            this.spawnWave = spawnWave ?? throw new ArgumentNullException(nameof(spawnWave));
            state = totalWaves > 0 ? State.WaitingForFirst : State.Disabled;
        }

        /// <summary>A sequence that never spawns and never reports (no plan, no waves or no spawn points).</summary>
        public static WaveSequence CreateDisabled(int totalWaves = 0) =>
            new WaveSequence(totalWaves, 0f, 0f, _ => 0) { state = State.Disabled };

        /// <summary>Raised with (wave number from 1, total waves) when a wave starts.</summary>
        public event Action<int, int> WaveStarted;

        /// <summary>Raised with the wave number when its last enemy is gone.</summary>
        public event Action<int> WaveCleared;

        /// <summary>Raised once, after the last wave's <see cref="WaveCleared"/>.</summary>
        public event Action AllCleared;

        /// <summary>The running or last started wave, from 1; 0 before wave 1 starts.</summary>
        public int CurrentWave { get; private set; }

        public int TotalWaves => totalWaves;
        public bool IsFinished => state == State.Finished;
        public bool IsDisabled => state == State.Disabled;
        public int Alive => alive;

        public void Tick(float deltaTime)
        {
            switch (state)
            {
                case State.WaitingForFirst:
                    timer += deltaTime;
                    if (timer >= firstWaveDelay)
                    {
                        StartWave();
                    }
                    break;
                case State.Intermission:
                    timer += deltaTime;
                    if (timer >= betweenWaveDelay)
                    {
                        StartWave();
                    }
                    break;
            }
        }

        public void NotifyEnemyGone()
        {
            if (state != State.Running || alive <= 0)
            {
                return;
            }

            alive--;
            if (alive == 0)
            {
                ClearWave();
            }
        }

        private void StartWave()
        {
            CurrentWave++;
            state = State.Running;
            timer = 0f;
            WaveStarted?.Invoke(CurrentWave, totalWaves);

            alive = Math.Max(0, spawnWave(CurrentWave - 1));
            if (alive == 0)
            {
                ClearWave();
            }
        }

        private void ClearWave()
        {
            int number = CurrentWave;
            timer = 0f;
            if (number >= totalWaves)
            {
                state = State.Finished;
                WaveCleared?.Invoke(number);
                AllCleared?.Invoke();
            }
            else
            {
                state = State.Intermission;
                WaveCleared?.Invoke(number);
            }
        }
    }
}
