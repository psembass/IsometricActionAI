using System;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies.Waves
{
    /// <summary>Plain logic: lets an enemy be reported as gone exactly once, however many signals arrive.</summary>
    public sealed class GoneOnce
    {
        private bool reported;

        /// <summary>True the first time it is called, false afterwards.</summary>
        public bool TryReport()
        {
            if (reported)
            {
                return false;
            }

            reported = true;
            return true;
        }
    }

    /// <summary>
    /// Added to each spawned enemy by <see cref="WaveSpawner"/>. Reports the enemy gone when it dies, or when it is
    /// destroyed without having died, and never more than once.
    /// </summary>
    public sealed class SpawnedEnemyTracker : MonoBehaviour
    {
        private readonly GoneOnce gone = new GoneOnce();
        private HealthComponent health;
        private Action onGone;

        public void Init(HealthComponent healthComponent, Action onGoneCallback)
        {
            health = healthComponent;
            onGone = onGoneCallback;
            health.Died += ReportGone;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= ReportGone;
            }

            ReportGone();
        }

        private void ReportGone()
        {
            if (gone.TryReport())
            {
                onGone?.Invoke();
            }
        }
    }
}
