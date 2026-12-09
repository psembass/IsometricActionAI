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
    /// <para>
    /// Hit spacing: before a slot holder starts its swing it schedules the moment its hit window will open
    /// (<see cref="TryScheduleHit"/>). Two hit moments are at least <see cref="MinHitGap"/> seconds apart, so the
    /// player meets one hit at a time; a holder whose hit would come too close waits through it. After the
    /// player is hit, <see cref="Breathe"/> refuses new slots and swings for a short while.
    /// </para>
    /// </summary>
    public sealed class AttackTokenPool
    {
        private sealed class Holder
        {
            public object Owner;
            public float Since;
            public float HitTime = float.NaN;
        }

        private readonly List<Holder> _holders = new List<Holder>();
        private readonly List<float> _pastHits = new List<float>();
        private float _lastGrant = float.NegativeInfinity;
        private float _breathUntil = float.NegativeInfinity;

        public AttackTokenPool(int capacity, float minStartSpacing, float maxHoldSeconds, float minHitGap = 0f)
        {
            Capacity = Math.Max(1, capacity);
            MinStartSpacing = Math.Max(0f, minStartSpacing);
            MaxHoldSeconds = maxHoldSeconds > 0f ? maxHoldSeconds : float.PositiveInfinity;
            MinHitGap = minHitGap > 0f ? minHitGap : 0f;
        }

        public int Capacity { get; }

        public float MinStartSpacing { get; }

        public float MaxHoldSeconds { get; }

        /// <summary>Least seconds between two scheduled hit moments.</summary>
        public float MinHitGap { get; }

        /// <summary>Slots held right now (expired ones included until the next acquire).</summary>
        public int Count => _holders.Count;

        public bool IsHolding(object owner) => IndexOf(owner) >= 0;

        /// <summary>True while a breather after a player hit refuses new slots and swings.</summary>
        public bool IsBreathing(float now) => now < _breathUntil;

        /// <summary>
        /// Grants a slot to <paramref name="owner"/> when one is free, the spacing since the last grant has
        /// passed and no breather runs. True also when the owner already holds one.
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

            if (_holders.Count >= Capacity || now - _lastGrant < MinStartSpacing || IsBreathing(now))
            {
                return false;
            }

            _holders.Add(new Holder { Owner = owner, Since = now });
            _lastGrant = now;
            return true;
        }

        /// <summary>
        /// A slot holder about to start a swing whose hit window opens <paramref name="windUpSeconds"/> from
        /// <paramref name="now"/> books that moment. Refused (the holder waits) when it holds no slot, during a
        /// breather, or when the moment is closer than <see cref="MinHitGap"/> to another booked or recent hit.
        /// A holder that already booked one gets it replaced.
        /// </summary>
        public bool TryScheduleHit(object owner, float now, float windUpSeconds)
        {
            Expire(now);
            int i = IndexOf(owner);
            if (i < 0 || IsBreathing(now))
            {
                return false;
            }

            float hit = now + Math.Max(0f, windUpSeconds);
            for (int k = 0; k < _holders.Count; k++)
            {
                float other = _holders[k].HitTime;
                if (k != i && !float.IsNaN(other) && Math.Abs(other - hit) < MinHitGap)
                {
                    return false;
                }
            }

            for (int k = 0; k < _pastHits.Count; k++)
            {
                if (Math.Abs(_pastHits[k] - hit) < MinHitGap)
                {
                    return false;
                }
            }

            _holders[i].HitTime = hit;
            return true;
        }

        /// <summary>Drops the owner's booked hit moment (its swing did not start after all). Keeps its slot.</summary>
        public void Unschedule(object owner)
        {
            int i = IndexOf(owner);
            if (i >= 0)
            {
                _holders[i].HitTime = float.NaN;
            }
        }

        /// <summary>Frees the owner's slot. A booked hit stays booked, as if it happened. Does nothing when it holds none.</summary>
        public void Release(object owner) => Release(owner, float.PositiveInfinity);

        /// <summary>
        /// Frees the owner's slot. A booked hit moment already reached at <paramref name="now"/> is kept for the
        /// hit spacing; one still ahead (the swing was cancelled in its wind-up) is dropped.
        /// </summary>
        public void Release(object owner, float now)
        {
            int i = IndexOf(owner);
            if (i < 0)
            {
                return;
            }

            float hit = _holders[i].HitTime;
            if (!float.IsNaN(hit) && hit <= now)
            {
                _pastHits.Add(hit);
            }

            _holders.RemoveAt(i);
        }

        /// <summary>The player was hit: no slot is granted and no hit booked for <paramref name="seconds"/>.</summary>
        public void Breathe(float now, float seconds)
        {
            if (seconds > 0f)
            {
                _breathUntil = Math.Max(_breathUntil, now + seconds);
            }
        }

        /// <summary>Frees every slot and forgets the last grant, the hits and any breather.</summary>
        public void Clear()
        {
            _holders.Clear();
            _pastHits.Clear();
            _lastGrant = float.NegativeInfinity;
            _breathUntil = float.NegativeInfinity;
        }

        private void Expire(float now)
        {
            for (int i = _holders.Count - 1; i >= 0; i--)
            {
                if (now - _holders[i].Since > MaxHoldSeconds)
                {
                    _holders.RemoveAt(i);
                }
            }

            for (int i = _pastHits.Count - 1; i >= 0; i--)
            {
                if (now - _pastHits[i] >= MinHitGap)
                {
                    _pastHits.RemoveAt(i);
                }
            }
        }

        private int IndexOf(object owner)
        {
            for (int i = 0; i < _holders.Count; i++)
            {
                if (ReferenceEquals(_holders[i].Owner, owner))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
