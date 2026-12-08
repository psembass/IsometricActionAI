using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>Tints of the development-only phase debug view.</summary>
    [CreateAssetMenu(fileName = "PhaseDebugColors", menuName = "Game/Combat/Phase Debug Colors")]
    public sealed class PhaseDebugColors : ScriptableObject
    {
        [SerializeField] private Color startup = Color.yellow;
        [SerializeField] private Color active = Color.red;
        [SerializeField] private Color recovery = Color.blue;
        [SerializeField] private Color hitstop = Color.white;

        /// <summary>The tint for a character, or null for its normal colours. Hitstop wins over the phase.</summary>
        public Color? TintFor(MovePhase phase, bool inHitstop)
        {
            if (inHitstop)
            {
                return hitstop;
            }

            switch (phase)
            {
                case MovePhase.Startup: return startup;
                case MovePhase.Active: return active;
                case MovePhase.Recovery: return recovery;
                default: return null;
            }
        }
    }
}
