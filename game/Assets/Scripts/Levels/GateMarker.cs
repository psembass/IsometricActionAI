using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Data-only marker for where a gate will stand across a passage (design.md decision 9). It has no collider and no
    /// renderer: nothing shows in the Game view and nothing blocks movement or navigation. The Scene view draws its width
    /// along the local X axis and its ID; local +Z points along the passage.
    /// </summary>
    public sealed class GateMarker : MonoBehaviour
    {
        [Tooltip("Gate name used by later encounter logic, e.g. Hall_South. Must be unique in the scene.")]
        [SerializeField] private string id = "Gate";

        [Tooltip("Metres across the passage.")]
        [SerializeField, Min(0f)] private float width = 6f;

        public string Id => id;
        public float Width => width;

        /// <summary>Sets the marker's data; used by the level builder.</summary>
        public void Configure(string gateId, float gateWidth)
        {
            id = gateId;
            width = Mathf.Max(0f, gateWidth);
        }

#if UNITY_EDITOR
        private const float TickLength = 0.75f;
        private const float LabelHeight = 1.5f;

        private void OnDrawGizmos()
        {
            Vector3 center = transform.position;
            Vector3 half = transform.right * (width * 0.5f);
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 1f);
            Gizmos.DrawLine(center - half, center + half);
            Gizmos.DrawLine(center - half, center - half + Vector3.up * LabelHeight);
            Gizmos.DrawLine(center + half, center + half + Vector3.up * LabelHeight);
            Gizmos.DrawLine(center, center + transform.forward * TickLength);
            UnityEditor.Handles.Label(center + Vector3.up * LabelHeight, id);
        }
#endif
    }
}
