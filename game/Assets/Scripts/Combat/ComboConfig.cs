using System.Collections.Generic;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable tuning of the linear three-attack combo, kept as the fallback of the two-button tree
    /// (<see cref="ComboTreeConfig"/>). Every timing, window, buffer, lunge and crossfade value lives here
    /// (never in code), authored as moves in 60 fps frames. Its instance is
    /// Assets/Data/Combat/PlayerComboConfig.asset. Defaults are placeholders to be tuned in Play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Combo Config", fileName = "ComboConfig")]
    public sealed class ComboConfig : ComboConfigBase
    {
        [Header("Attacks")]
        [Tooltip("Attack1. Needs exactly one Chain window, which may run into the recovery.")]
        [SerializeField] private AttackStepConfig attack1 = Step(14, 9, 55, 12, 54, 0.3f, 6, 14, 17, 10, 30);

        [Tooltip("Attack2. Needs exactly one Chain window, which may run into the recovery.")]
        [SerializeField] private AttackStepConfig attack2 = Step(14, 13, 58, 15, 60, 0.3f, 6, 14, 17, 10, 30);

        [Tooltip("Attack3 ends the combo, so a Chain window on it is not used.")]
        [SerializeField] private AttackStepConfig attack3 = Step(39, 6, 55, -1, -1, 0.5f, 9, 39, 44, 25, 48);

        [Header("Dash attack")]
        [Tooltip("Entered from a forward dash. Stands alone: a Chain window on it is not used. After a dash the attack carries on the dash's remaining movement, so the lunge fields here only apply without a dash. Hit values are placeholders to tune against the blade.")]
        [SerializeField] private AttackStepConfig dashAttack = ComboTimings.DefaultDashAttack;

        [Header("Plunge")]
        [Tooltip("The slam when a downward air attack lands. Stands alone: a Chain window on it is not used.")]
        [SerializeField] private AttackStepConfig plunge = ComboTimings.DefaultPlunge;

        [Header("Input")]
        [Tooltip("Frames before a chain window opens, or before a recovery ends, in which a press is remembered.")]
        [SerializeField, Min(0)] private int inputBufferFrames = 15;

        [Header("Animation crossfades (frames)")]
        [SerializeField, Min(0)] private int attackCrossfadeFrames = 3;
        [SerializeField, Min(0)] private int recoveryCrossfadeFrames = 6;
        [Tooltip("Blend back to idle/run when the combo ends or is cancelled.")]
        [SerializeField, Min(0)] private int exitCrossfadeFrames = 9;

        /// <summary>Builds the immutable snapshot the state machine runs on.</summary>
        public override ComboTimings ToTimings()
        {
            return new ComboTimings(
                attack1,
                attack2,
                attack3,
                inputBufferFrames,
                attackCrossfadeFrames,
                recoveryCrossfadeFrames,
                exitCrossfadeFrames,
                dashAttack,
                plunge);
        }

        // Defaults for a new asset. Every move gets a Cancel window over its whole length, and no hitstop.
        // A chainStart below 0 means no Chain window (Attack3).
        private static AttackStepConfig Step(
            int startup, int active, int recovery, int chainStart, int chainEnd,
            float lungeDistance, int lungeFrames, int hitStart, int hitEnd, int damage, int stunFrames)
        {
            var move = new MoveData
            {
                startupFrames = startup,
                activeFrames = active,
                recoveryFrames = recovery,
            };
            move.windows.Add(MoveWindow.FromFrames(move, MoveWindowType.Hit, hitStart, hitEnd));
            move.windows.Add(MoveWindow.WholeMove(MoveWindowType.Cancel));
            if (chainStart >= 0)
            {
                move.windows.Add(MoveWindow.FromFrames(move, MoveWindowType.Chain, chainStart, chainEnd));
            }
            return new AttackStepConfig(
                move,
                lungeDistance,
                lungeFrames,
                new AttackHitConfig(damage, new Vector3(0f, 1f, 1.0f), new Vector3(1.6f, 1.2f, 1.4f)),
                stunFrames);
        }
    }
}
