using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Makes a torch or brazier light breathe: intensity and range follow smooth noise.
    /// Purely cosmetic; no gameplay reads it.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float baseIntensity = 3f;
        [SerializeField, Range(0f, 1f), Tooltip("Fraction of the base intensity the noise can add or remove.")]
        private float intensityVariation = 0.25f;
        [SerializeField, Range(0f, 1f), Tooltip("Fraction of the base range the noise can add or remove.")]
        private float rangeVariation = 0.06f;
        [SerializeField, Min(0f), Tooltip("Noise speed in cycles per second.")]
        private float speed = 3.5f;

        private Light _light;
        private float _baseRange;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseRange = _light.range;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * speed) * 2f - 1f;
            _light.intensity = baseIntensity * (1f + n * intensityVariation);
            _light.range = _baseRange * (1f + n * rangeVariation);
        }
    }
}
