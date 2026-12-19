using System;
using UnityEngine;

namespace Game.Movement
{
    /// <summary>Broad phase of the dash and jump machine. Only one is active at a time.</summary>
    public enum MobilityPhase
    {
        None = 0,
        Dash = 1,
        DashRecovery = 2,
        Rising = 3,
        Falling = 4,
        Landing = 5,

        /// <summary>
        /// Downward air attack: hangs for the plunge hang, then dives at the plunge speed until grounded, where
        /// it ends with <see cref="MobilityStateMachine.PlungeLandedThisTick"/> (the slam is a combo attack).
        /// </summary>
        Plunge = 6,

        /// <summary>
        /// An air attack of the combo runs: the player moves down at the air attack fall speed (0 hangs) until the
        /// combo ends it (back to Falling), a plunge starts, or the ground ends it. Once per jump.
        /// </summary>
        AirAttack = 7,
    }

    /// <summary>
    /// The dash and jump timelines as plain C#: direction, exact distance, invulnerability window,
    /// cooldown, recovery, and the rising, falling and landing phases of a jump. It is advanced with an
    /// explicit delta time so EditMode tests can drive it at any frame rate. See
    /// openspec/changes/player-dash-and-jump/design.md (D1) for the rules it implements.
    /// </summary>
    public sealed class MobilityStateMachine
    {
        // Absorbs float rounding when elapsed times are summed from many small ticks.
        private const float BoundaryEpsilon = 1e-6f;

        // Each loop iteration crosses one boundary, so this only guards against a corrupted configuration.
        private const int MaxTransitionsPerTick = 16;

        private readonly MobilityTimings _timings;
        private MobilityPhase _phase = MobilityPhase.None;
        private float _elapsed;
        private bool _stopped;

        // Set when a jump's air combo starts; the next jump clears it.
        private bool _airAttackUsed;

        // Meters the current dash covers: the dash distance, or less when the magnet stops it in front of an enemy.
        private float _dashDistance;

        public MobilityStateMachine(MobilityTimings timings)
        {
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
        }

        /// <summary>Raised on every phase change, with the phase left and the phase entered.</summary>
        public event Action<MobilityPhase, MobilityPhase> PhaseChanged;

        public MobilityPhase Phase => _phase;

        /// <summary>Seconds spent in the current phase.</summary>
        public float Elapsed => _elapsed;

        /// <summary>The kind of the current or last dash. Only meaningful during a dash and its recovery.</summary>
        public DashKind DashKind { get; private set; }

        /// <summary>The unit world direction of the current or last dash. Fixed for its whole length.</summary>
        public Vector3 DashDirectionVector { get; private set; }

        /// <summary>World displacement of the dash during the last <see cref="Tick"/>.</summary>
        public Vector3 DashDisplacementThisTick { get; private set; }

        /// <summary>Vertical speed in m/s set by a successful <see cref="TryJump"/> until the next <see cref="Tick"/>, otherwise 0.</summary>
        public float LaunchSpeedThisTick { get; private set; }

        /// <summary>Seconds until another dash may start. It only runs down outside the dash's movement.</summary>
        public float CooldownRemaining { get; private set; }

        /// <summary>True during the configured window of a dash's movement, measured from the dash start.</summary>
        public bool IsInvulnerable =>
            _phase == MobilityPhase.Dash
            && _elapsed + BoundaryEpsilon >= _timings.InvulnerabilityStart
            && _elapsed + BoundaryEpsilon < _timings.InvulnerabilityEnd;

        /// <summary>True while the dash's movement or the jump's rising and falling phases are active.</summary>
        public bool IsAirborne => _phase == MobilityPhase.Rising || _phase == MobilityPhase.Falling;

        /// <summary>True only on the tick a plunge touched the ground and ended.</summary>
        public bool PlungeLandedThisTick { get; private set; }

