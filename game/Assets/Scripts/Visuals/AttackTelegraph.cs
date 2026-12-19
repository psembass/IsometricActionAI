using Game.Combat;
using Game.Combat.Moves;
using Game.Enemies;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Ground marker of an enemy swing: a flat quad covering the real hitbox footprint that fills
    /// from the enemy outward during the wind-up, flashes while the hit window is open and fades
    /// in recovery. Built from the attack's own hitbox, so it can never lie about the reach.
    /// A debug view: shown only while the phase debug view (F3) is on, so never in release builds.
    /// </summary>
    [RequireComponent(typeof(EnemyAttack))]
    public sealed class AttackTelegraph : MonoBehaviour
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        [SerializeField, Tooltip("Material using Game/TelegraphDecal.")]
        private Material material;

        [SerializeField, Min(0f), Tooltip("Height above this enemy's origin (its feet).")]
        private float groundOffset = 0.04f;

        [SerializeField, Min(0.01f), Tooltip("Seconds the marker takes to fade out after the hit window closes.")]
        private float fadeSeconds = 0.25f;

        private EnemyAttack _attack;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private float _fade;

        private void Awake()
        {
            _attack = GetComponent<EnemyAttack>();
            if (material == null)
            {
                Debug.LogError($"{nameof(AttackTelegraph)} on '{name}' has no material.", this);
                enabled = false;
                return;
            }

            _block = new MaterialPropertyBlock();
        }

        private void Start()
        {
            // EnemyAttack reads its config in Awake, so the hitbox is known from Start on.
            Vector3 size = _attack.HitboxSize;
            if (size.x <= 0f || size.z <= 0f)
            {
                enabled = false;
                return;
            }

            var marker = new GameObject("AttackTelegraph");
            marker.transform.SetParent(transform, false);
            Vector3 centre = _attack.HitboxCenter;
            marker.transform.localPosition = new Vector3(centre.x, groundOffset, centre.z);
            marker.transform.localScale = new Vector3(size.x, 1f, size.z);
            marker.AddComponent<MeshFilter>().sharedMesh = BuildQuad();
            _renderer = marker.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        private void LateUpdate()
        {
            if (_renderer == null)
            {
                return;
            }

            MovePhase phase = _attack.CurrentPhase;
            bool swinging = PhaseDebugToggle.IsOn && (phase == MovePhase.Startup || phase == MovePhase.Active);
            _fade = swinging ? 1f : Mathf.Max(0f, _fade - Time.deltaTime / fadeSeconds);

            bool visible = swinging || (PhaseDebugToggle.IsOn && phase == MovePhase.Recovery && _fade > 0f);
            _renderer.enabled = visible;
            if (!visible)
            {
                return;
            }

            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(ProgressId, _attack.WindUpProgress);
            _block.SetFloat(FlashId, phase == MovePhase.Active ? 1f : 0f);
            _block.SetFloat(AlphaId, _fade);
            _renderer.SetPropertyBlock(_block);
        }

        // Unit quad on the XZ plane, centred, UV y running from the enemy (0) to the far edge (1).
        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "TelegraphQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
