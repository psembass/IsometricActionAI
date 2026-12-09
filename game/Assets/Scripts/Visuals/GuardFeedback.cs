using Game.Combat;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Visual impact of the player's guard: a spark burst between the player and the attacker on a block, a
    /// bigger burst of its own, a camera shake and a blue glow of the player on a parry. Each spark is one pooled instance whose particle systems are
    /// emitted on demand, so guarded hits never instantiate anything.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GuardFeedback : MonoBehaviour
    {
        [SerializeField, Tooltip("Guard to listen to. Found on this object when empty.")]
        private PlayerGuard guard;

        [SerializeField, Tooltip("Spark of a block: a root with child particle systems in world space. Optional.")]
        private GameObject blockSparkPrefab;

        [SerializeField, Tooltip("Spark of a parry. Optional; may be the same prefab as the block's.")]
        private GameObject parrySparkPrefab;

        [SerializeField, Tooltip("Particles emitted per child system on a block, in child order. Missing entries use the last value.")]
        private int[] blockEmitCounts = { 8, 1, 1 };

        [SerializeField, Tooltip("Particles emitted per child system on a parry, in child order. Missing entries use the last value.")]
        private int[] parryEmitCounts = { 48, 1, 1, 1, 16 };

        [SerializeField, Min(0f), Tooltip("Height of the contact point above the player's origin.")]
        private float contactHeight = 0.15f;

        [SerializeField, Min(0f), Tooltip("Contact point offset from the player toward the attacker (the sword in front).")]
        private float contactDistance = 0.6f;

        [SerializeField, Tooltip("Camera shake channel. Optional.")]
        private CameraShakeChannel shakeChannel;

        [SerializeField, Range(0f, 1f), Tooltip("Trauma added by a block.")]
        private float blockTrauma = 0.15f;

        [SerializeField, Range(0f, 1f), Tooltip("Trauma added by a parry.")]
        private float parryTrauma = 0.45f;

        [SerializeField, Tooltip("The player's tint, flashed on a parry. Found on this object when empty. Optional.")]
        private CharacterTint tint;

        [SerializeField, ColorUsage(false, true), Tooltip("Glow of the player on a parry, at full strength.")]
        private Color parryGlow = new Color(0.6f, 1.6f, 3f);

        [SerializeField, Min(0f), Tooltip("Seconds the parry glow takes to fade.")]
        private float parryGlowSeconds = 0.4f;

        private float _glowRemaining;
        private Spark _blockSpark;
        private Spark _parrySpark;

        private struct Spark
        {
            public Transform Root;
            public ParticleSystem[] Systems;
        }

        private void Awake()
        {
            if (guard == null)
            {
                guard = GetComponent<PlayerGuard>();
            }

            if (tint == null)
            {
                tint = GetComponent<CharacterTint>();
            }

            if (guard == null)
            {
                Debug.LogError($"{nameof(GuardFeedback)} on '{name}' has no {nameof(PlayerGuard)}.", this);
                enabled = false;
                return;
            }

            _blockSpark = CreateSpark(blockSparkPrefab, "block");
            _parrySpark = CreateSpark(parrySparkPrefab, "parry");
            guard.Blocked += OnBlocked;
            guard.Parried += OnParried;
            guard.Deflected += OnBlocked;
        }

        private void OnDestroy()
        {
            if (guard != null)
            {
                guard.Blocked -= OnBlocked;
                guard.Parried -= OnParried;
                guard.Deflected -= OnBlocked;
            }

            DestroySpark(_blockSpark);
            DestroySpark(_parrySpark);
        }

        private void OnBlocked(GameObject attacker)
        {
            Emit(_blockSpark, blockEmitCounts, attacker);
            Shake(blockTrauma);
        }

        private void OnParried(GameObject attacker)
        {
            Emit(_parrySpark, parryEmitCounts, attacker);
            Shake(parryTrauma);
            if (tint != null && parryGlowSeconds > 0f)
            {
                _glowRemaining = parryGlowSeconds;
                tint.SetEmission(parryGlow);
            }
        }

        // Unscaled, so the glow fades at the same pace through the parry's slow motion.
        private void Update()
        {
            if (_glowRemaining <= 0f)
            {
                return;
            }

            _glowRemaining = Mathf.Max(_glowRemaining - Time.unscaledDeltaTime, 0f);
            tint.SetEmission(_glowRemaining > 0f ? parryGlow * (_glowRemaining / parryGlowSeconds) : (Color?)null);
        }

        private void Shake(float trauma)
        {
            if (shakeChannel != null && trauma > 0f)
            {
                shakeChannel.Raise(trauma);
            }
        }

        private void Emit(Spark spark, int[] counts, GameObject attacker)
        {
            if (spark.Root == null)
            {
                return;
            }

            Vector3 toward = transform.forward;
            if (attacker != null)
            {
                Vector3 flat = attacker.transform.position - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f)
                {
                    toward = flat.normalized;
                }
            }

            Vector3 position = transform.position + Vector3.up * contactHeight + toward * contactDistance;
            spark.Root.SetPositionAndRotation(position, Quaternion.LookRotation(toward, Vector3.up));
            for (int i = 0; i < spark.Systems.Length; i++)
            {
                int count = counts.Length == 0 ? 1 : counts[Mathf.Min(i, counts.Length - 1)];
                spark.Systems[i].Emit(count);
            }
        }

        private Spark CreateSpark(GameObject prefab, string label)
        {
            if (prefab == null)
            {
                return default;
            }

            GameObject instance = Instantiate(prefab);
            instance.name = $"{prefab.name} ({label}, {name})";
            return new Spark { Root = instance.transform, Systems = instance.GetComponentsInChildren<ParticleSystem>() };
        }

        private static void DestroySpark(Spark spark)
        {
            if (spark.Root != null)
            {
                Destroy(spark.Root.gameObject);
            }
        }
    }
}
