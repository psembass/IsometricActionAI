using System;
using Game.Combat;

namespace Game.UI
{
    /// <summary>
    /// Plain C# view-model of the player health bar. It never reads <see cref="Health"/>: it starts from the
    /// given HP and changes only through <see cref="Apply"/>, so the bar updates only on damage results.
    /// </summary>
    public sealed class HealthBarModel
    {
        private readonly int _maxHp;
        private int _currentHp;

        public HealthBarModel(int maxHp, int currentHp)
        {
            if (maxHp < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHp), maxHp, "Max HP must be at least 1.");
            }

            _maxHp = maxHp;
            _currentHp = Math.Max(0, Math.Min(maxHp, currentHp));
        }

        /// <summary>Raised when the fill or label changed.</summary>
        public event Action Changed;

        /// <summary>Current HP divided by max HP, from 0 to 1.</summary>
        public float Fill => (float)_currentHp / _maxHp;

        /// <summary>"current / max" in whole numbers.</summary>
        public string Label => $"{_currentHp} / {_maxHp}";

        public bool IsEmpty => _currentHp == 0;

        /// <summary>Takes the HP left from a damage result. Raises <see cref="Changed"/> only when the value changed.</summary>
        public void Apply(DamageResult result)
        {
            int hp = Math.Max(0, Math.Min(_maxHp, result.CurrentHp));
            if (hp == _currentHp)
            {
                return;
            }

            _currentHp = hp;
            Changed?.Invoke();
        }
    }
}
