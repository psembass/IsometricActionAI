using System;
using System.Collections.Generic;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>The two attack inputs of the combo tree.</summary>
    public enum AttackButton
    {
        Normal = 0,
        Strong = 1,
    }

    /// <summary>
    /// Immutable snapshot of every combo timing, built from a <see cref="ComboConfigBase"/>. The state
    /// machine only sees this type, so EditMode tests construct it directly without assets.
    /// Attacks are moves authored in frames; the seconds properties convert them at 60 fps.
    /// The combo is a tree of moves: each move has a successor for a normal and for a strong press (0 for
    /// none). A move with a successor chains; one without is an ender. See openspec/changes/branching-combo.
    /// </summary>
    public sealed class ComboTimings
    {
        /// <summary>
        /// Step number of the dash attack. It stands outside the tree: it is entered from a forward dash and
        /// never chains.
        /// </summary>
        public const int DashAttackStep = 4;

        /// <summary>
        /// Step number of the plunge slam: the landing of a downward air attack. Like the dash attack it stands
        /// outside the chain, is entered from mobility (the plunge touching the ground) and never chains.
        /// </summary>
        public const int PlungeStep = 5;

        /// <summary>The tree's fourth normal attack (N4), an ender.</summary>
        public const int N4Step = 6;

        /// <summary>The strong attack from idle (S), an ender.</summary>
        public const int StrongStep = 7;

        /// <summary>The strong finisher after N1 (NS), an ender.</summary>
        public const int NsStep = 8;

        /// <summary>The strong finisher after N2 (NNS), an ender.</summary>
        public const int NnsStep = 9;

        /// <summary>The strong finisher after N3 (NNNS), an ender.</summary>
        public const int NnnsStep = 10;

        /// <summary>
        /// The first air attack, started by mobility on the first normal press of a jump. Its successors are
        /// AirAttack2 (N) and the plunge (S). See openspec/changes/air-combo.
        /// </summary>
        public const int AirAttack1Step = 11;

        /// <summary>The second air attack. Both buttons lead to the plunge.</summary>
        public const int AirAttack2Step = 12;

        /// <summary>Highest step number.</summary>
        public const int LastStep = AirAttack2Step;

        /// <summary>Placeholder plunge slam: a short startup from the overhead pose, a wide hit around the player.</summary>
        public static AttackStepConfig DefaultPlunge => new AttackStepConfig(
            new MoveData
            {
                startupFrames = 3,
                activeFrames = 6,
                recoveryFrames = 36,
                windows = new List<MoveWindow>
                {
                    MoveWindow.Phase(MoveWindowType.Hit, MovePointPhase.Active),
                    MoveWindow.WholeMove(MoveWindowType.Cancel),
                },
            },
            0f,
            0,
            new AttackHitConfig(35, new Vector3(0f, -0.4f, 0.3f), new Vector3(3.4f, 1.4f, 3.4f)),
            60,
            2.5f,
            20);

        /// <summary>Placeholder dash attack values, tuned in Play mode against the Sword_Dash_RM blade.</summary>
        public static AttackStepConfig DefaultDashAttack => new AttackStepConfig(
            new MoveData
            {
                startupFrames = 9,
                activeFrames = 9,
                recoveryFrames = 48,
                windows = new List<MoveWindow>
                {
                    MoveWindow.Phase(MoveWindowType.Hit, MovePointPhase.Active),
                    MoveWindow.WholeMove(MoveWindowType.Cancel),
                },
            },
            1.5f,
            12,
            new AttackHitConfig(20, new Vector3(0f, 1f, 1.2f), new Vector3(1.6f, 1.2f, 1.8f)),
            0,
            2.5f,
            20);

        private readonly AttackStepConfig[] _steps;
        private readonly bool[] _present;
        private readonly int[] _nextNormal;
        private readonly int[] _nextStrong;
        private readonly (float start, float end)[][] _hitWindows;
        private readonly bool _isTree;

        /// <summary>
        /// The linear three-attack combo (the fallback configuration): Attack1 → Attack2 → Attack3 on normal
        /// presses, no strong attacks, and a press during Attack3's recovery cuts it.
        /// </summary>
        public ComboTimings(
            AttackStepConfig attack1,
            AttackStepConfig attack2,
            AttackStepConfig attack3,
            int inputBufferFrames,
            int attackCrossfadeFrames,
            int recoveryCrossfadeFrames,
            int exitCrossfadeFrames,
            AttackStepConfig? dashAttack = null,
            AttackStepConfig? plunge = null)
        {
            _steps = new AttackStepConfig[LastStep];
            _present = new bool[LastStep + 1];
            _nextNormal = new int[LastStep + 1];
            _nextStrong = new int[LastStep + 1];
            Set(1, attack1);
            Set(2, attack2);
            Set(3, attack3);
            Set(DashAttackStep, dashAttack ?? DefaultDashAttack);
            Set(PlungeStep, plunge ?? DefaultPlunge);
            _nextNormal[1] = 2;
            _nextNormal[2] = 3;
            NormalOpener = 1;
            StrongOpener = 0;
            EnderRecoveryCuts = true;
            _isTree = false;
            InputBufferFrames = inputBufferFrames;
            AttackCrossfadeFrames = attackCrossfadeFrames;
            RecoveryCrossfadeFrames = recoveryCrossfadeFrames;
            ExitCrossfadeFrames = exitCrossfadeFrames;
            _hitWindows = BuildHitWindows();
        }

        private ComboTimings(
            AttackStepConfig n1,
            AttackStepConfig n2,
            AttackStepConfig n3,
            AttackStepConfig n4,
            AttackStepConfig strong,
            AttackStepConfig ns,
            AttackStepConfig nns,
            AttackStepConfig nnns,
            AttackStepConfig dashAttack,
            AttackStepConfig plunge,
            AttackStepConfig? airAttack1,
            AttackStepConfig? airAttack2,
            int inputBufferFrames,
            int attackCrossfadeFrames,
            int recoveryCrossfadeFrames,
            int exitCrossfadeFrames)
        {
            _steps = new AttackStepConfig[LastStep];
            _present = new bool[LastStep + 1];
            _nextNormal = new int[LastStep + 1];
            _nextStrong = new int[LastStep + 1];
            Set(1, n1);
            Set(2, n2);
            Set(3, n3);
            Set(DashAttackStep, dashAttack);
            Set(PlungeStep, plunge);
            Set(N4Step, n4);
            Set(StrongStep, strong);
            Set(NsStep, ns);
            Set(NnsStep, nns);
            Set(NnnsStep, nnns);
            _nextNormal[1] = 2;
            _nextNormal[2] = 3;
            _nextNormal[3] = N4Step;
            _nextStrong[1] = NsStep;
            _nextStrong[2] = NnsStep;
            _nextStrong[3] = NnnsStep;
            if (airAttack1.HasValue && airAttack2.HasValue)
            {
                // A successor of PlungeStep is a request to plunge, not a move to enter (air-combo D2).
                Set(AirAttack1Step, airAttack1.Value);
                Set(AirAttack2Step, airAttack2.Value);
                _nextNormal[AirAttack1Step] = AirAttack2Step;
                _nextStrong[AirAttack1Step] = PlungeStep;
                _nextNormal[AirAttack2Step] = PlungeStep;
                _nextStrong[AirAttack2Step] = PlungeStep;
            }

            NormalOpener = 1;
            StrongOpener = StrongStep;
            EnderRecoveryCuts = false;
            _isTree = true;
            InputBufferFrames = inputBufferFrames;
            AttackCrossfadeFrames = attackCrossfadeFrames;
            RecoveryCrossfadeFrames = recoveryCrossfadeFrames;
            ExitCrossfadeFrames = exitCrossfadeFrames;
            _hitWindows = BuildHitWindows();
        }

        /// <summary>
        /// The two-button combo tree: N1 → N2 → N3 → N4 on normal presses; S from idle; NS, NNS and NNNS as the
        /// strong finishers after N1, N2 and N3. N4 and every strong attack are enders whose recovery always plays.
        /// </summary>
        public static ComboTimings CreateTree(
            AttackStepConfig n1,
            AttackStepConfig n2,
            AttackStepConfig n3,
            AttackStepConfig n4,
            AttackStepConfig strong,
            AttackStepConfig ns,
            AttackStepConfig nns,
            AttackStepConfig nnns,
            int inputBufferFrames,
            int attackCrossfadeFrames,
            int recoveryCrossfadeFrames,
            int exitCrossfadeFrames,
            AttackStepConfig? dashAttack = null,
            AttackStepConfig? plunge = null,
            AttackStepConfig? airAttack1 = null,
            AttackStepConfig? airAttack2 = null)
        {
            if (airAttack1.HasValue != airAttack2.HasValue)
            {
                throw new ArgumentException("Configure both air attacks or neither.");
            }

            return new ComboTimings(
                n1, n2, n3, n4, strong, ns, nns, nnns,
                dashAttack ?? DefaultDashAttack,
                plunge ?? DefaultPlunge,
                airAttack1,
                airAttack2,
                inputBufferFrames, attackCrossfadeFrames, recoveryCrossfadeFrames, exitCrossfadeFrames);
        }

        /// <summary>True for the two-button tree, false for the linear fallback.</summary>
        public bool IsTree => _isTree;

        /// <summary>The move a normal press starts from idle (N1).</summary>
        public int NormalOpener { get; }

        /// <summary>The move a strong press starts from idle (S), or 0 when this combo has no strong attacks.</summary>
        public int StrongOpener { get; }

        /// <summary>
        /// True when any press during an ender's recovery cuts it and starts a new combo (the old Attack3 rule).
        /// False in the tree: an ender's recovery always plays, and only a press near its end is buffered.
        /// </summary>
        public bool EnderRecoveryCuts { get; }

        /// <summary>The opening move of <paramref name="button"/>, or 0 when it opens nothing.</summary>
        public int Opener(AttackButton button) => button == AttackButton.Strong ? StrongOpener : NormalOpener;

        /// <summary>The move a <paramref name="button"/> press in <paramref name="step"/>'s Chain window starts, or 0.</summary>
        public int Successor(int step, AttackButton button)
        {
            if (step < 1 || step > LastStep)
            {
                return 0;
            }

            return button == AttackButton.Strong ? _nextStrong[step] : _nextNormal[step];
        }

        /// <summary>True when <paramref name="step"/> has a successor for either button, so it has a Chain window.</summary>
        public bool IsChainMove(int step) => Successor(step, AttackButton.Normal) != 0 || Successor(step, AttackButton.Strong) != 0;

        /// <summary>True when this combo has the air attacks (the tree with air moves configured).</summary>
        public bool HasAirCombo => HasStep(AirAttack1Step);

        /// <summary>True for the air attacks, which only start in the air and never restart a ground combo.</summary>
        public static bool IsAirStep(int step) => step == AirAttack1Step || step == AirAttack2Step;

        /// <summary>True when this combo configures <paramref name="step"/>.</summary>
        public bool HasStep(int step) => step >= 1 && step <= LastStep && _present[step];

        /// <summary>
        /// The Hit windows of <paramref name="step"/> in seconds from its start, in start order, only those with a
        /// length. The window at index i uses <see cref="AttackStepConfig.GetHit"/>(i).
        /// </summary>
        public (float start, float end)[] HitWindows(int step)
        {
            return HasStep(step) ? _hitWindows[step] : Array.Empty<(float, float)>();
        }

        private void Set(int step, AttackStepConfig config)
        {
            _steps[step - 1] = config.Clone();
            _present[step] = true;
        }

        private (float start, float end)[][] BuildHitWindows()
        {
            var result = new (float start, float end)[LastStep + 1][];
            for (int step = 1; step <= LastStep; step++)
            {
                var list = new List<MoveWindowFrames>();
                if (_present[step])
                {
                    list.AddRange(SortedHitWindows(_steps[step - 1].move));
                }

                result[step] = new (float, float)[list.Count];
                for (int i = 0; i < list.Count; i++)
                {
                    result[step][i] = MoveTimeline.WindowSeconds(list[i]);
                }
            }

            return result;
        }

        /// <summary>Every Hit window of <paramref name="move"/> with a length, ordered by start frame.</summary>
        private static List<MoveWindowFrames> SortedHitWindows(MoveData move)
        {
            var list = new List<MoveWindowFrames>();
            if (move?.windows == null)
            {
                return list;
            }

            for (int i = 0; i < move.windows.Count; i++)
            {
                MoveWindowFrames window = MoveTimeline.WindowFrames(move, move.windows[i]);
                if (window.type == MoveWindowType.Hit && window.endFrame > window.startFrame)
                {
                    list.Add(window);
                }
            }

            list.Sort((a, b) => a.startFrame.CompareTo(b.startFrame));
            return list;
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

        /// <summary>The plunge slam's configuration, the same as <c>GetStep(PlungeStep)</c>.</summary>
        public AttackStepConfig Plunge => _steps[PlungeStep - 1];

        /// <summary>
        /// Returns the configuration of a move: 1 to 3 (N1–N3), 4 the dash attack, 5 the plunge, 6–10 the tree's
        /// N4, S, NS, NNS and NNNS. A move this combo does not configure throws.
        /// </summary>
        public AttackStepConfig GetStep(int step)
        {
            if (!HasStep(step))
            {
                throw new ArgumentOutOfRangeException(nameof(step), step, "Combo step is not configured in this combo.");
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

            for (int step = 1; step <= LastStep; step++)
            {
                if (!_present[step])
                {
                    continue;
                }

                string error = ValidateStep(MoveName(step), IsChainMove(step), _steps[step - 1]);
                if (error != null)
                {
                    return error;
                }
            }

            return null;
        }

        /// <summary>
        /// Name of a step in the linear combo, for messages and animation maps: Attack1-3, DashAttack or Plunge.
        /// Tree-only steps get their tree names.
        /// </summary>
        public static string StepName(int step)
        {
            switch (step)
            {
                case DashAttackStep: return "DashAttack";
                case PlungeStep: return "Plunge";
                case N4Step: return "N4";
                case StrongStep: return "S";
                case NsStep: return "NS";
                case NnsStep: return "NNS";
                case NnnsStep: return "NNNS";
                case AirAttack1Step: return "AirAttack1";
                case AirAttack2Step: return "AirAttack2";
                default: return $"Attack{step}";
            }
        }

        /// <summary>Name of a step in this combo: N1–N3 in the tree, Attack1–3 in the linear fallback.</summary>
        public string MoveName(int step)
        {
            return _isTree && step >= 1 && step <= 3 ? $"N{step}" : StepName(step);
        }

        private static string ValidateStep(string name, bool chains, AttackStepConfig config)
        {
            // Enders, the dash attack and the plunge never chain, so a Chain window on them has no effect and is not checked.
            MoveData move = chains ? config.move : WithoutChainWindows(config.move);
            string moveError = MoveValidator.Validate(name, move);
            if (moveError != null)
            {
                return moveError;
            }

            if (chains)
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

            string lungeError = MoveValidator.ValidatePoint($"{name} lunge end", config.lungeEnd);
            if (lungeError != null)
            {
                return lungeError;
            }

            if (config.LungeFrames > config.move.ActiveEndFrame)
            {
                return $"{name} lunge end (frame {config.LungeFrames}) must not be after its startup plus active frames ({config.move.ActiveEndFrame}).";
            }

            if (config.lungeDistance > 0f && config.LungeFrames <= 0)
            {
                return $"{name} lunge end must be after the move's start when the lunge distance is set (was frame {config.LungeFrames}).";
            }

            if (config.stunFrames < 0)
            {
                return $"{name} stun frames must not be negative (was {config.stunFrames}).";
            }

            if (!(config.knockbackDistance >= 0f))
            {
                return $"{name} knockback distance must not be negative (was {config.knockbackDistance}).";
            }

            if (config.knockbackFrames < 0)
            {
                return $"{name} knockback frames must not be negative (was {config.knockbackFrames}).";
            }

            if (config.knockbackDistance > 0f && config.knockbackFrames <= 0)
            {
                return $"{name} knockback frames must be greater than zero when the knockback distance is set (was {config.knockbackFrames}).";
            }

            if (!(config.launchHeight >= 0f) || float.IsInfinity(config.launchHeight))
            {
                return $"{name} launch height must be a number of 0 or more (was {config.launchHeight}).";
            }

            if (config.airHoldFrames < 0)
            {
                return $"{name} air hold frames must not be negative (was {config.airHoldFrames}).";
            }

            if (float.IsNaN(config.endTurnDegrees) || float.IsInfinity(config.endTurnDegrees))
            {
                return $"{name} end turn degrees must be a number (was {config.endTurnDegrees}).";
            }

            if (config.HasEndTurn)
            {
                string turnError = MoveValidator.ValidatePoint($"{name} end turn start", config.endTurnFrom);
                if (turnError != null)
                {
                    return turnError;
                }
            }

            int hitWindows = SortedHitWindows(config.move).Count;
            int hits = config.HitCount;
            if (hitWindows > 0 ? hitWindows != hits : hits != 1)
            {
                return $"{name} has {hitWindows} Hit window(s) but {hits} configured hit(s): it needs one hit per Hit window (hit, then extraHits).";
            }

            for (int i = 0; i < hits; i++)
            {
                string prefix = i == 0 ? $"{name.ToLowerInvariant()}.hit" : $"{name.ToLowerInvariant()}.extraHits[{i - 1}]";
                string hitError = ValidateHit(prefix, config.GetHit(i), config.HasHitWindow);
                if (hitError != null)
                {
                    return hitError;
                }
            }

            return null;
        }

        private static string ValidateHit(string prefix, AttackHitConfig hit, bool hasHitWindow)
        {
            if (hit.damage < 0)
            {
                return $"{prefix}.damage must not be negative (was {hit.damage}).";
            }

            if (hasHitWindow)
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
