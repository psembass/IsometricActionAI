using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The only writer of a character's renderer property block. Each override (hit-flash emission, debug
    /// base colour) can be set or cleared without touching the other: a block cannot drop one property, so
    /// it is rebuilt from whatever is still set, and removed when nothing is.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterTint : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Renderers to tint. Every renderer under this object when empty.")]
        [SerializeField] private Renderer[] renderers;

        private MaterialPropertyBlock _block;
        private Color? _emission;
        private Color? _baseColor;

        /// <summary>Sets the emission override, or removes it with null.</summary>
        public void SetEmission(Color? color)
        {
            if (_emission != color)
            {
                _emission = color;
                Apply();
            }
        }

        /// <summary>Sets the base colour override, or removes it with null.</summary>
        public void SetBaseColor(Color? color)
        {
            if (_baseColor != color)
            {
                _baseColor = color;
                Apply();
            }
        }

        private void Apply()
        {
            // Lazy, so it also works in EditMode tests, where Awake does not run.
            if (renderers == null || renderers.Length == 0)
            {
                renderers = GetComponentsInChildren<Renderer>();
            }

            _block ??= new MaterialPropertyBlock();
            _block.Clear();
            if (_emission.HasValue)
            {
                _block.SetColor(EmissionColorId, _emission.Value);
            }

            if (_baseColor.HasValue)
            {
                _block.SetColor(BaseColorId, _baseColor.Value);
            }

            bool any = _emission.HasValue || _baseColor.HasValue;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(any ? _block : null);
                }
            }
        }
    }
}
