using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>What the guard did with one hit.</summary>
    public enum GuardOutcome
    {
        /// <summary>Not guarding, or the hit came from outside the block arc: it lands in full.</summary>
        Unguarded,

        /// <summary>Guarded from the front: chip damage only, no stun.</summary>
        Blocked,

        /// <summary>Guarded from the front within the parry window: no damage, the attacker is staggered.</summary>
        Parried,

        /// <summary>Landed during the grace that follows a parry: no damage, from any side, guard up or not.</summary>
        Deflected,
    }

    /// <summary>
    /// Plain C# rules of the player's guard, in the spirit of a Royal Guard: hold to block hits from the front
    /// (chip damage, no stun); a hit that lands within the parry window after a press is parried (no damage)
    /// and opens a counter window in which the next attack deals extra damage. A press within the mash lockout
    /// of the previous press opens no parry window, so mashing only blocks. The adapter decides when the guard
    /// may start (<see cref="Start"/>) and must end (<see cref="End"/>); a non-positive delta time pauses the
    /// timers. Expects sanitized settings (<see cref="GuardSettings.Sanitize"/>).
    /// </summary>
    public sealed class GuardStateMachine
    {
        private readonly GuardSettings _settings;
        private float _secondsSincePress = float.PositiveInfinity;
        private bool _parryArmed;
        private float _counterRemaining;
        private int _counterSwingId;
        private bool _hasCounterSwing;
        private float _graceRemaining;
        private bool _stopped;

        public GuardStateMachine(GuardSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public GuardSettings Settings => _settings;

        /// <summary>True while the guard is up.</summary>
        public bool IsGuarding { get; private set; }

        /// <summary>True while a hit from the front would be parried.</summary>
        public bool IsParryWindowOpen => IsGuarding && _parryArmed && _secondsSincePress <= _settings.ParryWindowSeconds;

        /// <summary>True for the grace time after a parry, while other hits are deflected.</summary>
        public bool IsGraceOpen => _graceRemaining > 0f;

        /// <summary>True after a parry until an attack starts or the counter window runs out.</summary>
        public bool IsCounterWindowOpen => _counterRemaining > 0f;

        /// <summary>Seconds since the last press, or infinity before the first one.</summary>
        public float SecondsSincePress => _secondsSincePress;

        /// <summary>
        /// Records a guard press. It arms the parry window unless it comes within the mash lockout of the
        /// previous press. The press counts from now, whether or not the guard is up yet.
        /// </summary>
        public void Press()
        {
            if (_stopped)
            {
                return;
            }

            _parryArmed = _secondsSincePress >= _settings.MashLockoutSeconds;
            _secondsSincePress = 0f;
        }

        /// <summary>Raises the guard. Returns false when it is already up or the guard was stopped.</summary>
        public bool Start()
        {
            if (_stopped || IsGuarding)
            {
                return false;
            }

            IsGuarding = true;
            return true;
        }

        /// <summary>Lowers the guard. Returns false when it was not up. The counter window keeps running.</summary>
        public bool End()
        {
            if (!IsGuarding)
            {
                return false;
            }

            IsGuarding = false;
            return true;
        }

        /// <summary>Lowers the guard for good (death) and closes every window. Later presses and starts are refused.</summary>
        public void Stop()
        {
            _stopped = true;
            IsGuarding = false;
            _parryArmed = false;
            _counterRemaining = 0f;
            _hasCounterSwing = false;
            _graceRemaining = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!(deltaTime > 0f))
            {
                return;
            }

            _secondsSincePress += deltaTime;
            if (_counterRemaining > 0f)
            {
                _counterRemaining = Math.Max(_counterRemaining - deltaTime, 0f);
            }

            if (_graceRemaining > 0f)
            {
                _graceRemaining = Math.Max(_graceRemaining - deltaTime, 0f);
            }
        }

        /// <summary>
        /// Decides a hit coming from <paramref name="angleOffFacingDegrees"/> (0 = straight ahead, see
        /// <see cref="AngleOffFacing"/>). A parry opens the counter window; the parry window stays open for
        /// other hits that land in it. A parry also starts the grace time, in which any hit that is not itself
        /// parried is deflected; the grace does not restart on a deflection, so it cannot be chained forever.
        /// </summary>
        public GuardOutcome Resolve(float angleOffFacingDegrees)
        {
            bool fromFront = Math.Abs(angleOffFacingDegrees) <= _settings.BlockArcDegrees * 0.5f;
            if (!IsGuarding || !fromFront)
            {
                return IsGraceOpen ? GuardOutcome.Deflected : GuardOutcome.Unguarded;
            }

            if (!IsParryWindowOpen)
            {
                return IsGraceOpen ? GuardOutcome.Deflected : GuardOutcome.Blocked;
            }

            _graceRemaining = _settings.ParryGraceSeconds;
            _counterRemaining = _settings.CounterWindowSeconds;
            _hasCounterSwing = false;
            return GuardOutcome.Parried;
        }

        /// <summary>
        /// The damage left of <paramref name="info"/> after <paramref name="outcome"/>. Unguarded hits are
        /// unchanged. A block keeps <see cref="GuardSettings.ChipDamageFraction"/> of the damage (rounded down,
        /// but at least 1 when the fraction is above 0) with no stun and no hitstop of its own, marked
        /// <see cref="DamageInfo.Guarded"/>. A parry or a deflection leaves nothing.
        /// </summary>
        public DamageInfo GuardedDamage(in DamageInfo info, GuardOutcome outcome)
        {
            switch (outcome)
            {
                case GuardOutcome.Blocked:
                    return new DamageInfo(ChipDamage(info.Amount), info.Source, info.SourceTeam, 0f, 0, guarded: true);

                case GuardOutcome.Parried:
                case GuardOutcome.Deflected:
                    return new DamageInfo(0, info.Source, info.SourceTeam, 0f, 0, guarded: true);

                default:
                    return info;
            }
        }

        /// <summary>Chip damage of a blocked hit of <paramref name="amount"/>.</summary>
        public int ChipDamage(int amount)
        {
            if (amount <= 0 || !(_settings.ChipDamageFraction > 0f))
            {
                return 0;
            }

            int chip = (int)Math.Floor(amount * (double)_settings.ChipDamageFraction);
            return Math.Min(Math.Max(chip, 1), amount);
        }

        /// <summary>
        /// Tells the guard that attack <paramref name="swingId"/> started. Within the counter window it becomes
        /// the counter swing and the window closes.
        /// </summary>
        public void NotifyAttackStarted(int swingId)
        {
            if (!IsCounterWindowOpen)
            {
                return;
            }

            _counterSwingId = swingId;
            _hasCounterSwing = true;
            _counterRemaining = 0f;
        }

        /// <summary>True when <paramref name="swingId"/> is the counter swing of the last parry.</summary>
        public bool IsCounterSwing(int swingId) => _hasCounterSwing && swingId == _counterSwingId;

        /// <summary>Damage of a hit of swing <paramref name="swingId"/>: multiplied for the counter swing, rounded half away from zero.</summary>
        public int DamageFor(int swingId, int baseDamage)
        {
            if (!IsCounterSwing(swingId))
            {
                return baseDamage;
            }

            return (int)Math.Round(baseDamage * (double)_settings.CounterDamageMultiplier, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Horizontal angle in degrees (0 to 180) between <paramref name="forward"/> and the direction to the
        /// attacker. A zero direction (attacker on top of the player) counts as straight ahead.
        /// </summary>
        public static float AngleOffFacing(Vector3 forward, Vector3 toAttacker)
        {
            var f = new Vector2(forward.x, forward.z);
            var a = new Vector2(toAttacker.x, toAttacker.z);
            if (f.sqrMagnitude < 1e-8f || a.sqrMagnitude < 1e-8f)
            {
                return 0f;
            }

            return Vector2.Angle(f, a);
        }
    }
}