        /// <summary>
        /// The vertical velocity the plunge imposes this tick (0 while hanging, minus the plunge speed while
        /// diving), or null outside a plunge.
        /// </summary>
        public float? PlungeVerticalVelocity =>
            _phase == MobilityPhase.Plunge ? (_elapsed < _timings.PlungeHang ? 0f : -_timings.PlungeSpeed) : (float?)null;

        /// <summary>True only on the tick the ground ended an air attack.</summary>
        public bool AirAttackLandedThisTick { get; private set; }

        /// <summary>
        /// The vertical velocity the plunge or an air attack imposes this tick, without gravity, or null when
        /// neither runs and gravity applies.
        /// </summary>
        public float? HeldVerticalVelocity =>
            _phase == MobilityPhase.AirAttack ? -_timings.AirAttackFallSpeed : PlungeVerticalVelocity;

        /// <summary>True when <see cref="TryAirAttack"/> would start an air attack now.</summary>
        public bool CanAirAttack => !_stopped && IsAirborne && !_airAttackUsed;

        /// <summary>
        /// Starts the AirAttack phase from Rising or Falling, once per jump. Returns false, and changes nothing,
        /// when the jump already used its air combo, the player is not airborne from a jump, or the machine stopped.
        /// </summary>
        public bool TryAirAttack()
        {
            if (!CanAirAttack)
            {
                return false;
            }

            _airAttackUsed = true;
            SetPhase(MobilityPhase.AirAttack);
            return true;
        }

        /// <summary>Ends the AirAttack phase and falls on from this height. Does nothing in any other phase.</summary>
        public void EndAirAttack()
        {
            if (_phase == MobilityPhase.AirAttack)
            {
                SetPhase(MobilityPhase.Falling);
            }
        }

        /// <summary>
        /// Starts a plunge from a jump (rising or falling) or an air attack. False when not airborne from a jump
        /// or stopped.
        /// </summary>
        public bool TryPlunge()
        {
            if (_stopped || !(IsAirborne || _phase == MobilityPhase.AirAttack))
            {
                return false;
            }

            SetPhase(MobilityPhase.Plunge);
            return true;
        }

        /// <summary>True when <see cref="TryDash"/> would start a dash now. Lets the caller cancel a combo first.</summary>
        public bool CanDash => !_stopped && CanStartAction() && CooldownRemaining <= BoundaryEpsilon;

        /// <summary>True when <see cref="TryJump"/> would start a jump now.</summary>
        public bool CanJump(bool grounded) => !_stopped && grounded && CanStartAction();

        /// <summary>
        /// Starts a dash if the phase and the cooldown allow it, and returns whether it did. The direction
        /// is the camera-relative <paramref name="input"/>, or straight back from the facing without input.
        /// Allowed from None, a dash recovery or a landing; never mid-dash or airborne.
        /// </summary>
        public bool TryDash(Vector2 input, float cameraYawDegrees, float facingYawDegrees)
        {
            if (!CanDash)
            {
                return false;
            }

            return StartDash(DashDirection.Resolve(input, cameraYawDegrees, facingYawDegrees), _timings.DashDistance, facingYawDegrees);
        }

        /// <summary>
        /// Starts a dash along a given <paramref name="direction"/> that covers at most <paramref name="distance"/>
        /// meters (clamped to 0..dash distance), for the dash magnet. It moves at the normal dash speed and then
        /// holds still for the rest of the dash, so the timeline (invulnerability, recovery) is unchanged. Same rules
        /// as <see cref="TryDash(Vector2, float, float)"/> for when it may start.
        /// </summary>
        public bool TryDash(Vector3 direction, float distance, float facingYawDegrees)
        {
            if (!CanDash)
            {
                return false;
            }

            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-8f)
            {
                return TryDash(Vector2.zero, 0f, facingYawDegrees);
            }

            return StartDash(direction.normalized, Math.Max(0f, Math.Min(distance, _timings.DashDistance)), facingYawDegrees);
        }

        private bool StartDash(Vector3 direction, float distance, float facingYawDegrees)
        {
            DashDirectionVector = direction;
            _dashDistance = distance;
            DashKind = DashDirection.Classify(DashDirectionVector, facingYawDegrees);
            SetPhase(MobilityPhase.Dash);
            return true;
        }

