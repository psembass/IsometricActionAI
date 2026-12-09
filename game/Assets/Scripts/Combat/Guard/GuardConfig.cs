using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Designer-editable guard and parry tuning (Assets/Data/Combat/PlayerGuardConfig.asset). Windows are in
    /// 60 fps frames, like the combo config. Defaults are placeholders to tune in Play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Guard Config", fileName = "GuardConfig")]
    public sealed class GuardConfig : ScriptableObject
    {
        [Header("Parry")]
        [Tooltip("Frames after a guard press in which a hit from the front is parried instead of blocked.")]
        [SerializeField, Min(0)] private int parryWindowFrames = 9;

        [Tooltip("A press within this many frames of the previous press opens no parry window (it still blocks), so mashing never parries.")]
        [SerializeField, Min(0)] private int mashLockoutFrames = 30;

        [Tooltip("Stun on the attacker of a parried hit, in frames. Goes through the attacker's Armor windows.")]
        [SerializeField, Min(0)] private int parryStaggerFrames = 72;

        [Tooltip("Hitstop of both sides on a parry, in frames.")]
        [SerializeField, Min(0)] private int parryHitstopFrames = 10;

        [Header("Counter")]
        [Tooltip("Frames after a parry in which a started attack is a counter.")]
        [SerializeField, Min(0)] private int counterWindowFrames = 45;

        [Tooltip("Damage multiplier of the counter attack's hits.")]
        [SerializeField, Min(0f)] private float counterDamageMultiplier = 1.5f;

        [Header("Block")]
        [Tooltip("Full width in degrees of the arc in front of the player in which hits are blocked.")]
        [SerializeField, Range(0f, 360f)] private float blockArcDegrees = 150f;

        [Tooltip("Share of a blocked hit's damage that still gets through. 0 blocks everything; above 0 at least 1 HP is lost.")]
        [SerializeField, Range(0f, 1f)] private float chipDamageFraction = 0.2f;

        [Tooltip("Hitstop of both sides on a block, in frames.")]
        [SerializeField, Min(0)] private int blockHitstopFrames = 4;

        [Header("Animation")]
        [Tooltip("Crossfade into and out of the guard pose, in frames.")]
        [SerializeField, Min(0)] private int guardCrossfadeFrames = 4;

        public GuardSettings ToSettings()
        {
            return new GuardSettings(
                FrameTime.ToSeconds(parryWindowFrames),
                FrameTime.ToSeconds(mashLockoutFrames),
                FrameTime.ToSeconds(counterWindowFrames),
                blockArcDegrees,
                chipDamageFraction,
                counterDamageMultiplier,
                FrameTime.ToSeconds(parryStaggerFrames),
                FrameTime.ToSeconds(parryHitstopFrames),
                FrameTime.ToSeconds(blockHitstopFrames),
                FrameTime.ToSeconds(guardCrossfadeFrames));
        }
    }
}
