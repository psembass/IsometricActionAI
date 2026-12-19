using System;
using System.Collections.Generic;

namespace Game.Combat
{
    /// <summary>
    /// Plain C# hit-point model shared by the player, enemies and dummies. State is updated before
    /// any event is raised, and death is latched before events run, so a listener that deals more
    /// damage during <see cref="Damaged"/> cannot make <see cref="Died"/> fire twice.
    /// </summary>
    public sealed class Health
    {
        public int MaxHp { get; }
        public int CurrentHp { get; private set; }
        public bool IsDead { get; private set; }

        /// <summary>
        /// While true, damage is ignored. Healing still applies. True while any source grants it. The setter
        /// adds or removes one unnamed source (the dash) and leaves the others alone.
        /// </summary>
        public bool IsInvulnerable
        {
            get => _invulnerabilitySources.Count > 0;
            set
            {
                if (value)
                {
                    AddInvulnerability(_setterSource);
                }
                else
                {
                    RemoveInvulnerability(_setterSource);
                }
            }
        }

        private readonly HashSet<object> _invulnerabilitySources = new HashSet<object>();
        private readonly object _setterSource = new object();

        /// <summary>Makes damage ignored until <paramref name="source"/> is removed. Adding it twice counts once.</summary>
        public void AddInvulnerability(object source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            _invulnerabilitySources.Add(source);
        }

        /// <summary>Ends the invulnerability granted by <paramref name="source"/>, if any.</summary>
        public void RemoveInvulnerability(object source)
        {
            _invulnerabilitySources.Remove(source);
        }

        /// <summary>
        /// Optional. Sees every hit that is not ignored for death, invulnerability or a non-positive amount, and
        /// returns the damage to apply instead (the player's guard). Null applies hits unchanged.
        /// </summary>
        public IDamageInterceptor Interceptor { get; set; }

        /// <summary>Raised once per hit that removes HP, after state is updated.</summary>
        public event Action<DamageResult> Damaged;

        /// <summary>Raised exactly once, after the <see cref="Damaged"/> event of the lethal hit.</summary>
        public event Action Died;

        public Health(int maxHp)
        {
            if (maxHp < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHp), maxHp, "Max HP must be at least 1.");
            }

            MaxHp = maxHp;
            CurrentHp = maxHp;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (info.Amount <= 0 || IsDead || IsInvulnerable)
            {
                return;
            }

            if (Interceptor != null)
            {
                info = Interceptor.Intercept(info);
                if (info.Amount <= 0)
                {
                    return;
                }
            }

            int removed = Math.Min(info.Amount, CurrentHp);
            CurrentHp -= removed;

            bool causedDeath = CurrentHp == 0;
            if (causedDeath)
            {
                IsDead = true;
            }

            Damaged?.Invoke(new DamageResult(info, removed, CurrentHp));

            if (causedDeath)
            {
                Died?.Invoke();
            }
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead)
            {
                return;
            }

            CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
        }
    }
}
