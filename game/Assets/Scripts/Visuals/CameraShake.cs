using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Visuals
{
    /// <summary>
    /// Shakes the camera only while it renders: the offset is added just before URP draws
    /// this camera and removed right after. Gameplay that reads the camera transform
    /// (camera-relative movement, the follow solver) never sees the shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField, Tooltip("Hits raise this channel. Required.")]
        private CameraShakeChannel channel;

        [SerializeField, Min(0f), Tooltip("Offset at full trauma, in world units.")]
        private float maxOffset = 0.35f;

        [SerializeField, Min(0f), Tooltip("Trauma lost per second.")]
        private float decayPerSecond = 2.2f;

        [SerializeField, Min(0f), Tooltip("Noise frequency of the shake.")]
        private float frequency = 22f;

        private Camera _camera;
        private TraumaShake _shake;
        private Vector3 _applied;

        public TraumaShake Shake => _shake;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _shake = new TraumaShake(maxOffset, decayPerSecond, frequency, Random.value * 100f);
            if (channel == null)
            {
                Debug.LogError($"{nameof(CameraShake)} on '{name}' has no {nameof(CameraShakeChannel)}; the camera will never shake.", this);
            }
        }

        private void OnEnable()
        {
            if (channel != null)
            {
                channel.Raised += _shake.Add;
            }

            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            if (channel != null)
            {
                channel.Raised -= _shake.Add;
            }

            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            RemoveOffset();
        }

        private void Update() => _shake.Tick(Time.unscaledDeltaTime);

        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam != _camera || !_shake.IsActive)
            {
                return;
            }

            Vector2 offset = _shake.Offset;
            _applied = transform.right * offset.x + transform.up * offset.y;
            transform.position += _applied;
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == _camera)
            {
                RemoveOffset();
            }
        }

        private void RemoveOffset()
        {
            transform.position -= _applied;
            _applied = Vector3.zero;
        }
    }
}