        /// <summary>Meters the current or last dash covers in all.</summary>
        public float DashTotalDistance => _dashDistance;

        /// <summary>
        /// Starts a jump if the player is grounded and not in a dash's movement or airborne, and returns
        /// whether it did. Sets <see cref="LaunchSpeedThisTick"/> for the caller to apply this frame.
        /// </summary>
        public bool TryJump(bool grounded)
        {
            if (!CanJump(grounded))
            {
                return false;
            }

            LaunchSpeedThisTick = _timings.LaunchSpeed;
            _airAttackUsed = false;
            SetPhase(MobilityPhase.Rising);
            return true;
        }

        /// <summary>
        /// Ends a dash recovery or a landing at once, because an attack, dash or jump press cuts it.
        /// Does nothing in any other phase.
        /// </summary>
        public void EndForAction()
        {
            if (_phase == MobilityPhase.DashRecovery || _phase == MobilityPhase.Landing)
            {
                SetPhase(MobilityPhase.None);
            }
        }

        /// <summary>
        /// Ends a Forward dash's movement at once because it became a dash attack. The invulnerability
        /// window closes and the cooldown starts. Returns false (and does nothing) for any other phase or kind.
        /// </summary>
        public bool EndForDashAttack()
        {
            if (_phase != MobilityPhase.Dash || DashKind != DashKind.Forward)
            {
                return false;
            }

            // What the dash still owed, for the dash attack to carry on (same speed, same end time).
            if (IsShortened)
            {
                float speed = _timings.DashDistance / _timings.DashDuration;
                DashRemainingDistance = Math.Max(_dashDistance - Covered(_elapsed), 0f);
                DashRemainingSeconds = speed > 0f ? Math.Max(_dashDistance / speed - _elapsed, 0f) : 0f;
            }
            else
            {
                float fraction = Math.Max(1f - Math.Min(_elapsed / _timings.DashDuration, 1f), 0f);
                DashRemainingSeconds = _timings.DashDuration * fraction;
                DashRemainingDistance = _timings.DashDistance * fraction;
            }

            EndDashMovement(MobilityPhase.None);
            return true;
        }

        /// <summary>Meters the dash still had to cover when <see cref="EndForDashAttack"/> last ended it.</summary>
        public float DashRemainingDistance { get; private set; }

        /// <summary>Seconds the dash still had to run when <see cref="EndForDashAttack"/> last ended it.</summary>
        public float DashRemainingSeconds { get; private set; }

        /// <summary>Ends everything at once (death): clears the dash and jump, and ignores later presses.</summary>
        public void Stop()
        {
            _stopped = true;
            DashDisplacementThisTick = Vector3.zero;
            LaunchSpeedThisTick = 0f;
            if (_phase == MobilityPhase.Dash)
            {
                EndDashMovement(MobilityPhase.None);
            }
            else if (_phase != MobilityPhase.None)
            {
                SetPhase(MobilityPhase.None);
            }
        }

