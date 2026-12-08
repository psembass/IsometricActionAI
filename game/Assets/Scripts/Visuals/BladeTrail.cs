using Game.Combat;
using Game.Combat.Moves;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Visuals
{
    /// <summary>
    /// Slash arc behind the blade. Records the blade's base and tip while the attack is in
    /// its active phase and draws a fading ribbon (world space, no extra GameObject). The
    /// samples are kept by <see cref="BladeTrailBuffer"/>; this component only feeds it and
    /// uploads the mesh.
    /// </summary>
    public sealed class BladeTrail : MonoBehaviour
    {
        [SerializeField, Tooltip("Attack state to follow. Found in the parents when empty.")]
        private PlayerCombat combat;

        [SerializeField, Tooltip("Point on the blade near the guard.")]
        private Transform bladeBase;

        [SerializeField, Tooltip("Point at the blade tip.")]
        private Transform bladeTip;

        [SerializeField, Tooltip("Material for the ribbon (Game/SlashTrail).")]
        private Material material;

        [SerializeField, Min(0.01f), Tooltip("Seconds a sample stays visible.")]
        private float lifetime = 0.14f;

        [SerializeField, Min(2), Tooltip("Most samples kept.")]
        private int capacity = 24;

        [SerializeField, Range(1, 8), Tooltip("Smoothing steps between two samples.")]
        private int subdivisions = 4;

        [SerializeField, Tooltip("Keep emitting through recovery. Off: only the active phase draws the arc.")]
        private bool emitDuringRecovery;

        private BladeTrailBuffer _buffer;
        private Mesh _mesh;
        private Vector3[] _vertices;
        private Vector2[] _uvs;
        private int[] _indices;
        private RenderParams _renderParams;

        private void Awake()
        {
            if (combat == null)
            {
                combat = GetComponentInParent<PlayerCombat>();
            }

            if (combat == null || bladeBase == null || bladeTip == null || material == null)
            {
                Debug.LogError($"{nameof(BladeTrail)} on '{name}' needs a combat source, blade base, blade tip and material.", this);
                enabled = false;
                return;
            }

            _buffer = new BladeTrailBuffer(capacity, lifetime);
            int maxVertices = _buffer.MaxVertices(subdivisions);
            _vertices = new Vector3[maxVertices];
            _uvs = new Vector2[maxVertices];
            _indices = new int[(maxVertices / 2 - 1) * 6];
            for (int q = 0, v = 0; q < _indices.Length; q += 6, v += 2)
            {
                _indices[q] = v;
                _indices[q + 1] = v + 1;
                _indices[q + 2] = v + 2;
                _indices[q + 3] = v + 2;
                _indices[q + 4] = v + 1;
                _indices[q + 5] = v + 3;
            }

            _mesh = new Mesh { name = "BladeTrail" };
            _mesh.MarkDynamic();
            _renderParams = new RenderParams(material)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                layer = gameObject.layer,
            };
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        private void LateUpdate()
        {
            float now = Time.time;
            MovePhase phase = combat.CurrentPhase;
            bool emitting = phase == MovePhase.Active || (emitDuringRecovery && phase == MovePhase.Recovery);

            if (emitting)
            {
                _buffer.Add(bladeBase.position, bladeTip.position, now);
            }

            _buffer.Prune(now);
            int count = _buffer.Build(now, subdivisions, _vertices, _uvs);
            if (count < 4)
            {
                return;
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices, 0, count);
            _mesh.SetUVs(0, _uvs, 0, count);
            _mesh.SetIndices(_indices, 0, (count / 2 - 1) * 6, MeshTopology.Triangles, 0, true);
            Graphics.RenderMesh(_renderParams, _mesh, 0, Matrix4x4.identity);
        }
    }
}
