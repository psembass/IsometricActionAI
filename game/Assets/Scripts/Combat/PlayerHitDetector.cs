using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Thin adapter that turns the combo's hit window into damage. In LateUpdate (after movement has
    /// moved and turned the player) it asks <see cref="PlayerCombat"/> which attack's window was open
    /// this frame and, if one was, overlaps that attack's hitbox with the physics world. The hit rules
    /// live in <see cref="HitResolver"/>.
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

        [Tooltip("Most colliders one overlap query can return. Extra colliders are ignored with a one-time warning.")]
        [SerializeField, Min(1)] private int maxColliders = 16;

        private readonly SwingHitTracker _tracker = new SwingHitTracker();
        private readonly List<HitCandidate> _candidates = new List<HitCandidate>();
        private readonly List<Health> _results = new List<Health>();
        private Collider[] _buffer;
        private bool _warnedBufferFull;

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

            _buffer = new Collider[maxColliders];
        }

        private void LateUpdate()
        {
            int step = combat.HitStepThisTick;
            if (step == 0)
            {
                return;
            }

            AttackHitConfig hit = combat.Timings.GetStep(step).hit;
            _tracker.Begin(combat.HitSwingIdThisTick);

            Vector3 center = transform.TransformPoint(hit.hitboxCenter);
            int count = Physics.OverlapBoxNonAlloc(
                center,
                hit.hitboxSize * 0.5f,
                _buffer,
                transform.rotation,
                hitMask,
                QueryTriggerInteraction.Collide);

            if (count >= _buffer.Length && !_warnedBufferFull)
            {
                _warnedBufferFull = true;
                Debug.LogWarning($"{nameof(PlayerHitDetector)} on '{name}' filled its collider buffer ({_buffer.Length}); some targets may be missed. Raise Max Colliders.", this);
            }

            _candidates.Clear();
            for (int i = 0; i < count; i++)
            {
                if (HurtboxRegistry.TryGet(_buffer[i], out Hurtbox hurtbox) && hurtbox.HealthComponent != null)
                {
                    _candidates.Add(new HitCandidate(hurtbox.HealthComponent.Health, hurtbox.Team));
                }
            }

            _results.Clear();
            var attacker = new AttackerInfo(team, self != null ? self.Health : null);
            HitResolver.Resolve(_candidates, _candidates.Count, attacker, _tracker, _results);

            for (int i = 0; i < _results.Count; i++)
            {
                _results[i].TakeDamage(new DamageInfo(hit.damage, gameObject, team));
            }
        }

#if UNITY_EDITOR
        private static readonly Color[] AttackColors =
        {
            new Color(1f, 0.9f, 0.2f),
            new Color(1f, 0.55f, 0.1f),
            new Color(1f, 0.2f, 0.8f),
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
            for (int step = 1; step <= ComboTimings.StepCount; step++)
            {
                AttackHitConfig hit = timings.GetStep(step).hit;
                if (!hit.HasWindow)
                {
                    continue;
                }

                Gizmos.color = AttackColors[step - 1];
                Gizmos.DrawWireCube(hit.hitboxCenter, hit.hitboxSize);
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

            AttackHitConfig hit = combat.Timings.GetStep(step).hit;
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
