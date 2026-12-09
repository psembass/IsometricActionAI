using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Shared attack slots as an asset, so enemy prefabs reach the same pool without a scene reference.
    /// The pool itself is runtime-only and rebuilt whenever the asset is (re)enabled. The pressure section keeps
    /// the crowd fair: hits spaced apart, a breather after the player is hit, and enemies behind the player
    /// slower to commit.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemies/Attack Tokens", fileName = "EnemyAttackTokens")]
    public sealed class EnemyAttackTokens : ScriptableObject
    {
        [Tooltip("Most enemies that may wind up or hit at the same time.")]
        [SerializeField, Min(1)] private int maxAttackers = 2;

        [Tooltip("Seconds between two enemies starting an attack.")]
        [SerializeField, Min(0f)] private float minStartSpacing = 0.45f;

        [Tooltip("A slot is freed after this many seconds whatever happens (safety net, longer than any swing).")]
        [SerializeField, Min(0.1f)] private float maxHoldSeconds = 3.5f;

        [Tooltip("An enemy that got a slot but could not start its swing (facing, cooldown) gives it back after this many seconds.")]
        [SerializeField, Min(0.05f)] private float unusedSlotSeconds = 0.6f;

        [Header("Pressure")]
        [Tooltip("Least seconds between two enemies' hit moments. A slot holder whose hit would land closer to another one waits with its swing, so the player meets one hit at a time.")]
        [SerializeField, Min(0f)] private float minHitGap = 0.7f;

        [Tooltip("After the player takes a hit, no enemy takes a slot or starts a swing for this many seconds, and a swing still winding up is dropped (it may start again after the breather).")]
        [SerializeField, Min(0f)] private float breathSeconds = 0.9f;

        [Tooltip("The player's front arc in degrees (the guard's block arc). An enemy outside it waits longer before taking a slot and strafes toward the front.")]
        [SerializeField, Range(0f, 360f)] private float frontArcDegrees = 150f;

        [Tooltip("Seconds a ready enemy behind the player (outside the front arc) must wait on the ring before it may take a slot.")]
        [SerializeField, Min(0f)] private float behindEngageDelay = 3f;

        [NonSerialized] private AttackTokenPool _pool;
        [NonSerialized] private int _poolSession = -1;

        // Domain reload may be off, so the asset (and its pool, which holds times of the last Play session)
        // survives into the next session; a new session rebuilds the pool.
        private static int _session;

        public AttackTokenPool Pool
        {
            get
            {
                if (_pool == null || _poolSession != _session)
                {
                    _pool = new AttackTokenPool(maxAttackers, minStartSpacing, maxHoldSeconds, minHitGap);
                    _poolSession = _session;
                }

                return _pool;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void NewSession() => _session++;

        public float UnusedSlotSeconds => unusedSlotSeconds;

        public float BreathSeconds => breathSeconds;

        public float FrontArcDegrees => frontArcDegrees;

        public float BehindEngageDelay => behindEngageDelay;

        private void OnEnable() => _pool = null;

        private void OnValidate() => _pool = null;
    }
}
