using UnityEngine;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// A named place where wave enemies appear. Drawn only in the Scene view (disc of the spread radius plus the ID);
    /// nothing is rendered in the Game view.
    /// </summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        [Tooltip("Name used by wave entries to pick this point. Must be unique in the scene.")]
        [SerializeField] private string id = "Point";

        [Tooltip("Metres. Enemies sharing this point in one wave stand evenly on a circle of this radius. 0 puts them on the point.")]
        [SerializeField, Min(0f)] private float spreadRadius = 1f;

        public string Id => id;
        public float SpreadRadius => spreadRadius;

#if UNITY_EDITOR
        private const float MarkerRadius = 0.25f;

        private void OnDrawGizmos()
        {
            Vector3 center = transform.position;
            Gizmos.color = new Color(1f, 0.5f, 0.1f, 1f);
            DrawDisc(center, Mathf.Max(spreadRadius, MarkerRadius));
            Gizmos.DrawLine(center, center + transform.forward * 0.75f);
            UnityEditor.Handles.Label(center + Vector3.up * 0.5f, id);
        }

        private static void DrawDisc(Vector3 center, float radius)
        {
            const int segments = 32;
            Vector3 previous = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
#endif
    }
}
