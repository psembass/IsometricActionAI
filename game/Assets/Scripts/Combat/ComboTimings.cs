using System;
using System.Collections.Generic;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Immutable snapshot of every combo timing, built from <see cref="ComboConfig"/>. The state
    /// machine only sees this type, so EditMode tests construct it directly without assets.
    /// Attacks are moves authored in frames; the seconds properties convert them at 60 fps.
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
        public static AttackStepConfig DefaultDashAttack => new AttackStepConfig(
            new MoveData
            {
                startupFrames = 9,
                activeFrames = 9,
                recoveryFrames = 48,
                windows = new List<MoveWindow>
                {
                    new MoveWindow(MoveWindowType.Hit, 9, 18),
                    new MoveWindow(MoveWindowType.Cancel, 0, 66),
                },
            },
            1.5f,
            12,
            new AttackHitConfig(20, new Vector3(0f, 1f, 1.2f), new Vector3(1.6f, 1.2f, 1.8f)));

        private readonly AttackStepConfig[] _steps;

        public ComboTimings(
            AttackStepConfig attack1,
            AttackStepConfig attack2,
            AttackStepConfig attack3,
            int inputBufferFrames,
            int attackCrossfadeFrames,
            int recoveryCrossfadeFrames,
            int exitCrossfadeFrames,
            AttackStepConfig? dashAttack = null)
        {
            _steps = new[] { attack1.Clone(), attack2.Clone(), attack3.Clone(), (dashAttack ?? DefaultDashAttack).Clone() };
            InputBufferFrames = inputBufferFrames;
            AttackCrossfadeFrames = attackCrossfadeFrames;
            RecoveryCrossfadeFrames = recoveryCrossfadeFrames;
            ExitCrossfadeFrames = exitCrossfadeFrames;
        }

        public int InputBufferFrames { get; }
        public int AttackCrossfadeFrames { get; }
        public int RecoveryCrossfadeFrames { get; }
        public int ExitCrossfadeFrames { get; }

        public float InputBufferSeconds => FrameTime.ToSeconds(InputBufferFrames);
        public float AttackCrossfadeSeconds => FrameTime.ToSeconds(AttackCrossfadeFrames);
        public float RecoveryCrossfadeSeconds => FrameTime.ToSeconds(RecoveryCrossfadeFrames);
        public float ExitCrossfadeSeconds => FrameTime.ToSeconds(ExitCrossfadeFrames);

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
        /// Checks the move-timing rules and the rules of the player-combat "Invalid configuration is rejected"
        /// requirement. Returns null when valid, otherwise an error that names the offending attack and field.
        /// </summary>
        public string Validate()
        {
            if (InputBufferFrames < 0)
            {
                return $"Input buffer frames must not be negative (was {InputBufferFrames}).";
            }

            if (AttackCrossfadeFrames < 0)
            {
                return $"Attack crossfade frames must not be negative (was {AttackCrossfadeFrames}).";
            }

            if (RecoveryCrossfadeFrames < 0)
            {
                return $"Recovery crossfade frames must not be negative (was {RecoveryCrossfadeFrames}).";
            }

            if (ExitCrossfadeFrames < 0)
            {
                return $"Exit crossfade frames must not be negative (was {ExitCrossfadeFrames}).";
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

            // Attack3 and the dash attack never chain, so a Chain window on them has no effect and is not checked.
            MoveData move = step < StepCount ? config.move : WithoutChainWindows(config.move);
            string moveError = MoveValidator.Validate(name, move);
            if (moveError != null)
            {
                return moveError;
            }

            if (step < StepCount)
            {
                int chainWindows = CountWindows(config.move, MoveWindowType.Chain);
                if (chainWindows != 1)
                {
                    return $"{name} must have exactly one Chain window (had {chainWindows}).";
                }
            }

            if (!(config.lungeDistance >= 0f))
            {
                return $"{name} lunge distance must not be negative (was {config.lungeDistance}).";
            }

            if (config.lungeFrames < 0)
            {
                return $"{name} lunge frames must not be negative (was {config.lungeFrames}).";
            }

            if (config.lungeFrames > config.move.ActiveEndFrame)
            {
                return $"{name} lunge frames ({config.lungeFrames}) must not be longer than its startup plus active frames ({config.move.ActiveEndFrame}).";
            }

            if (config.lungeDistance > 0f && config.lungeFrames <= 0)
            {
                return $"{name} lunge frames must be greater than zero when the lunge distance is set (was {config.lungeFrames}).";
            }

            if (config.stunFrames < 0)
            {
                return $"{name} stun frames must not be negative (was {config.stunFrames}).";
            }

            return ValidateHit(name, config);
        }

        private static string ValidateHit(string name, AttackStepConfig config)
        {
            AttackHitConfig hit = config.hit;
            string prefix = $"{name.ToLowerInvariant()}.hit";

            if (hit.damage < 0)
            {
                return $"{prefix}.damage must not be negative (was {hit.damage}).";
            }

            if (config.HasHitWindow)
            {
                if (hit.damage < 1)
                {
                    return $"{prefix}.damage must be at least 1 when the move has a Hit window (was {hit.damage}).";
                }

                Vector3 size = hit.hitboxSize;
                if (!(size.x > 0f && size.y > 0f && size.z > 0f))
                {
                    return $"{prefix}.hitboxSize must be greater than zero on every axis when the move has a Hit window (was {size}).";
                }
            }

            return null;
        }

        private static int CountWindows(MoveData move, MoveWindowType type)
        {
            int count = 0;
            if (move.windows != null)
            {
                for (int i = 0; i < move.windows.Count; i++)
                {
                    if (move.windows[i].type == type)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static MoveData WithoutChainWindows(MoveData move)
        {
            if (move == null)
            {
                return null;
            }

            MoveData copy = move.Clone();
            copy.windows.RemoveAll(window => window.type == MoveWindowType.Chain);
            return copy;
        }
    }
}
