using UnityEngine;

namespace Game.Cameras
{
    /// <summary>
    /// Designer-editable camera tuning (Assets/Data/Camera/CameraFollowConfig.asset). Level bounds are per
    /// scene and live on <see cref="CameraFollow"/>. Dead zone and hard limit are fractions of the view
    /// (0.5 is the screen edge); the dead zone is a half-width by half-height.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Camera Follow Config", fileName = "CameraFollowConfig")]
    public sealed class CameraFollowConfig : ScriptableObject
    {
        [Tooltip("Half-width and half-height of the box the player may move in without moving the camera, as a fraction of the view.")]
        [SerializeField] private Vector2 deadZone = new Vector2(0.1f, 0.1f);

        [Tooltip("Seconds the camera takes to ease toward the player after they leave the dead zone. Must be above 0.")]
        [SerializeField] private float dampingTime = 0.25f;

        [Tooltip("Metres the view leads the player at full speed. 0 turns look-ahead off.")]
        [SerializeField] private float lookAheadDistance = 1.5f;

        [Tooltip("Player speed in metres per second that gives the full look-ahead distance. Faster movement (a dash) gives the same lead.")]
        [SerializeField] private float fullSpeed = 6f;

        [Tooltip("Seconds the lead takes to change. Must be above 0.")]
        [SerializeField] private float lookAheadSmoothing = 0.5f;

        [Tooltip("The player is never allowed further from the view centre than this, as a fraction of the view. Above the dead zone and below 0.5.")]
        [SerializeField] private Vector2 hardLimit = new Vector2(0.35f, 0.35f);

        [Tooltip("Seconds the camera takes to ease to a new floor height (stairs, landing on another floor). Jumps never change it. Must be above 0.")]
        [SerializeField] private float floorHeightSmoothing = 0.2f;

        public CameraFollowSettings ToSettings(Vector2 boundsCenter, Vector2 boundsSize)
        {
            return new CameraFollowSettings(
                deadZone, dampingTime, lookAheadDistance, fullSpeed, lookAheadSmoothing, hardLimit, boundsCenter, boundsSize,
                floorHeightSmoothing);
        }
    }
}
