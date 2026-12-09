using System;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# decisions of one enemy that waits for an attack slot: strafe legs of random length and direction,
    /// pauses, feints (a step in and back out, without a slot), taunts, a step back when the player comes too close
    /// and a strafe reversal when a neighbour blocks the way. It only picks a <see cref="CrowdMode"/> and a strafe
    /// direction; <see cref="CrowdSteering"/> turns them into a velocity.
    /// <para>
    /// Random rolls come from the given source (0..1, a roll succeeds when below its chance) in a fixed order, so
    /// tests can script them. <see cref="Reset"/> rolls the strafe direction, then the first leg's length. When a
    /// leg ends the next one rolls: feint, taunt (only after its cooldown), pause (then its length), otherwise a
    /// strafe: flip (skipped when a <see cref="PreferredSign"/> is set), then its length. A step-back check rolls once per cooldown while the player is too close.
    /// </para>
    /// </summary>
    public sealed class CrowdCircler
    {
        private readonly EnemyCrowdSettings _s;
        private readonly Func<float> _random01;
        private float _modeLeft;
        private float _stepBackCooldown;
        private float _tauntCooldown;
        private float _flipCooldown;

        public CrowdCircler(EnemyCrowdSettings settings, Func<float> random01)
        {
            _s = settings ?? throw new ArgumentNullException(nameof(settings));
            _random01 = random01 ?? throw new ArgumentNullException(nameof(random01));
            StrafeSign = 1;
        }

        public CrowdMode Mode { get; private set; }

        /// <summary>+1 clockwise seen from above, -1 counter-clockwise.</summary>
        public int StrafeSign { get; private set; }

        /// <summary>
        /// Strafe direction to prefer (+1 or -1), or 0 for none. Set by the caller, e.g. toward the player's
        /// front for an enemy behind the player: new strafe legs take it instead of rolling a flip, and a strafe
        /// going the other way turns (no more often than a blocked strafe). A blocked strafe still reverses.
        /// </summary>
        public int PreferredSign { get; set; }

        /// <summary>True only after the <see cref="Tick"/> in which a taunt started.</summary>
        public bool TauntStarted { get; private set; }

        /// <summary>Seconds left in the current mode.</summary>
        public float ModeSecondsLeft => _modeLeft;

        /// <summary>
        /// Starts circling afresh (on joining the ring, or after a stun): a strafe in a random direction for a
        /// random leg, with the taunt on its full cooldown so an enemy never taunts the moment it arrives.
        /// </summary>
        public void Reset()
        {
            StrafeSign = Roll() < 0.5f ? -1 : 1;
            Enter(CrowdMode.Strafe, Between(_s.StrafeSecondsMin, _s.StrafeSecondsMax));
            _tauntCooldown = _s.TauntCooldown;
            _stepBackCooldown = 0f;
            _flipCooldown = 0f;
            TauntStarted = false;
        }

        /// <summary>
        /// Advances by <paramref name="deltaTime"/>. <paramref name="distance"/> is the flat distance to the player,
        /// <paramref name="ringRadius"/> the ring's radius and <paramref name="blockedAhead"/> whether a neighbour
        /// is in the way of the current strafe (<see cref="CrowdSteering.IsBlockedAhead"/>).
        /// </summary>
        public void Tick(float deltaTime, float distance, float ringRadius, bool blockedAhead)
        {
            TauntStarted = false;
            float dt = deltaTime > 0f ? deltaTime : 0f;
            _modeLeft -= dt;
            _stepBackCooldown -= dt;
            _tauntCooldown -= dt;
            _flipCooldown -= dt;

            bool busy = Mode == CrowdMode.StepBack || Mode == CrowdMode.FeintIn || Mode == CrowdMode.FeintOut;
            if (!busy && distance < ringRadius - _s.StepBackInset && _stepBackCooldown <= 0f)
            {
                _stepBackCooldown = _s.StepBackCooldown;
                if (Roll() < _s.StepBackChance)
                {
                    Enter(CrowdMode.StepBack, _s.StepBackSeconds);
                    return;
                }
            }

            if (Mode == CrowdMode.Strafe && blockedAhead && _flipCooldown <= 0f)
            {
                StrafeSign = -StrafeSign;
                _flipCooldown = _s.StrafeSecondsMin;
            }
            else if (Mode == CrowdMode.Strafe && !blockedAhead && PreferredSign != 0 && StrafeSign != PreferredSign && _flipCooldown <= 0f)
            {
                StrafeSign = PreferredSign;
                _flipCooldown = _s.StrafeSecondsMin;
            }

            if (_modeLeft > 0f)
            {
                return;
            }

            if (Mode == CrowdMode.FeintIn)
            {
                Enter(CrowdMode.FeintOut, _s.FeintOutSeconds);
                return;
            }

            NextLeg();
        }

        private void NextLeg()
        {
            if (Roll() < _s.FeintChance)
            {
                Enter(CrowdMode.FeintIn, _s.FeintInSeconds);
                return;
            }

            if (_tauntCooldown <= 0f && Roll() < _s.TauntChance)
            {
                Enter(CrowdMode.Taunt, _s.TauntSeconds);
                _tauntCooldown = _s.TauntCooldown;
                TauntStarted = true;
                return;
            }

            if (Roll() < _s.PauseChance)
            {
                Enter(CrowdMode.Pause, Between(_s.PauseSecondsMin, _s.PauseSecondsMax));
                return;
            }

            if (PreferredSign != 0)
            {
                StrafeSign = PreferredSign;
            }
            else if (Roll() < _s.FlipChance)
            {
                StrafeSign = -StrafeSign;
            }

            Enter(CrowdMode.Strafe, Between(_s.StrafeSecondsMin, _s.StrafeSecondsMax));
        }

        private void Enter(CrowdMode mode, float seconds)
        {
            Mode = mode;
            _modeLeft = seconds;
        }

        private float Between(float min, float max) => min + (max - min) * Roll();

        private float Roll()
        {
            float r = _random01();
            return r < 0f ? 0f : r > 1f ? 1f : r;
        }
    }
}
