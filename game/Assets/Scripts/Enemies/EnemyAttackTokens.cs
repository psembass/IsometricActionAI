using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Shared attack slots as an asset, so enemy prefabs reach the same pool without a scene reference.
    /// The pool itself is runtime-only and rebuilt whenever the asset is (re)enabled.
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

        [NonSerialized] private AttackTokenPool _pool;

        public AttackTokenPool Pool => _pool ??= new AttackTokenPool(maxAttackers, minStartSpacing, maxHoldSeconds);

        public float UnusedSlotSeconds => unusedSlotSeconds;

        private void OnEnable() => _pool = null;

        private void OnValidate() => _pool = null;
    }
}