        /// <summary>
        /// Advances the machine. <paramref name="grounded"/> and <paramref name="verticalVelocity"/> are the
        /// values from the last movement update. Non-positive <paramref name="deltaTime"/> changes nothing,
        /// so a paused game freezes every timeline.
        /// </summary>
        public void Tick(float deltaTime, bool grounded, float verticalVelocity)
        {
            DashDisplacementThisTick = Vector3.zero;
            LaunchSpeedThisTick = 0f;
            PlungeLandedThisTick = false;
            AirAttackLandedThisTick = false;
            if (!(deltaTime > 0f))
            {
                return;
            }

            if (_phase == MobilityPhase.AirAttack)
            {
                // Only a fall speed above 0 can reach the ground; then the jump lands as usual.
                if (grounded)
                {
                    AirAttackLandedThisTick = true;
                    SetPhase(_timings.LandingDuration > 0f ? MobilityPhase.Landing : MobilityPhase.None);
                }
                else
                {
                    _elapsed += deltaTime;
                }

                DrainCooldown(deltaTime);
                return;
            }

            if (_phase == MobilityPhase.Plunge)
            {
                // Grounded only counts once the dive has started, so a plunge started at the apex of a low
                // jump still shows its hang.
                if (grounded && _elapsed >= _timings.PlungeHang)
                {
                    PlungeLandedThisTick = true;
                    SetPhase(MobilityPhase.None);
                }
                else
                {
                    _elapsed += deltaTime;
                }

                DrainCooldown(deltaTime);
                return;
            }

            // Phase changes driven by the body, not by time. They take no time themselves, and only one
            // happens per tick, so a phase is always seen by at least one reader.
            if (_phase == MobilityPhase.Rising)
            {
                if (verticalVelocity <= 0f)
                {
                    SetPhase(MobilityPhase.Falling);
                }
            }
            else if (_phase == MobilityPhase.Falling && grounded)
            {
                SetPhase(_timings.LandingDuration > 0f ? MobilityPhase.Landing : MobilityPhase.None);
            }

            float remaining = deltaTime;
            for (int guard = 0; guard < MaxTransitionsPerTick && remaining > 0f; guard++)
            {
                if (!IsTimedPhase(_phase))
                {
                    DrainCooldown(remaining);
                    return;
                }

                float length = PhaseLength(_phase);
                float toEnd = length - _elapsed;
                bool ends = remaining + BoundaryEpsilon >= toEnd;
                float consumed = ends ? Math.Max(toEnd, 0f) : remaining;

                if (_phase == MobilityPhase.Dash)
                {
                    // distance × (min(t1, dur) − min(t0, dur)) / dur sums exactly to the distance over any ticks.
                    float from = Math.Min(_elapsed, length);
                    float to = Math.Min(_elapsed + consumed, length);
                    float meters = IsShortened ? Covered(to) - Covered(from) : _timings.DashDistance * (to - from) / length;
                    DashDisplacementThisTick += DashDirectionVector * meters;
                }
                else
                {
                    DrainCooldown(consumed);
                }

                if (!ends)
                {
                    _elapsed += consumed;
                    return;
                }

                remaining -= consumed;
                if (_phase == MobilityPhase.Dash)
                {
                    EndDashMovement(_timings.DashRecovery > 0f ? MobilityPhase.DashRecovery : MobilityPhase.None);
                }
                else
                {
                    SetPhase(MobilityPhase.None);
                }
            }
        }

        // True when the magnet stopped this dash short of the full distance.
        private bool IsShortened => _dashDistance < _timings.DashDistance;

        // Meters a shortened dash has covered after t seconds: the normal dash speed, capped at its distance.
        private float Covered(float t)
        {
            float full = _timings.DashDistance * Math.Min(t, _timings.DashDuration) / _timings.DashDuration;
            return Math.Min(full, _dashDistance);
        }

        private bool CanStartAction()
        {
            return _phase == MobilityPhase.None
                || _phase == MobilityPhase.DashRecovery
                || _phase == MobilityPhase.Landing;
        }

        private static bool IsTimedPhase(MobilityPhase phase)
        {
            return phase == MobilityPhase.Dash || phase == MobilityPhase.DashRecovery || phase == MobilityPhase.Landing;
        }

        private float PhaseLength(MobilityPhase phase)
        {
            switch (phase)
            {
                case MobilityPhase.Dash: return _timings.DashDuration;
                case MobilityPhase.DashRecovery: return _timings.DashRecovery;
                default: return _timings.LandingDuration;
            }
        }

        private void EndDashMovement(MobilityPhase next)
        {
            CooldownRemaining = _timings.DashCooldown;
            SetPhase(next);
        }

        private void DrainCooldown(float seconds)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Math.Max(CooldownRemaining - seconds, 0f);
            }
        }

        private void SetPhase(MobilityPhase next)
        {
            MobilityPhase previous = _phase;
            _phase = next;
            _elapsed = 0f;
            PhaseChanged?.Invoke(previous, next);
        }
    }
}
