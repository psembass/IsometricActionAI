using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Tells materials with the wall fade on (<c>_OCCLUSION_FADE</c> in <c>Game/ToonLit</c>) where to fade: around the
    /// target, seen from this camera (see <see cref="OcclusionFade"/>). Sets global shader values only; while disabled
    /// the radius is 0 and nothing fades.
    /// </summary>
    public sealed class OcclusionFadeCenter : MonoBehaviour
    {
        private static readonly int CenterId = Shader.PropertyToID("_OcclusionFadeCenter");
        private static readonly int ParamsId = Shader.PropertyToID("_OcclusionFadeParams");

        [SerializeField, Tooltip("What must stay visible, usually the player.")]
        private Transform target;
        [SerializeField, Tooltip("Fade centre relative to the target's pivot; the player's pivot is already at mid-body, so a little up is the chest.")]
        private Vector3 offset = new Vector3(0f, 0.2f, 0f);
        [SerializeField, Min(0f), Tooltip("Distance from the view line through the centre that fades, in metres.")]
        private float radius = 1.6f;
        [SerializeField, Min(0f), Tooltip("Width of the soft edge inside the radius, in metres.")]
        private float softness = 0.15f;
        [SerializeField, Min(0f), Tooltip("How much nearer the camera than the centre a wall must be to fade, in metres.")]
        private float margin = 0.5f;

        private void LateUpdate()
        {
            if (target == null)
            {
                Shader.SetGlobalVector(ParamsId, Vector4.zero);
                return;
            }

            Shader.SetGlobalVector(CenterId, target.position + offset);
            Shader.SetGlobalVector(ParamsId, new Vector4(radius, softness, margin, 0f));
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(ParamsId, Vector4.zero);
        }
    }
}
