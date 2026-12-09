using System;
using System.Collections.Generic;

namespace Game.Enemies
{
    /// <summary>
    /// Attack slots shared by every enemy that targets the player: at most <see cref="Capacity"/> enemies may
    /// threaten (wind up or hit) at once, and two grants are at least <see cref="MinStartSpacing"/> seconds
    /// apart, so a crowd attacks in a readable rhythm instead of all together. A slot not released within
    /// <see cref="MaxHoldSeconds"/> expires, so an owner that vanished without releasing cannot block the
    /// pool. Plain C#, driven by an explicit clock.
    /// </summary>
    public sealed class AttackTokenPool
    {
        private readonly List<(object owner, float since)> _holders = new List<(object, float)>();
        private float _lastGrant = float.NegativeInfinity;

        public AttackTokenPool(int capacity, float minStartSpacing, float maxHoldSeconds)
        {
            Capacity = Math.Max(1, capacity);
            MinStartSpacing = Math.Max(0f, minStartSpacing);
            MaxHoldSeconds = maxHoldSeconds > 0f ? maxHoldSeconds : float.PositiveInfinity;
        }

        public int Capacity { get; }

        public float MinStartSpacing { get; }

        public float MaxHoldSeconds { get; }

        /// <summary>Slots held right now (expired ones included until the next acquire).</summary>
        public int Count => _holders.Count;

        public bool IsHolding(object owner) => IndexOf(owner) >= 0;

        /// <summary>
        /// Grants a slot to <paramref name="owner"/> when one is free and the spacing since the last grant has
        /// passed. True also when the owner already holds one.
        /// </summary>
        public bool TryAcquire(object owner, float now)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            Expire(now);
            if (IsHolding(owner))
            {
                return true;
            }

            if (_holders.Count >= Capacity || now - _lastGrant < MinStartSpacing)
            {
                return false;
            }

            _holders.Add((owner, now));
            _lastGrant = now;
            return true;
        }

        /// <summary>Frees the owner's slot. Does nothing when it holds none.</summary>
        public void Release(object owner)
        {
            int i = IndexOf(owner);
            if (i >= 0)
            {
                _holders.RemoveAt(i);
            }
        }

        /// <summary>Frees every slot and forgets the last grant.</summary>
        public void Clear()
        {
            _holders.Clear();
            _lastGrant = float.NegativeInfinity;
        }

        private void Expire(float now)
        {
            for (int i = _holders.Count - 1; i >= 0; i--)
            {
                if (now - _holders[i].since > MaxHoldSeconds)
                {
                    _holders.RemoveAt(i);
                }
            }
        }

        private int IndexOf(object owner)
        {
            for (int i = 0; i < _holders.Count; i++)
            {
                if (ReferenceEquals(_holders[i].owner, owner))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
