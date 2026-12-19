using Game.Combat;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Movement
{
    /// <summary>
    /// Feeds the character's idle/run blend tree from the player's actual horizontal speed. It reads
    /// the <see cref="CharacterController"/> displacement from the move that <see cref="PlayerMovement"/>
    /// applied this frame, so pushing into a wall or releasing the keys yields zero and the character
    /// idles. No movement or gameplay rules live here.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerAnimation : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        [Tooltip("Animator on the character model. Found in children when left empty.")]
        [SerializeField] private Animator animator;

        [Tooltip("Horizontal speed that maps to the full run animation. Keep equal to PlayerMovement max speed.")]
        [SerializeField, Min(0.01f)] private float maxSpeed = MovementSettings.DefaultMaxSpeed;

        // Animator states added to Player.controller by the player-attack-combo change. They have no
        // transitions: this script is the only thing that moves between them.
        private static readonly int LocomotionHash = Animator.StringToHash("Locomotion");
        private static readonly int Attack1Hash = Animator.StringToHash("Attack1");
        private static readonly int Attack1RecoveryHash = Animator.StringToHash("Attack1_Recovery");
        private static readonly int Attack2Hash = Animator.StringToHash("Attack2");
        private static readonly int Attack2RecoveryHash = Animator.StringToHash("Attack2_Recovery");
        private static readonly int Attack3Hash = Animator.StringToHash("Attack3");

        // Added by the player-dash-and-jump change. DashAttack covers both the dash attack and its recovery
        // (like Attack3) and plays at ActionSpeed, so the clip is fitted to the configured timings.
        private static readonly int DashAttackHash = Animator.StringToHash("DashAttack");
        private static readonly int ActionSpeedHash = Animator.StringToHash("ActionSpeed");

        [Tooltip("Sword_Dash_RM. Its length is read once to fit the clip to the dash attack's duration plus recovery.")]
        [SerializeField] private AnimationClip dashAttackClip;

        // Dash, dodge and jump states. Like the attacks they have no transitions and play at ActionSpeed.
        private static readonly int DashForwardHash = Animator.StringToHash("Dash_Forward");
        private static readonly int DodgeBackHash = Animator.StringToHash("Dodge_Back");
        private static readonly int DodgeLeftHash = Animator.StringToHash("Dodge_Left");
        private static readonly int DodgeRightHash = Animator.StringToHash("Dodge_Right");
        private static readonly int JumpRisingHash = Animator.StringToHash("Jump_Rising");
        private static readonly int JumpFallingHash = Animator.StringToHash("Jump_Falling");
        private static readonly int JumpLandingHash = Animator.StringToHash("Jump_Landing");

        // Added by the plunge: Plunge_Air (Plunge_Rise) lifts the sword overhead while the player hangs, then
        // Plunge_Dive holds the diving pose from the moment the dive starts until the slam.
        private static readonly int PlungeAirHash = Animator.StringToHash("Plunge_Air");
        private static readonly int PlungeDiveHash = Animator.StringToHash("Plunge_Dive");

        [Tooltip("Seconds of the crossfade into the plunge's overhead raise.")]
        [SerializeField, Min(0f)] private float plungeAirCrossfade = 0.06f;

        [Tooltip("Seconds of the crossfade from the overhead raise into the dive pose.")]
        [SerializeField, Min(0f)] private float plungeDiveCrossfade = 0.05f;

        private bool _plungeDiving;

        // Added by the guard change. Plays Sword_Block at ActionSpeed: the raise, then held at guardHoldSeconds.
        private static readonly int GuardHash = Animator.StringToHash("Guard");

        [Tooltip("Optional. Its guard raises, parries and drops crossfade the Guard animation. Found on this object when empty.")]
        [SerializeField] private PlayerGuard guard;

        [Tooltip("Seconds into Sword_Block at which the guard pose is fully up; the clip is held there while guarding.")]
        [SerializeField, Min(0f)] private float guardHoldSeconds = 0.3f;

        [Tooltip("Seconds into Sword_Block from which a parry replays the raise, a short snap back into the hold.")]
        [SerializeField, Min(0f)] private float parryReplaySeconds = 0.08f;

        [Tooltip("Playback speed of the parry snap.")]
        [SerializeField, Min(0.01f)] private float parryReplaySpeed = 2f;

        private float _guardClipSeconds;
        private float _guardClipSpeed;

        // Added by the player-death-and-hud change. Entered only from PlayDeath.
        private static readonly int DeathHash = Animator.StringToHash("Death");

        // Added by the hit-stun change. Entered only from PlayHit; like the attacks it plays at ActionSpeed.
        private static readonly int HitHash = Animator.StringToHash("Hit");

        [Tooltip("hit-chest. Its length is read once to fit the Hit animation to the stun's length.")]
        [SerializeField] private AnimationClip hitClip;

        [Tooltip("Optional. While it is stunned, combo and mobility crossfades are ignored so they cannot replace the Hit animation. Found on this object when empty.")]
        [SerializeField] private PlayerStun stun;

        [Tooltip("Optional. Its combo state changes crossfade the attack animations. Found on this object when empty.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("Optional. Its phase changes crossfade the dash, dodge and jump animations. Found on this object when empty.")]
        [SerializeField] private PlayerMobility mobility;

        [Header("Mobility clips (lengths are read once, to fit each clip to its configured timing)")]
        [Tooltip("Shield_Dash_RM, the forward dash.")]
        [SerializeField] private AnimationClip dashForwardClip;
        [SerializeField] private AnimationClip dodgeBackClip;
        [SerializeField] private AnimationClip dodgeLeftClip;
        [SerializeField] private AnimationClip dodgeRightClip;
        [Tooltip("Jump_Start, played while rising.")]
        [SerializeField] private AnimationClip jumpRisingClip;
        [Tooltip("Jump_Land, played while landing.")]
        [SerializeField] private AnimationClip jumpLandingClip;

        private CharacterController _controller;

        // Attack animation by move data: one map per move, built on first use. Keyed by the move data (stable per
        // ComboTimings snapshot). Null while no attack is animated.
        private readonly System.Collections.Generic.Dictionary<MoveData, MoveAnimationMap> _attackMaps =
            new System.Collections.Generic.Dictionary<MoveData, MoveAnimationMap>();
        private MoveAnimationMap _attackMap;
        private MoveAnimationData _attackData;
        private int _segment;
        private float _animatedSeconds;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (combat == null)
            {
                combat = GetComponent<PlayerCombat>();
            }

            if (mobility == null)
            {
                mobility = GetComponent<PlayerMobility>();
            }

            if (stun == null)
            {
                stun = GetComponent<PlayerStun>();
            }

            if (guard == null)
            {
                guard = GetComponent<PlayerGuard>();
            }

            if (animator == null)
            {
                Debug.LogError($"{nameof(PlayerAnimation)} found no Animator on the player or its children.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (combat != null)
            {
                combat.StateChanged += OnComboStateChanged;
            }

            if (mobility != null)
            {
                mobility.PhaseChanged += OnMobilityPhaseChanged;
            }

            if (guard != null)
            {
                guard.Started += OnGuardStarted;
                guard.Ended += OnGuardEnded;
                guard.Parried += OnParried;
            }
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.StateChanged -= OnComboStateChanged;
            }

            if (mobility != null)
            {
                mobility.PhaseChanged -= OnMobilityPhaseChanged;
            }

            if (guard != null)
            {
                guard.Started -= OnGuardStarted;
                guard.Ended -= OnGuardEnded;
                guard.Parried -= OnParried;
            }
        }

        private void OnGuardStarted()
        {
            if (IsStunned)
            {
                return;
            }

            StopAttackAnimation();
            PlayGuardFrom(0f, 1f);
        }

        private void OnParried(GameObject attacker)
        {
            if (guard.IsGuarding && !IsStunned)
            {
                PlayGuardFrom(parryReplaySeconds, parryReplaySpeed);
            }
        }

        /// <summary>
        /// Back to idle or run, unless a dash, jump, attack or stun already took over this frame (they crossfade
        /// themselves). An attack pressed out of the guard crossfades after this, from PlayerCombat.
        /// </summary>
        private void OnGuardEnded()
        {
            bool free = (mobility == null || mobility.Phase == MobilityPhase.None) && (combat == null || !combat.IsBusy);
            if (!enabled || IsStunned || !free)
            {
                return;
            }

            CrossFade(LocomotionHash, GuardCrossfadeSeconds());
        }

        private void PlayGuardFrom(float seconds, float speed)
        {
            _guardClipSeconds = seconds;
            _guardClipSpeed = speed;
            SetActionSpeed(seconds < guardHoldSeconds ? speed : 0f);
            animator.CrossFadeInFixedTime(GuardHash, GuardCrossfadeSeconds(), 0, seconds);
        }

        /// <summary>Plays the raise until the hold time, then freezes the Guard state there while the guard is up.</summary>
        private void UpdateGuardHold()
        {
            if (guard == null || !guard.IsGuarding || _guardClipSeconds >= guardHoldSeconds)
            {
                return;
            }

            _guardClipSeconds += Time.deltaTime * _guardClipSpeed * HitstopTimeScale;
            if (_guardClipSeconds >= guardHoldSeconds)
            {
                SetActionSpeed(0f);
            }
        }

        private float GuardCrossfadeSeconds()
        {
            GuardSettings settings = guard != null ? guard.Settings : null;
            return settings != null ? settings.GuardCrossfadeSeconds : ExitCrossfadeSeconds();
        }

        /// <summary>
        /// Crossfades to the clip of the new dash or jump phase, at a speed that fits the clip to the configured
        /// timing. PlayerMobility ends its own phase before it calls into combat, so when an action cuts a
        /// recovery the last crossfade of the frame is the new action's.
        /// </summary>
        private void OnMobilityPhaseChanged(MobilityPhase from, MobilityPhase to)
        {
            MobilityTimings timings = mobility.Timings;
            if (timings == null || IsStunned)
            {
                // While stunned only the Hit animation plays.
                return;
            }

            switch (to)
            {
                case MobilityPhase.Dash:
                    // One state covers the dash and its recovery, like the dash attack.
                    SetActionSpeed(FitSpeed(DashClip(mobility.DashKind), timings.DashDuration + timings.DashRecovery));
                    CrossFade(DashHash(mobility.DashKind), timings.DashCrossfade);
                    break;

                case MobilityPhase.Rising:
                    SetActionSpeed(FitSpeed(jumpRisingClip, RiseSeconds(timings)));
                    CrossFade(JumpRisingHash, timings.JumpCrossfade);
                    break;

                case MobilityPhase.Falling:
                    // Jump_air is longer than any fall and does not loop, so a long fall holds its last frame.
                    SetActionSpeed(1f);
                    CrossFade(JumpFallingHash, timings.JumpCrossfade);
                    break;

                case MobilityPhase.Landing:
                    SetActionSpeed(FitSpeed(jumpLandingClip, timings.LandingDuration));
                    CrossFade(JumpLandingHash, timings.LandCrossfade);
                    break;

                case MobilityPhase.Plunge:
                    SetActionSpeed(1f);
                    _plungeDiving = false;
                    CrossFade(PlungeAirHash, plungeAirCrossfade);
                    break;

                case MobilityPhase.None:
                    CrossFade(LocomotionHash, ExitCrossfadeSeconds());
                    break;

                // DashRecovery: the dash state keeps playing.
            }
        }

        /// <summary>Switches the plunge from the overhead raise to the dive pose once the dive starts.</summary>
        private void UpdatePlungeDive()
        {
            if (mobility == null || mobility.Phase != MobilityPhase.Plunge)
            {
                _plungeDiving = false;
                return;
            }

            float? vertical = mobility.PlungeVerticalVelocity;
            if (_plungeDiving || !vertical.HasValue || vertical.Value >= 0f || IsStunned)
            {
                return;
            }

            _plungeDiving = true;
            CrossFade(PlungeDiveHash, plungeDiveCrossfade);
        }

        private static float RiseSeconds(MobilityTimings timings)
        {
            return timings.LaunchSpeed / Mathf.Abs(timings.Gravity);
        }

        private float ExitCrossfadeSeconds()
        {
            return combat != null && combat.Timings != null ? combat.Timings.ExitCrossfadeSeconds : 0.15f;
        }

        private void SetActionSpeed(float speed)
        {
            animator.SetFloat(ActionSpeedHash, speed);
        }

        /// <summary>Speed that plays <paramref name="clip"/> in <paramref name="seconds"/>. 1 when unknown.</summary>
        private static float FitSpeed(AnimationClip clip, float seconds)
        {
            return clip != null && clip.length > 0f && seconds > 0f ? clip.length / seconds : 1f;
        }

        private AnimationClip DashClip(DashKind kind)
        {
            switch (kind)
            {
                case DashKind.Back: return dodgeBackClip;
                case DashKind.Left: return dodgeLeftClip;
                case DashKind.Right: return dodgeRightClip;
                default: return dashForwardClip;
            }
        }

        private static int DashHash(DashKind kind)
        {
            switch (kind)
            {
                case DashKind.Back: return DodgeBackHash;
                case DashKind.Left: return DodgeLeftHash;
                case DashKind.Right: return DodgeRightHash;
                default: return DashForwardHash;
            }
        }

        private void OnComboStateChanged(ComboState from, ComboState to)
        {
            ComboTimings timings = combat.Timings;
            if (timings == null || IsStunned)
            {
                StopAttackAnimation();
                return;
            }

            switch (to.Phase)
            {
                case ComboPhase.Idle:
                    StopAttackAnimation();
                    if (IsInAirPhase())
                    {
                        // The air combo ended: the mobility phase change blends to the falling, plunge or landing pose.
                        break;
                    }

                    // After an end turn the clip's last pose already faces the new way: switch with no blend.
                    CrossFade(LocomotionHash, combat.EndedWithTurn ? 0f : timings.ExitCrossfadeSeconds);
                    break;

                case ComboPhase.Attack:
                    if (StartAttackAnimation(timings, to.Step))
                    {
                        break;
                    }

                    // No clip segments configured: the fixed states at speed 1, as a fallback.
                    if (to.Step == ComboTimings.DashAttackStep)
                    {
                        AttackStepConfig dash = timings.DashAttack;
                        float clipLength = dashAttackClip != null ? dashAttackClip.length : 0f;
                        float window = dash.TotalSeconds;
                        animator.SetFloat(ActionSpeedHash, clipLength > 0f && window > 0f ? clipLength / window : 1f);
                    }

                    CrossFade(AttackHash(to.Step), timings.AttackCrossfadeSeconds);
                    break;

                case ComboPhase.Recovery:
                    // Sword_Regular_C and Sword_Dash_RM include their own recovery, so those recoveries keep them playing.
                    // With move animation data, Update switches segments instead.
                    if (_attackMap == null && (to.Step == 1 || to.Step == 2))
                    {
                        CrossFade(RecoveryHash(to.Step), timings.RecoveryCrossfadeSeconds);
                    }

                    break;
            }
        }

        private bool StartAttackAnimation(ComboTimings timings, int step)
        {
            StopAttackAnimation();
            AttackStepConfig config = timings.GetStep(step);
            MoveAnimationData data = config.move.animation;
            if (!_attackMaps.TryGetValue(config.move, out MoveAnimationMap map))
            {
                string moveName = timings.MoveName(step);
                map = MoveAnimationMap.Create(moveName, config.move, data, data?.ReadClips());
                _attackMaps.Add(config.move, map);
                if (map.Error != null)
                {
                    Debug.LogError($"{nameof(PlayerAnimation)}: {map.Error} The animation plays at speed 1.", this);
                }
            }

            if (data == null || !data.HasSegments)
            {
                return false;
            }

            _attackMap = map;
            _attackData = data;
            _segment = 0;
            _animatedSeconds = 0f;
            SetActionSpeed(1f);
            // A restart right after an end turn starts with no blend, for the same reason as the idle switch.
            CrossFade(Animator.StringToHash(data.segments[0].animatorState), combat.EndedWithTurn ? 0f : timings.AttackCrossfadeSeconds);
            animator.speed = _attackMap.Sample(0f).Speed * HitstopTimeScale;
            return true;
        }

        private void StopAttackAnimation()
        {
            _attackMap = null;
            _attackData = null;
            if (animator != null)
            {
                animator.speed = HitstopTimeScale;
            }
        }

        // Runs after PlayerCombat (-50) has ticked and before the animator evaluates.
        private void Update()
        {
            UpdatePlungeDive();
            UpdateGuardHold();

            if (_attackMap == null)
            {
                // Hitstop also holds a character that is hit while not attacking.
                animator.speed = HitstopTimeScale;
                return;
            }

            float seconds = combat.MoveSeconds;
            if (!(seconds > _animatedSeconds))
            {
                if (HitstopTimeScale <= 0f)
                {
                    animator.speed = 0f;
                }

                return;
            }

            MoveAnimationSample sample = _attackMap.Sample(_animatedSeconds, seconds);
            _animatedSeconds = seconds;
            if (sample.Segment != _segment)
            {
                _segment = sample.Segment;
                CrossFade(Animator.StringToHash(_attackData.segments[_segment].animatorState), combat.Timings.RecoveryCrossfadeSeconds);
                sample = _attackMap.Sample(seconds);
            }

            animator.speed = sample.Speed * HitstopTimeScale;
        }

        private float HitstopTimeScale => combat != null ? combat.HitstopTimeScale : 1f;

        private bool IsInAirPhase()
        {
            MobilityPhase phase = mobility != null ? mobility.Phase : MobilityPhase.None;
            return phase == MobilityPhase.AirAttack || phase == MobilityPhase.Rising || phase == MobilityPhase.Falling
                || phase == MobilityPhase.Plunge || phase == MobilityPhase.Landing;
        }

        private bool IsStunned => stun != null && stun.IsStunned;

        /// <summary>
        /// Starts the Hit animation from its start, fitted to the stun's <paramref name="stunSeconds"/>. Called by
        /// <see cref="PlayerStun"/> after it has ended the combo and any dash recovery, so this is the last
        /// crossfade of the frame.
        /// </summary>
        public void PlayHit(float stunSeconds, float crossfadeSeconds)
        {
            if (animator == null || !enabled)
            {
                return;
            }

            StopAttackAnimation();
            SetActionSpeed(FitSpeed(hitClip, stunSeconds));
            CrossFade(HitHash, crossfadeSeconds);
        }

        /// <summary>
        /// Ends the Hit animation when the stun runs out: back to idle or run, or, for a stun in the air, to the
        /// falling pose.
        /// </summary>
        public void EndHit()
        {
            if (animator == null || !enabled)
            {
                return;
            }

            MobilityPhase phase = mobility != null ? mobility.Phase : MobilityPhase.None;
            if (phase == MobilityPhase.Rising || phase == MobilityPhase.Falling)
            {
                SetActionSpeed(1f);
                CrossFade(JumpFallingHash, ExitCrossfadeSeconds());
                return;
            }

            CrossFade(LocomotionHash, ExitCrossfadeSeconds());
        }

        /// <summary>
        /// Crossfades to the one-shot Death state and then disables this component, so neither combo
        /// state changes nor the Speed write can replace the death animation. The last pose is held.
        /// </summary>
        public void PlayDeath(float crossfadeSeconds)
        {
            StopAttackAnimation();
            if (animator != null)
            {
                CrossFade(DeathHash, crossfadeSeconds);
            }

            enabled = false;
        }

        // Time offset 0 restarts a state even when it is entered again, such as a buffered Attack1.
        private void CrossFade(int stateHash, float fadeSeconds)
        {
            animator.CrossFadeInFixedTime(stateHash, fadeSeconds, 0, 0f);
        }

        private static int AttackHash(int step)
        {
            switch (step)
            {
                case 1: return Attack1Hash;
                case 2: return Attack2Hash;
                case ComboTimings.DashAttackStep: return DashAttackHash;
                default: return Attack3Hash;
            }
        }

        private static int RecoveryHash(int step)
        {
            return step == 1 ? Attack1RecoveryHash : Attack2RecoveryHash;
        }

        // LateUpdate runs after PlayerMovement.Update, so velocity reflects this frame's move.
        private void LateUpdate()
        {
            Vector3 velocity = _controller.velocity;
            float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            animator.SetFloat(SpeedHash, Mathf.Clamp01(horizontalSpeed / maxSpeed));
        }
    }
}
