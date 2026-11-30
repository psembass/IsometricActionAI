using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Immutable snapshot of every combo timing, built from <see cref="ComboConfig"/>. The state
    /// machine only sees this type, so EditMode tests construct it directly without assets.
    /// </summary>
    public sealed class ComboTimings
    {
        /// <summary>Number of attacks in a combo.</summary>
        public const int StepCount = 3;

        /// <summary>
        /// Step number of the dash attack. It stands outside the chain (<see cref="StepCount"/> stays 3):
        /// it is entered from a forward dash and never chains.
        /// </summary>
        public const int DashAttackStep = 4;

        /// <summary>Placeholder dash attack values, tuned in Play mode against the Sword_Dash_RM blade.</summary>
        public static AttackStepConfig DefaultDashAttack => new AttackStepConfig(0.3f, 0f, 0f, 0.8f, 1.5f, 0.2f,
            new AttackHitConfig(0.15f, 0.30f, 20, new Vector3(0f, 1f, 1.2f), new Vector3(1.6f, 1.2f, 1.8f)));

        private readonly AttackStepConfig[] _steps;

        public ComboTimings(
            AttackStepConfig attack1,
            AttackStepConfig attack2,
            AttackStepConfig attack3,
            float inputBufferSeconds,
            float attackCrossfadeSeconds,
            float recoveryCrossfadeSeconds,
            float exitCrossfadeSeconds,
            AttackStepConfig? dashAttack = null)
        {
            _steps = new[] { attack1, attack2, attack3, dashAttack ?? DefaultDashAttack };
            InputBufferSeconds = inputBufferSeconds;
            AttackCrossfadeSeconds = attackCrossfadeSeconds;
            RecoveryCrossfadeSeconds = recoveryCrossfadeSeconds;
            ExitCrossfadeSeconds = exitCrossfadeSeconds;
        }

        public float InputBufferSeconds { get; }
        public float AttackCrossfadeSeconds { get; }
        public float RecoveryCrossfadeSeconds { get; }
        public float ExitCrossfadeSeconds { get; }

        /// <summary>The dash attack's configuration, the same as <c>GetStep(DashAttackStep)</c>.</summary>
        public AttackStepConfig DashAttack => _steps[DashAttackStep - 1];

        /// <summary>Returns the configuration of an attack. <paramref name="step"/> is 1 to 3, or 4 for the dash attack.</summary>
        public AttackStepConfig GetStep(int step)
        {
            if (step < 1 || step > DashAttackStep)
            {
                throw new ArgumentOutOfRangeException(nameof(step), step, "Combo step must be 1 to 4.");
            }

            return _steps[step - 1];
        }

        /// <summary>
        /// Checks the rules of the player-combat "Invalid configuration is rejected" requirement.
        /// Returns null when valid, otherwise an error that names the offending field.
        /// </summary>
        public string Validate()
        {
            if (!(InputBufferSeconds >= 0f))
            {
                return $"Input buffer seconds must not be negative (was {InputBufferSeconds}).";
            }

            for (int step = 1; step <= DashAttackStep; step++)
            {
                string error = ValidateStep(step, _steps[step - 1]);
                if (error != null)
                {
                    return error;
                }
            }

            return null;
        }

        private static string ValidateStep(int step, AttackStepConfig config)
        {
            string name = step == DashAttackStep ? "DashAttack" : $"Attack{step}";

            if (!(config.duration > 0f))
            {
                return $"{name} duration must be greater than zero (was {config.duration}).";
            }

            if (!(config.recoveryDuration > 0f))
            {
                return $"{name} recovery duration must be greater than zero (was {config.recoveryDuration}).";
            }

            // Attack3 and the dash attack never chain, so their window fields are unused and not checked.
            if (step < StepCount)
            {
                if (!(config.chainWindowStart >= 0f))
                {
                    return $"{name} chain window start must not be negative (was {config.chainWindowStart}).";
                }

                if (!(config.chainWindowStart <= config.chainWindowEnd))
                {
                    return $"{name} chain window start ({config.chainWindowStart}) must not be after its chain window end ({config.chainWindowEnd}).";
                }

                // The window is measured from the attack's start and may run into its recovery.
                float timelineEnd = config.duration + config.recoveryDuration;
                if (!(config.chainWindowEnd <= timelineEnd))
                {
                    return $"{name} chain window end ({config.chainWindowEnd}) must not be after its duration plus recovery duration ({timelineEnd}).";
                }
            }

            if (!(config.lungeDistance >= 0f))
            {
                return $"{name} lunge distance must not be negative (was {config.lungeDistance}).";
            }

            if (!(config.lungeDuration >= 0f))
            {
                return $"{name} lunge duration must not be negative (was {config.lungeDuration}).";
            }

            if (!(config.lungeDuration <= config.duration))
            {
                return $"{name} lunge duration ({config.lungeDuration}) must not be longer than its duration ({config.duration}).";
            }

            if (config.lungeDistance > 0f && config.lungeDuration <= 0f)
            {
                return $"{name} lunge duration must be greater than zero when the lunge distance is set (was {config.lungeDuration}).";
            }

            if (!(config.stunSeconds >= 0f))
            {
                return $"{name} stun seconds must not be negative (was {config.stunSeconds}).";
            }

            return ValidateHit(name, config);
        }

        private static string ValidateHit(string name, AttackStepConfig config)
        {
            AttackHitConfig hit = config.hit;
            string prefix = $"{name.ToLowerInvariant()}.hit";

            if (!(hit.hitWindowStart >= 0f))
            {
                return $"{prefix}.hitWindowStart must not be negative (was {hit.hitWindowStart}).";
            }

            if (!(hit.hitWindowStart <= hit.hitWindowEnd))
            {
                return $"{prefix}.hitWindowStart ({hit.hitWindowStart}) must not be after {prefix}.hitWindowEnd ({hit.hitWindowEnd}).";
            }

            if (!(hit.hitWindowEnd <= config.duration))
            {
                return $"{prefix}.hitWindowEnd ({hit.hitWindowEnd}) must not be after the {name} duration ({config.duration}).";
            }

            if (hit.damage < 0)
            {
                return $"{prefix}.damage must not be negative (was {hit.damage}).";
            }

            if (hit.HasWindow)
            {
                if (hit.damage < 1)
                {
                    return $"{prefix}.damage must be at least 1 when the hit window is not empty (was {hit.damage}).";
                }

                Vector3 size = hit.hitboxSize;
                if (!(size.x > 0f && size.y > 0f && size.z > 0f))
                {
                    return $"{prefix}.hitboxSize must be greater than zero on every axis when the hit window is not empty (was {size}).";
                }
            }

            return null;
        }
    }
}
