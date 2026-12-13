using Game.Enemies.Waves;
using Game.Movement;
using Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Combat
{
    /// <summary>
    /// Thin adapter for the run's victory. It feeds <see cref="RunVictorySequence"/> the wave spawner's
    /// all-cleared report and the player's death, ticks it with game time, and when the screen is due it
    /// freezes the player and shows the end screen as "Thank you for playing". A restart reloads the scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerVictory : MonoBehaviour
    {
        [Tooltip("The arena's wave spawner. Required: without it an error is logged and victory never triggers.")]
        [SerializeField] private WaveSpawner waveSpawner;

        [Tooltip("The end screen. Required to show the victory and restart.")]
        [SerializeField] private DeathPromptView prompt;

        [Tooltip("Victory delay. Without it the screen appears in the next frame and an error is logged.")]
        [SerializeField] private RunVictoryConfig config;

        [Tooltip("Player health; a death before the screen cancels the victory. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Stopped and switched off when frozen. Found on this object when empty.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("Locked when frozen. Found on this object when empty.")]
        [SerializeField] private PlayerMovement movement;

        [Tooltip("Stopped and switched off when frozen. Optional. Found on this object when empty.")]
        [SerializeField] private PlayerMobility mobility;

        [Tooltip("Stopped when frozen. Optional. Found on this object when empty.")]
        [SerializeField] private PlayerStun stun;

        private RunVictorySequence _sequence;

        private void Awake()
        {
            if (health == null) health = GetComponent<HealthComponent>();
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (mobility == null) mobility = GetComponent<PlayerMobility>();
            if (stun == null) stun = GetComponent<PlayerStun>();

            _sequence = new RunVictorySequence(ReadDelay());
            _sequence.Shown += OnShown;
            _sequence.RestartRequested += ReloadScene;

            if (prompt == null)
            {
                Debug.LogError($"{nameof(PlayerVictory)} on '{name}' has no {nameof(DeathPromptView)}, so the victory screen cannot be shown.", this);
            }

            if (waveSpawner == null)
            {
                Debug.LogError($"{nameof(PlayerVictory)} on '{name}' has no {nameof(WaveSpawner)}, so victory never triggers.", this);
                enabled = false;
                return;
            }

            waveSpawner.AllWavesCleared += OnAllWavesCleared;
            if (health != null)
            {
                health.Died += _sequence.Cancel;
            }
        }

        private void OnDestroy()
        {
            if (waveSpawner != null)
            {
                waveSpawner.AllWavesCleared -= OnAllWavesCleared;
            }

            if (health != null && _sequence != null)
            {
                health.Died -= _sequence.Cancel;
            }
        }

        private void Update()
        {
            _sequence.Tick(Time.deltaTime);
        }

        private float ReadDelay()
        {
            if (config == null)
            {
                Debug.LogError($"{nameof(PlayerVictory)} on '{name}' has no {nameof(RunVictoryConfig)}; the victory screen appears right after the last wave.", this);
                return 0f;
            }

            float delay = RunVictoryConfig.SanitizeDelay(config.DelaySeconds, out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(RunVictoryConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            return delay;
        }

        private void OnAllWavesCleared()
        {
            if (health != null && health.IsDead)
            {
                _sequence.Cancel();
                return;
            }

            _sequence.NotifyAllCleared();
        }

        private void OnShown()
        {
            Freeze();
            if (prompt != null)
            {
                prompt.Show(EndScreenOutcome.Victory, RequestRestart);
            }
        }

        // Same order as PlayerDeath.OnDied, minus the death animation: stun first so no stun-end crossfade follows.
        private void Freeze()
        {
            if (stun != null) stun.Stop();
            if (mobility != null)
            {
                mobility.Stop();
                mobility.enabled = false;
            }

            if (combat != null)
            {
                combat.ForceEnd();
                combat.enabled = false;
            }

            if (movement != null) movement.Freeze();
        }

        private void RequestRestart() => _sequence.RequestRestart();

        private static void ReloadScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
