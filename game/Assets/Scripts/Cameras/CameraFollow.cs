using UnityEngine;

namespace Game.Cameras
{
    /// <summary>
    /// Thin driver for <see cref="CameraFollowSolver"/> and <see cref="FloorHeightTracker"/>: reads the player
    /// position and grounded state in LateUpdate (after the player has moved) and translates the camera, on the
    /// ground plane by the solver and in height by the tracker. Rotation and orthographic size are never touched.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private CameraFollowConfig config;
        [SerializeField] private Transform player;

        [Header("Level bounds (ground rectangle the view centre stays inside)")]
        [SerializeField] private Vector2 boundsCenter = Vector2.zero;
        [SerializeField] private Vector2 boundsSize = new Vector2(14f, 14f);

        private Camera _camera;
        private CameraFollowSolver _solver;
        private FloorHeightTracker _floor;
        private CharacterController _playerGround;
        private bool _following;
        private float _yaw;
        private float _pitch;
        private float _distance;
        private Vector3 _forward;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void Start()
        {
            if (!Validate())
            {
                return;
            }

            _forward = transform.forward;
            _pitch = Mathf.Asin(Mathf.Clamp(-_forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            _yaw = Mathf.Atan2(_forward.x, _forward.z) * Mathf.Rad2Deg;
            float startHeight = player.position.y;
            _distance = (startHeight - transform.position.y) / _forward.y;

            ScreenPlane plane = CurrentPlane();
            if (!plane.IsValid || !(_distance > 0f))
            {
                Debug.LogError($"CameraFollow on '{name}': the camera must look down at the ground. Following is off.", this);
                return;
            }

            CameraFollowSettings settings = config.ToSettings(boundsCenter, boundsSize);
            _solver = new CameraFollowSolver(settings);
            _solver.Snap(player.position);

            _floor = new FloorHeightTracker(settings.FloorHeightSmoothing);
            _floor.Reset(startHeight);
            if (!player.TryGetComponent(out _playerGround))
            {
                Debug.LogError($"CameraFollow on '{name}': player '{player.name}' has no {nameof(CharacterController)} to read its grounded state, so the camera keeps its starting height.", this);
            }

            Apply();
            _following = true;
        }

        private void LateUpdate()
        {
            if (!_following)
            {
                return;
            }

            float dt = Time.deltaTime;
            _solver.Step(player.position, dt, CurrentPlane());
            if (_playerGround != null)
            {
                _floor.Step(player.position.y, _playerGround.isGrounded, dt);
            }

            Apply();
        }

        private bool Validate()
        {
            if (config == null)
            {
                Debug.LogError($"CameraFollow on '{name}': no config assigned. Following is off.", this);
                return false;
            }

            if (player == null)
            {
                Debug.LogError($"CameraFollow on '{name}': no player assigned. Following is off.", this);
                return false;
            }

            if (!_camera.orthographic)
            {
                Debug.LogError($"CameraFollow on '{name}': the camera must be orthographic. Following is off.", this);
                return false;
            }

            string invalid = config.ToSettings(boundsCenter, boundsSize).FirstInvalidField();
            if (invalid != null)
            {
                Debug.LogError($"CameraFollow on '{name}': invalid tuning: {invalid}. Following is off.", this);
                return false;
            }

            return true;
        }

        private ScreenPlane CurrentPlane()
        {
            return new ScreenPlane(_yaw, _pitch, _camera.orthographicSize, _camera.aspect);
        }

        private void Apply()
        {
            Vector2 centre = _solver.ViewCentre;
            transform.position = new Vector3(centre.x, _floor.ViewHeight, centre.y) - _forward * _distance;
        }

        private void OnDrawGizmos()
        {
            float y = player != null ? player.position.y : 0f;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(boundsCenter.x, y, boundsCenter.y), new Vector3(boundsSize.x, 0f, boundsSize.y));
        }
    }
}
