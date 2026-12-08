using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Tints a character by the phase of its move while <see cref="PhaseDebugToggle.IsOn"/>. It only reads
    /// gameplay state. It does nothing in release builds.
    /// </summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class MovePhaseDebugView : MonoBehaviour
    {
        [SerializeField] private PhaseDebugColors colors;

        [Tooltip("Found on this object when empty.")]
        [SerializeField] private CharacterTint tint;

        [Tooltip("Found on this object when empty. A dead character shows its normal colours.")]
        [SerializeField] private HealthComponent health;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private IMoveStateSource _source;

        private void Awake()
        {
            if (tint == null)
            {
                tint = GetComponent<CharacterTint>();
            }

            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }

            _source = GetComponent<IMoveStateSource>();
            if (colors == null || tint == null || _source == null)
            {
                Debug.LogError($"{nameof(MovePhaseDebugView)} on '{name}' needs colours, a {nameof(CharacterTint)} and a move state source.", this);
                enabled = false;
            }
        }

        // LateUpdate, after the moves have ticked and this frame's hits have landed.
        private void LateUpdate()
        {
            bool show = PhaseDebugToggle.IsOn && (health == null || !health.IsDead);
            tint.SetBaseColor(show ? colors.TintFor(_source.CurrentPhase, _source.InHitstop) : null);
        }
#endif
    }
}
