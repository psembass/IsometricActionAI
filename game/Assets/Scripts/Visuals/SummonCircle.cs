using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Floor circle that announces a summoned enemy (enemy-summon spec). <see cref="Begin"/> draws it in over the
    /// summon time; <see cref="Release"/>, called when the enemy appears, flashes it, stops the embers and fades it
    /// out before it removes itself. Purely visual: no collider, and its prefab sits on the Ignore Raycast layer.
    /// The prefab is built at radius 1 m; <see cref="Begin"/> scales it to the configured radius.
    /// </summary>
    public sealed class SummonCircle : MonoBehaviour
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        [SerializeField, Tooltip("Renderer of the circle quad, using a Game/SummonCircle material.")]
        private MeshRenderer circleRenderer;

        [SerializeField, Tooltip("Optional rising embers. Stopped when the enemy appears.")]
        private ParticleSystem embers;

        [SerializeField, Min(0f), Tooltip("Metres above the floor, so the circle does not z-fight with it.")]
        private float groundOffset = 0.03f;

        [SerializeField, Range(0.05f, 1f), Tooltip("Share of the fade time the appearance flash takes to die down.")]
        private float flashShare = 0.4f;

        private MaterialPropertyBlock block;
        private float summonTime;
        private float fadeTime;
        private float elapsed;
        private bool released;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            if (circleRenderer == null)
            {
                Debug.LogError($"{nameof(SummonCircle)} on '{name}' has no circle renderer.", this);
            }
        }

        /// <summary>Starts the summon: the circle draws in over <paramref name="summonSeconds"/>.</summary>
        public void Begin(float summonSeconds, float fadeSeconds, float radius)
        {
            summonTime = Mathf.Max(0f, summonSeconds);
            fadeTime = Mathf.Max(0f, fadeSeconds);
            elapsed = 0f;
            released = false;
            transform.position += Vector3.up * groundOffset;
            transform.localScale = Vector3.one * radius;
            Apply(summonTime > 0f ? 0f : 1f, 0f, 1f);
        }

        /// <summary>The enemy has appeared: flash, stop the embers and fade out.</summary>
        public void Release()
        {
            if (released)
            {
                return;
            }

            released = true;
            elapsed = 0f;
            if (embers != null)
            {
                embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (fadeTime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Apply(1f, 1f, 1f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (!released)
            {
                Apply(summonTime > 0f ? Mathf.Clamp01(elapsed / summonTime) : 1f, 0f, 1f);
                return;
            }

            float fade = Mathf.Clamp01(elapsed / fadeTime);
            float flash = 1f - Mathf.Clamp01(elapsed / (fadeTime * flashShare));
            Apply(1f, flash * flash, 1f - fade);
            if (fade >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void Apply(float progress, float flash, float alpha)
        {
            if (circleRenderer == null)
            {
                return;
            }

            circleRenderer.GetPropertyBlock(block);
            block.SetFloat(ProgressId, progress);
            block.SetFloat(FlashId, flash);
            block.SetFloat(AlphaId, alpha);
            circleRenderer.SetPropertyBlock(block);
        }
    }
}
