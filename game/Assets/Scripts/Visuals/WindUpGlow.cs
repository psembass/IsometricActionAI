using Game.Combat;
using Game.Combat.Moves;
using Game.Enemies;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// The release-build tell of an enemy swing: the rim light turns a hot colour and widens through
    /// the wind-up (<see cref="WindUpGlowCurve"/>), then flashes at full strength just before the hit
    /// window. Writes only the rim override of <see cref="CharacterTint"/>, so the hit flash and the
    /// debug tint still work alongside it.
    /// </summary>
    [RequireComponent(typeof(EnemyAttack))]
    public sealed class WindUpGlow : MonoBehaviour
    {
        [SerializeField, Tooltip("Tint of this enemy. Found on this object when empty.")]
        private CharacterTint tint;

        [SerializeField, ColorUsage(false, true), Tooltip("Rim colour at full strength (HDR).")]
        private Color color = new Color(3f, 0.45f, 0.15f);

        [SerializeField, Range(0f, 1f), Tooltip("Strength reached at the end of the build-up.")]
        private float buildUpMax = 0.55f;

        [SerializeField, Range(0f, 1f), Tooltip("Wind-up progress at which the full flash starts.")]
        private float flashStart = 0.8f;

        [SerializeField, Range(0f, 1f), Tooltip("Rim threshold at zero strength (the material's own look).")]
        private float restThreshold = 0.3f;

        [SerializeField, Range(0f, 1f), Tooltip("Rim threshold at full strength: lower is a wider glowing band.")]
        private float glowThreshold = 0.12f;

        private EnemyAttack _attack;
        private bool _glowing;

        private void Awake()
        {
            _attack = GetComponent<EnemyAttack>();
            if (tint == null)
            {
                tint = GetComponent<CharacterTint>();
            }

            if (tint == null)
            {
                Debug.LogError($"{nameof(WindUpGlow)} on '{name}' needs a {nameof(CharacterTint)}.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            float strength = _attack.CurrentPhase == MovePhase.Startup
                ? WindUpGlowCurve.Evaluate(_attack.WindUpProgress, buildUpMax, flashStart)
                : 0f;

            if (strength <= 0f)
            {
                if (_glowing)
                {
                    tint.SetRim(null, restThreshold);
                    _glowing = false;
                }

                return;
            }

            Color rim = color;
            rim.a = strength;
            tint.SetRim(rim, Mathf.Lerp(restThreshold, glowThreshold, strength));
            _glowing = true;
        }

        private void OnDisable()
        {
            if (_glowing && tint != null)
            {
                tint.SetRim(null, restThreshold);
                _glowing = false;
            }
        }
    }
}
