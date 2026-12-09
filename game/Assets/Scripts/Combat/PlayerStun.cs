using Game.Movement;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Thin adapter that stuns the player. On <see cref="HealthComponent.Damaged"/> a hit that leaves the
    /// player alive, outside a dash's movement, and carries a stun asks the plain C# <see cref="PlayerStunState"/>
    /// to start one (the state refuses it while stunned or immune, and caps its length). A stun has no early end
    /// except death. When a stun starts it
    /// ends the combo, cuts a dash recovery or a landing and plays the Hit animation. The stun is read by
    /// <see cref="PlayerMobility"/>, <see cref="PlayerMovement"/> and <see cref="PlayerAnimation"/>, which block
    /// input and ignore their own crossfades while it lasts. Any hit that leaves the player alive also makes the
    /// player invulnerable for a short while (<see cref="PostHitInvulnerability"/>), so two enemies cannot land
    /// hits in the same moment.
    /// <para>
    /// Execution order -70 ticks the stun before <see cref="PlayerMobility"/> (-60) reads this frame's
    /// presses, so a press on the frame a stun ends already counts.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-70)]
    [DisallowMultipleComponent]
    public sealed class PlayerStun : MonoBehaviour
    {
        [Tooltip("Stun cap, immunity and Hit crossfade. Required: without it the player is never stunned.")]
        [SerializeField] private PlayerStunConfig config;

        [Tooltip("Player health to listen to. Found on this object when empty. Required.")]
        [SerializeField] private HealthComponent health;

        [Tooltip("Combo ended when a stun starts. Found on this object when empty. Optional.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("Dash and jump machine: a hit during a dash's movement does not stun, and a stun cuts a dash recovery or a landing. Found on this object when empty. Optional.")]
        [SerializeField] private PlayerMobility mobility;

        [Tooltip("Plays the Hit animation. Found on this object when empty. Optional.")]
        [SerializeField] private PlayerAnimation playerAnimation;

        private PlayerStunState _state;
        private PlayerStunSettings _settings;
        private readonly PostHitInvulnerability _invulnerability = new PostHitInvulnerability();

        /// <summary>True while the player is stunned.</summary>
        public bool IsStunned => _state != null && _state.IsStunned;

        private void Awake()
        {
            if (health == null) health = GetComponent<HealthComponent>();
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (mobility == null) mobility = GetComponent<PlayerMobility>();
            if (playerAnimation == null) playerAnimation = GetComponent<PlayerAnimation>();

            if (config == null)
            {
                Debug.LogError($"{nameof(PlayerStun)} on '{name}' has no {nameof(PlayerStunConfig)}; the player is never stunned.", this);
                return;
            }

            if (health == null)
            {
                Debug.LogError($"{nameof(PlayerStun)} on '{name}' has no {nameof(HealthComponent)}; the player is never stunned.", this);
                return;
            }

            _settings = config.ToSettings().Sanitize(out string error);
            if (error != null)
            {
                Debug.LogError($"{nameof(PlayerStunConfig)} '{config.name}' used by '{name}': {error}", this);
            }

            _state = new PlayerStunState(_settings);
            _state.Ended += OnStunEnded;
            health.Damaged += OnDamaged;
        }

        private void OnDestroy()
        {
            if (_state != null)
            {
                _state.Ended -= OnStunEnded;
            }

            if (health != null)
            {
                health.Damaged -= OnDamaged;
            }
        }

        private void Update()
        {
            _state?.Tick(Time.deltaTime);
            if (_invulnerability.IsActive)
            {
                _invulnerability.Tick(Time.deltaTime);
                if (!_invulnerability.IsActive)
                {
                    health.SetInvulnerability(this, false);
                }
            }
        }

        /// <summary>Ends the stun for good (death), with no immunity and no animation change.</summary>
        public void Stop()
        {
            _state?.Stop();
            _invulnerability.Stop();
            if (health != null)
            {
                health.SetInvulnerability(this, false);
            }
        }

        private void OnDamaged(DamageResult result)
        {
            // A lethal hit goes to death; a hit during a dash's movement (after its invulnerability window) deals damage only.
            if (result.CurrentHp <= 0)
            {
                return;
            }

            if (_settings.PostHitInvulnerabilitySeconds > 0f)
            {
                _invulnerability.Trigger(_settings.PostHitInvulnerabilitySeconds);
                health.SetInvulnerability(this, true);
            }

            if (mobility != null && mobility.Phase == MobilityPhase.Dash)
            {
                return;
            }

            if (!_state.TryStun(result.Info.StunSeconds, combat != null && combat.IsArmored))
            {
                return;
            }

            // Order matters: each of these may crossfade to Locomotion, and the Hit crossfade must be the last one.
            if (combat != null) combat.ForceEnd();
            if (mobility != null) mobility.EndForAction();
            if (playerAnimation != null) playerAnimation.PlayHit(_state.LastStunSeconds, _settings.HitCrossfadeSeconds);
        }

        private void OnStunEnded()
        {
            if (playerAnimation != null)
            {
                playerAnimation.EndHit();
            }
        }
    }
}
