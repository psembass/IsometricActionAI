using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Thin adapter that turns the combo's hit window into damage. In LateUpdate (after movement has
    /// moved and turned the player) it asks <see cref="PlayerCombat"/> which attack's window was open
    /// this frame and, if one was, scans that attack's hitbox through the shared <see cref="HitScanner"/>.
    /// The hit rules live in <see cref="HitResolver"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHitDetector : MonoBehaviour
    {
        [Tooltip("The combo to follow. Found on this object when empty. Required.")]
        [SerializeField] private PlayerCombat combat;

        [SerializeField] private Team team = Team.Player;

        [Tooltip("The attacker's own health, never hit by its own attacks. Found on this object when empty. Optional.")]
        [SerializeField] private HealthComponent self;

        [SerializeField] private LayerMask hitMask = ~0;

        [Tooltip("Optional. Raises the damage of the counter attack after a parry. Found on this object when empty.")]
        [SerializeField] private PlayerGuard guard;

        [Tooltip("Most colliders one overlap query can return. Extra colliders are ignored with a one-time warning.")]
        [SerializeField, Min(1)] private int maxColliders = 16;

        private HitScanner _scanner;

        /// <summary>Raised in LateUpdate with how many targets one hit window of the player's attack removed HP from. Never raised with 0.</summary>
        public event Action<int> EnemiesDamaged;

        private void Awake()
        {
            if (combat == null)
            {
                combat = GetComponent<PlayerCombat>();
            }

            if (combat == null)
            {
                Debug.LogError($"{nameof(PlayerHitDetector)} on '{name}' has no {nameof(PlayerCombat)}, so attacks cannot hit anything.", this);
                enabled = false;
                return;
            }

            if (self == null)
            {
                self = GetComponent<HealthComponent>();
            }

            if (guard == null)
            {
                guard = GetComponent<PlayerGuard>();
            }

            _scanner = new HitScanner(maxColliders, name, this);
        }

        private void LateUpdate()
        {
            int step = combat.HitStepThisTick;
            if (step == 0)
            {
                return;
            }

            AttackStepConfig stepConfig = combat.Timings.GetStep(step);
            AttackHitConfig hit = stepConfig.GetHit(combat.HitIndexThisTick);
            var attacker = new AttackerInfo(team, self != null ? self.Health : null);
            int damaged = _scanner.Scan(
                transform.TransformPoint(hit.hitboxCenter),
                hit.hitboxSize * 0.5f,
                transform.rotation,
                hitMask,
                attacker,
                combat.HitWindowIdThisTick, // each hit window is its own swing: a target is hit once per window
                guard != null ? guard.DamageFor(combat.HitSwingIdThisTick, hit.damage) : hit.damage,
                gameObject,
                stepConfig.StunSeconds,
                stepConfig.move.hitstopFrames,
                combat.Hitstop,
                stepConfig.knockbackDistance,
                stepConfig.KnockbackSeconds,
                stepConfig.Air);

            if (damaged > 0)
            {
                EnemiesDamaged?.Invoke(damaged);
            }
        }

#if UNITY_EDITOR
        private static readonly Color[] AttackColors =
        {
            new Color(1f, 0.9f, 0.2f),
            new Color(1f, 0.55f, 0.1f),
            new Color(1f, 0.2f, 0.8f),
            new Color(0.2f, 0.8f, 1f),
            new Color(1f, 0.25f, 0.2f),
        };

        // Selected, outside or inside Play mode: the outline of each attack's hitbox.
        private void OnDrawGizmosSelected()
        {
            ComboTimings timings = ResolveTimings();
            if (timings == null)
            {
                return;
            }

            Gizmos.matrix = transform.localToWorldMatrix;
            for (int step = 1; step <= ComboTimings.LastStep; step++)
            {
                if (!timings.HasStep(step) || !timings.GetStep(step).HasHitWindow)
                {
                    continue;
                }

                AttackStepConfig config = timings.GetStep(step);
                Gizmos.color = AttackColors[(step - 1) % AttackColors.Length];
                for (int i = 0; i < config.HitCount; i++)
                {
                    AttackHitConfig hit = config.GetHit(i);
                    Gizmos.DrawWireCube(hit.hitboxCenter, hit.hitboxSize);
                }
            }
        }

        // Play mode only: the box of the attack that hit this frame, filled, selected or not.
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || combat == null || combat.Timings == null)
            {
                return;
            }

            int step = combat.HitStepThisTick;
            if (step == 0)
            {
                return;
            }

            AttackHitConfig hit = combat.Timings.GetStep(step).GetHit(combat.HitIndexThisTick);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.4f);
            Gizmos.DrawCube(hit.hitboxCenter, hit.hitboxSize);
        }

        private ComboTimings ResolveTimings()
        {
            PlayerCombat source = combat != null ? combat : GetComponent<PlayerCombat>();
            if (source == null)
            {
                return null;
            }

            if (source.Timings != null)
            {
                return source.Timings;
            }

            return source.Config != null ? source.Config.ToTimings() : null;
        }
#endif
    }
}
