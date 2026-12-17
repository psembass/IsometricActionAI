using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The one hit path every attacker uses: overlaps a box with the physics world, maps colliders to
    /// <see cref="Hurtbox"/>es through <see cref="HurtboxRegistry"/>, lets <see cref="HitResolver"/> decide
    /// who is hit and applies the damage. Owns its collider buffer, candidate and result lists and its
    /// <see cref="SwingHitTracker"/>, so a scan allocates nothing. Plain class (not a MonoBehaviour);
    /// it calls <see cref="Physics"/>, so only the rules it delegates to are unit-tested.
    /// </summary>
    public sealed class HitScanner
    {
        private readonly SwingHitTracker _tracker = new SwingHitTracker();
        private readonly List<HitCandidate> _candidates = new List<HitCandidate>();
        private readonly List<Health> _results = new List<Health>();
        private readonly List<HealthComponent> _components = new List<HealthComponent>();
        private readonly Collider[] _buffer;
        private readonly string _ownerName;
        private readonly Object _logContext;
        private bool _warnedBufferFull;

        /// <param name="maxColliders">Most colliders one overlap can return. At least 1.</param>
        /// <param name="ownerName">Named in the buffer-full warning.</param>
        /// <param name="logContext">Object the warning points at in the console. May be null.</param>
        public HitScanner(int maxColliders, string ownerName, Object logContext)
        {
            _buffer = new Collider[Mathf.Max(1, maxColliders)];
            _ownerName = ownerName;
            _logContext = logContext;
        }

        /// <summary>
        /// Overlaps the box and damages every valid target not yet hit in <paramref name="swingId"/>.
        /// </summary>
        /// <returns>How many targets lost HP to this scan.</returns>
        public int Scan(
            Vector3 center,
            Vector3 halfExtents,
            Quaternion rotation,
            LayerMask mask,
            in AttackerInfo attacker,
            int swingId,
            int damage,
            GameObject source,
            float stunSeconds = 0f,
            int hitstopFrames = 0,
            HitstopClock attackerHitstop = null,
            float knockbackDistance = 0f,
            float knockbackSeconds = 0f,
            AirHit air = default)
        {
            _tracker.Begin(swingId);

            int count = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                _buffer,
                rotation,
                mask,
                QueryTriggerInteraction.Collide);

            if (count >= _buffer.Length && !_warnedBufferFull)
            {
                _warnedBufferFull = true;
                Debug.LogWarning($"Hit scan of '{_ownerName}' filled its collider buffer ({_buffer.Length}); some targets may be missed. Raise Max Colliders.", _logContext);
            }

            _candidates.Clear();
            _components.Clear();
            for (int i = 0; i < count; i++)
            {
                if (HurtboxRegistry.TryGet(_buffer[i], out Hurtbox hurtbox) && hurtbox.HealthComponent != null)
                {
                    _candidates.Add(new HitCandidate(hurtbox.HealthComponent.Health, hurtbox.Team));
                    _components.Add(hurtbox.HealthComponent);
                }
            }

            _results.Clear();
            HitResolver.Resolve(_candidates, _candidates.Count, attacker, _tracker, _results);

            int damaged = 0;
            for (int i = 0; i < _results.Count; i++)
            {
                bool removedHp = HitstopHit.Apply(
                    _results[i],
                    new DamageInfo(damage, source, attacker.Team, stunSeconds, hitstopFrames, false, knockbackDistance, knockbackSeconds, air),
                    attackerHitstop,
                    HitstopOf(_results[i]));
                if (removedHp)
                {
                    damaged++;
                }
            }

            return damaged;
        }

        private HitstopClock HitstopOf(Health target)
        {
            for (int i = 0; i < _components.Count; i++)
            {
                if (_components[i].Health == target)
                {
                    return _components[i].Hitstop;
                }
            }

            return null;
        }
    }
}
