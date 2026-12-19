using System.Collections.Generic;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable tuning of the two-button combo tree: N1–N4 on the normal attack, S from idle and the
    /// strong finishers NS, NNS and NNNS. Every value is authored as moves in 60 fps frames. The player's
    /// instance is Assets/Data/Combat/PlayerComboTreeConfig.asset. Defaults are the frame data read from each
    /// clip's Blender markers (openspec/changes/branching-combo/design.md, D9); hit values are placeholders.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Combo Tree Config", fileName = "ComboTreeConfig")]
    public sealed class ComboTreeConfig : ComboConfigBase
    {
        // Hitboxes, hitstop and knockback start from the tuned PlayerComboConfig: the player's pivot is at mid-body,
        // so boxes sit slightly below it. Normal attacks copy Attack1, heavy ones Attack3.
        private static readonly Vector3 NormalCenter = new Vector3(0f, -0.35f, 1.1f);
        private static readonly Vector3 NormalSize = new Vector3(1.8f, 1.5f, 1.4f);
        private static readonly Vector3 BackCenter = new Vector3(0f, -0.35f, -1.1f);
        private static readonly Vector3 HeavyCenter = new Vector3(0f, -0.5f, 1.3f);
        private static readonly Vector3 HeavySize = new Vector3(2.4f, 1.2f, 1.8f);
        private static readonly Vector3 WideSize = new Vector3(2.4f, 1.5f, 1.6f);
        // Air attacks reach down from the jump's height to enemies on the ground (air-combo D6).
        private static readonly Vector3 AirCenter = new Vector3(0f, -0.7f, 1.1f);
        private static readonly Vector3 AirSize = new Vector3(2.2f, 2.4f, 1.6f);
        private const int NormalHitstop = 4;
        private const int HeavyHitstop = 8;

        // Frames an air attack holds an airborne enemy where it is (launcher-juggle D6).
        private const int AirHoldFrames = 24;

        [Header("Normal attacks (left click, gamepad West)")]
        [Tooltip("N1. Chains: needs exactly one Chain window. N continues to N2, S to NS.")]
        [SerializeField] private AttackStepConfig n1 = Move(12, 11, 47, new[] { (12, 23) }, (12, 53), 0.3f, 6,
            Hits(Hit(10, NormalCenter, NormalSize)), 30, 0.4f, 10, NormalHitstop);

        [Tooltip("N2. Chains: needs exactly one Chain window. N continues to N3, S to NNS.")]
        [SerializeField] private AttackStepConfig n2 = Move(13, 11, 40, new[] { (13, 24) }, (13, 54), 0.3f, 6,
            Hits(Hit(10, NormalCenter, NormalSize)), 30, 0.4f, 10, NormalHitstop);

        [Tooltip("N3. Chains: needs exactly one Chain window. N continues to N4, S to NNNS.")]
        [SerializeField] private AttackStepConfig n3 = Move(9, 5, 36, new[] { (9, 14) }, (9, 44), 0.3f, 6,
            Hits(Hit(10, NormalCenter, NormalSize)), 30, 0.4f, 10, NormalHitstop);

        [Tooltip("N4 ends the combo: a Chain window on it is not used, and its recovery always plays.")]
        [SerializeField] private AttackStepConfig n4 = Move(9, 5, 36, new[] { (9, 14) }, null, 0.3f, 6,
            Hits(Hit(10, NormalCenter, NormalSize)), 30, 0.4f, 10, NormalHitstop);

        [Header("Strong attacks (middle click). All end the combo.")]
        [Tooltip("S, from idle: an uppercut that launches the enemy to about jump height (launcher-juggle), so the player can jump after it and juggle with the air attacks.")]
        [SerializeField] private AttackStepConfig strong = Launching(Move(39, 15, 61, new[] { (39, 54) }, null, 0.5f, 9,
            Hits(Hit(25, HeavyCenter, HeavySize)), 48, 0.5f, 20, HeavyHitstop), 2f);

        [Tooltip("NS, after N1: hits in front, then behind (second hitbox has a negative z), and turns the facing 180° as it ends.")]
        [SerializeField] private AttackStepConfig ns = Turning(Move(34, 15, 55, new[] { (34, 41), (41, 49) }, null, 0.3f, 6,
            Hits(Hit(15, NormalCenter, WideSize), Hit(15, BackCenter, WideSize)), 30, 0.4f, 10, NormalHitstop), 180f, 49);

        [Tooltip("NNS, after N2: a heavy finisher.")]
        [SerializeField] private AttackStepConfig nns = Move(39, 10, 68, new[] { (39, 49) }, null, 0.5f, 9,
            Hits(Hit(40, HeavyCenter, HeavySize)), 60, 2.5f, 20, HeavyHitstop);

        [Tooltip("NNNS, after N3: one press, two hits (two Hit windows in one long active phase).")]
        [SerializeField] private AttackStepConfig nnns = Move(19, 48, 35, new[] { (19, 29), (58, 67) }, null, 0.3f, 6,
            Hits(Hit(20, NormalCenter, WideSize), Hit(20, NormalCenter, WideSize)), 30, 2f, 20, NormalHitstop);

        [Header("Air attacks (normal presses in the air; the third press plunges)")]
        [Tooltip("AirAttack1: the first normal press of a jump. Chains: needs exactly one Chain window. N continues to AirAttack2, S to the plunge. The player hangs while it runs.")]
        [SerializeField] private AttackStepConfig airAttack1 = Holding(Move(10, 9, 26, new[] { (10, 19) }, (10, 45), 0.2f, 6,
            Hits(Hit(10, AirCenter, AirSize)), 30, 0.3f, 10, NormalHitstop), AirHoldFrames);

        [Tooltip("AirAttack2. Chains: needs exactly one Chain window. N or S in it starts the plunge.")]
        [SerializeField] private AttackStepConfig airAttack2 = Holding(Move(14, 10, 28, new[] { (14, 24) }, (14, 52), 0.2f, 6,
            Hits(Hit(12, AirCenter, AirSize)), 30, 0.3f, 10, NormalHitstop), AirHoldFrames);

        [Header("Dash attack")]
        [Tooltip("Entered from a forward dash. Stands alone: a Chain window on it is not used. After a dash the attack carries on the dash's remaining movement, so the lunge fields here only apply without a dash.")]
        [SerializeField] private AttackStepConfig dashAttack = ComboTimings.DefaultDashAttack;

        [Header("Plunge")]
        [Tooltip("The slam when a downward air attack lands. Stands alone: a Chain window on it is not used. It slams airborne enemies down, and its hitbox reaches up to an enemy at jump height.")]
        [SerializeField] private AttackStepConfig plunge = SlammingPlunge();

        [Header("Input")]
        [Tooltip("Frames before a chain window opens, or before a recovery ends, in which a press is remembered.")]
        [SerializeField, Min(0)] private int inputBufferFrames = 15;

        [Header("Animation crossfades (frames)")]
        [SerializeField, Min(0)] private int attackCrossfadeFrames = 3;
        [SerializeField, Min(0)] private int recoveryCrossfadeFrames = 6;
        [Tooltip("Blend back to idle/run when the combo ends or is cancelled. A move with an end turn ends with no blend.")]
        [SerializeField, Min(0)] private int exitCrossfadeFrames = 9;

        public override ComboTimings ToTimings()
        {
            return ComboTimings.CreateTree(
                n1, n2, n3, n4, strong, ns, nns, nnns,
                inputBufferFrames, attackCrossfadeFrames, recoveryCrossfadeFrames, exitCrossfadeFrames,
                dashAttack, plunge, airAttack1, airAttack2);
        }

        // Defaults for a new asset. Every move gets a Cancel window over its whole length.
        // A null chain means the move is an ender.
        private static AttackStepConfig Move(
            int startup, int active, int recovery, (int start, int end)[] hitWindows, (int start, int end)? chain,
            float lungeDistance, int lungeFrames, List<AttackHitConfig> hits, int stunFrames,
            float knockbackDistance = 0f, int knockbackFrames = 0, int hitstopFrames = 0)
        {
            var move = new MoveData
            {
                startupFrames = startup,
                activeFrames = active,
                recoveryFrames = recovery,
                hitstopFrames = hitstopFrames,
            };
            foreach ((int start, int end) in hitWindows)
            {
                move.windows.Add(MoveWindow.FromFrames(move, MoveWindowType.Hit, start, end));
            }

            move.windows.Add(MoveWindow.WholeMove(MoveWindowType.Cancel));
            if (chain.HasValue)
            {
                move.windows.Add(MoveWindow.FromFrames(move, MoveWindowType.Chain, chain.Value.start, chain.Value.end));
            }
            var config = new AttackStepConfig(move, lungeDistance, lungeFrames, hits[0], stunFrames, knockbackDistance, knockbackFrames);
            config.extraHits = hits.GetRange(1, hits.Count - 1);
            return config;
        }

        private static AttackStepConfig Turning(AttackStepConfig config, float degrees, int fromFrame)
        {
            config.endTurnDegrees = degrees;
            config.endTurnFrom = MovePoint.AtFrame(config.move, fromFrame, false);
            return config;
        }

        private static AttackStepConfig Launching(AttackStepConfig config, float height)
        {
            config.launchHeight = height;
            return config;
        }

        private static AttackStepConfig Holding(AttackStepConfig config, int frames)
        {
            config.airHoldFrames = frames;
            return config;
        }

        // The shared plunge, slamming, with its hitbox grown upward only: from -1.1 to +3.1 around the player's centre.
        private static AttackStepConfig SlammingPlunge()
        {
            AttackStepConfig config = ComboTimings.DefaultPlunge;
            config.slamsAirborne = true;
            config.hit.hitboxCenter = new Vector3(config.hit.hitboxCenter.x, 1f, config.hit.hitboxCenter.z);
            config.hit.hitboxSize = new Vector3(config.hit.hitboxSize.x, 4.2f, config.hit.hitboxSize.z);
            return config;
        }

        private static List<AttackHitConfig> Hits(params AttackHitConfig[] hits) => new List<AttackHitConfig>(hits);

        private static AttackHitConfig Hit(int damage, Vector3 center, Vector3 size) => new AttackHitConfig(damage, center, size);
    }
}
