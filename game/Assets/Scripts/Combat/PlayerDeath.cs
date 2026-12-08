using Game.Movement;
using Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Combat
{
    /// <summary>
    /// Thin adapter that plays the player's death. On <see cref="HealthComponent.Died"/> it cancels the
    /// combo, ends any dash or jump, switches off combat and hit detection, puts movement into dead mode
    /// (which also disables the Player input map), plays the death animation and starts the plain C# <see cref="PlayerDeathSequence"/>, which
    /// owns the prompt delay and the single-restart rule. The prompt's restart reloads the active scene.
    ///
    /// Frame order of same-frame hits (no execution-order changes, see docs/architecture.md):
    /// PlayerCombat.Update (-50) → PlayerMovement/EnemyAi.Update (0) → EnemyAttack.Update (100) →
    /// PlayerHitDetector.LateUpdate (0) → EnemyAttack.LateUpdate (100, where enemy damage lands).
    /// So the player's own hit for a frame resolves before the lethal enemy hit and stands; from the next
    /// frame the detector is off. Later enemy hits in the same pass are ignored by <see cref="Health"/>.
    /// In dead mode the player is not moved along the ground, so it stays where it died; gravity still
    /// applies, so one that dies in the air falls straight down.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDeath : MonoBehaviour
    {
        [Tooltip("Player health. Found on this object when empty.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Switched off on death. Found on this object when empty.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("Switched off on death. Found on this object when empty.")]
        [SerializeField] private PlayerHitDetector hitDetector;

        [Tooltip("Put into dead mode on death: it locks the Player input map and holds position, but keeps applying gravity. Found on this object when empty.")]
        [SerializeField] private PlayerMovement movement;

        [Tooltip("Stopped and switched off on death, which ends any dash or jump and its invulnerability. Optional. Found on this object when empty.")]
        [SerializeField] private PlayerMobility mobility;

        [Tooltip("Stopped first on death, which ends any stun and its immunity. Optional. Found on this object when empty.")]
        [SerializeField] private PlayerStun stun;

        [Tooltip("Plays the death animation. Found on this object when empty.")]
        [SerializeField] private PlayerAnimation playerAnimation;

        [Tooltip("The \"You died\" prompt. Required to restart.")]
        [SerializeField] private DeathPromptView prompt;

        [Tooltip("Prompt delay and death crossfade. Without it the prompt appears in the next frame and an error is logged.")]
        [SerializeField] private PlayerDeathConfig config;

        private PlayerDeathSequence _sequence;
        private PlayerDeathTimings _timings;

        private void Awake()
        {
            if (health == null) health = GetComponent<HealthComponent>();
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (hitDetector == null) hitDetector = GetComponent<PlayerHitDetector>();
            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (mobility == null) mobility = GetComponent<PlayerMobility>();
            if (stun == null) stun = GetComponent<PlayerStun>();
            if (playerAnimation == null) playerAnimation = GetComponent<PlayerAnimation>();

            _timings = BuildTimings();
            _sequence = new PlayerDeathSequence(_timings);
            _sequence.PromptShown += OnPromptShown;
            _sequence.RestartRequested += ReloadScene;

            if (prompt != null)
            {
                prompt.SetRestartHandler(RequestRestart);
            }
            else
            {
                Debug.LogError($"{nameof(PlayerDeath)} on '{name}' has no {nameof(DeathPromptView)}, so the run cannot be restarted.", this);
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(PlayerDeath)} on '{name}' has no {nameof(HealthComponent)}, so it can never start dying.", this);
                enabled = false;
                return;
            }

            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= OnDied;
            }
        }

        private void Update()
        {
            _sequence.Tick(Time.deltaTime);
        }

        private PlayerDeathTimings BuildTimings()
        {
            if (config == null)
            {
                Debug.LogError($"{nameof(PlayerDeath)} on '{name}' has no {nameof(PlayerDeathConfig)}; the prompt appears right after death.", this);
                return PlayerDeathTimings.Zero;
            }

            PlayerDeathTimings timings = config.ToTimings().Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(PlayerDeathConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            return timings;
        }

        private void OnDied()
        {
            // Order matters: Cancel may crossfade to Locomotion, PlayDeath then overrides it in the same frame.
            // Mobility stops first so its phase change is not followed by an animation crossfade after death.
            // The stun stops before everything else, so no stun-end crossfade can follow the death animation.
            if (stun != null) stun.Stop();
            if (mobility != null)
            {
                mobility.Stop();
                mobility.enabled = false;
            }

            if (combat != null) combat.ForceEnd();
            if (combat != null) combat.enabled = false;
            if (hitDetector != null) hitDetector.enabled = false;
            if (movement != null) movement.EnterDeadMode();
            if (playerAnimation != null) playerAnimation.PlayDeath(_timings.DeathCrossfadeSeconds);

            _sequence.NotifyDied();
        }

        private void OnPromptShown()
        {
            if (prompt != null)
            {
                prompt.Show();
            }
        }

        /// <summary>Called by the prompt's button and Restart action. Only the first call after the prompt shows counts.</summary>
        private void RequestRestart() => _sequence.RequestRestart();

        private static void ReloadScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
