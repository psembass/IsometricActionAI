using Game.Movement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Visuals
{
    /// <summary>
    /// Leaves fading ghost copies of the character behind it while it dashes (and, optionally,
    /// while a plunge dives), so the direction of a fast move reads at a glance. Each ghost is
    /// the skinned mesh baked at that moment and drawn with an additive material; no extra
    /// GameObjects. Timing lives in <see cref="AfterimageTrail"/>.
    /// </summary>
    public sealed class DashAfterimages : MonoBehaviour
    {
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField, Tooltip("Mobility state to follow. Found in the parents when empty.")]
        private PlayerMobility mobility;

        [SerializeField, Tooltip("Skinned meshes copied into each ghost.")]
        private SkinnedMeshRenderer[] renderers;

        [SerializeField, Tooltip("Rigid meshes copied into each ghost, such as a weapon held in the hand.")]
        private MeshFilter[] rigidMeshes;

        [SerializeField, Tooltip("Material for the ghosts (Game/Afterimage).")]
        private Material material;

        [SerializeField, Min(0.01f), Tooltip("Seconds between two ghosts.")]
        private float interval = 0.04f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a ghost takes to fade out.")]
        private float lifetime = 0.22f;

        [SerializeField, Tooltip("Also leave ghosts during the dive of a plunge attack.")]
        private bool duringPlunge = true;

        private AfterimageTrail _trail;
        private Mesh[,] _meshes;
        private Matrix4x4[,] _matrices;
        private Matrix4x4[,] _rigidMatrices;
        private bool[,] _rigidShown;
        private MaterialPropertyBlock _block;
        private RenderParams _renderParams;

        private void Awake()
        {
            if (mobility == null)
            {
                mobility = GetComponentInParent<PlayerMobility>();
            }

            if (mobility == null || material == null || renderers == null || renderers.Length == 0)
            {
                Debug.LogError($"{nameof(DashAfterimages)} on '{name}' needs a mobility source, renderers and a material.", this);
                enabled = false;
                return;
            }

            int capacity = AfterimageTrail.CapacityFor(interval, lifetime);
            _trail = new AfterimageTrail(capacity, interval, lifetime);
            _meshes = new Mesh[capacity, renderers.Length];
            _matrices = new Matrix4x4[capacity, renderers.Length];
            for (int s = 0; s < capacity; s++)
            {
                for (int r = 0; r < renderers.Length; r++)
                {
                    _meshes[s, r] = new Mesh { name = "Afterimage" };
                    _meshes[s, r].MarkDynamic();
                }
            }

            rigidMeshes ??= new MeshFilter[0];
            _rigidMatrices = new Matrix4x4[capacity, rigidMeshes.Length];
            _rigidShown = new bool[capacity, rigidMeshes.Length];

            _block = new MaterialPropertyBlock();
            _renderParams = new RenderParams(material)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                layer = gameObject.layer,
                matProps = _block,
            };
        }

        private void OnDisable()
        {
            _trail?.Clear();
        }

        private void OnDestroy()
        {
            if (_meshes == null)
            {
                return;
            }

            foreach (Mesh mesh in _meshes)
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }
        }

        private void LateUpdate()
        {
            float now = Time.time;
            int slot = _trail.Tick(now, IsEmitting());
            if (slot >= 0)
            {
                Capture(slot);
            }

            for (int s = 0; s < _trail.Capacity; s++)
            {
                float fade = _trail.Fade(s, now);
                if (fade <= 0f)
                {
                    continue;
                }

                _block.SetFloat(FadeId, fade);
                for (int r = 0; r < renderers.Length; r++)
                {
                    DrawAllSubmeshes(_meshes[s, r], _matrices[s, r]);
                }

                for (int m = 0; m < rigidMeshes.Length; m++)
                {
                    if (_rigidShown[s, m])
                    {
                        DrawAllSubmeshes(rigidMeshes[m].sharedMesh, _rigidMatrices[s, m]);
                    }
                }
            }
        }

        private bool IsEmitting()
        {
            MobilityPhase phase = mobility.Phase;
            if (phase == MobilityPhase.Dash)
            {
                return true;
            }

            float? plungeVelocity = mobility.PlungeVerticalVelocity;
            return duringPlunge && phase == MobilityPhase.Plunge && plungeVelocity.HasValue && plungeVelocity.Value < 0f;
        }

        private void Capture(int slot)
        {
            for (int r = 0; r < renderers.Length; r++)
            {
                SkinnedMeshRenderer source = renderers[r];
                if (source == null || !source.enabled)
                {
                    _meshes[slot, r].Clear();
                    continue;
                }

                // The baked vertices are in the renderer's local space, so its whole transform places them.
                source.BakeMesh(_meshes[slot, r], true);
                Transform t = source.transform;
                _matrices[slot, r] = t.localToWorldMatrix;
            }

            for (int m = 0; m < rigidMeshes.Length; m++)
            {
                MeshFilter filter = rigidMeshes[m];
                _rigidShown[slot, m] = filter != null && filter.sharedMesh != null && filter.gameObject.activeInHierarchy;
                if (_rigidShown[slot, m])
                {
                    _rigidMatrices[slot, m] = filter.transform.localToWorldMatrix;
                }
            }
        }

        private void DrawAllSubmeshes(Mesh mesh, Matrix4x4 matrix)
        {
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                Graphics.RenderMesh(_renderParams, mesh, sub, matrix);
            }
        }
    }
}
